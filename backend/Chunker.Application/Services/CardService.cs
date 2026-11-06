using Chunker.Application.Common;
using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// Tarjetas + repaso. El servicio ORQUESTA (cargar, validar, persistir) y el
/// cálculo del espaciado vive aparte en Sm2Scheduler (función pura): separar
/// la política (algoritmo) de la mecánica (I/O) — misma división que con el
/// exportador de markdown.
/// </summary>
public class CardService : ICardService
{
    private readonly ICardRepository _cards;
    private readonly INoteRepository _notes;
    private readonly IStudyRepository _study;
    private readonly IRepository<Topic> _topics;
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<ReviewSchedule> _schedules;
    private readonly IRepository<ReviewLog> _logs;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateCardDto> _createValidator;
    private readonly IValidator<UpdateCardDto> _updateValidator;
    private readonly IValidator<ReviewRequestDto> _reviewValidator;
    private readonly IValidator<CreateCardBatchDto> _loteValidator;

    public CardService(
        ICardRepository cards,
        INoteRepository notes,
        IStudyRepository study,
        IRepository<Topic> topics,
        IRepository<Subject> subjects,
        IRepository<ReviewSchedule> schedules,
        IRepository<ReviewLog> logs,
        IUnitOfWork unitOfWork,
        IValidator<CreateCardDto> createValidator,
        IValidator<UpdateCardDto> updateValidator,
        IValidator<ReviewRequestDto> reviewValidator,
        IValidator<CreateCardBatchDto> loteValidator)
    {
        _cards = cards;
        _notes = notes;
        _study = study;
        _topics = topics;
        _subjects = subjects;
        _schedules = schedules;
        _logs = logs;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _reviewValidator = reviewValidator;
        _loteValidator = loteValidator;
    }

    public async Task<List<CardDto>> GetByNoteAsync(Guid noteId, CancellationToken ct = default)
    {
        if (!await _notes.ExistsAsync(noteId, ct))
            throw new NotFoundException("Nota", noteId);

        var cards = await _cards.ListByNoteAsync(noteId, ct);
        return cards.Select(ToDto).ToList();
    }

    public async Task<CardDto> CreateAsync(Guid noteId, CreateCardDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        if (!await _notes.ExistsAsync(noteId, ct))
            throw new NotFoundException("Nota", noteId);

        var card = new Card
        {
            Id = Guid.NewGuid(),
            NoteId = noteId,
            Question = dto.Question.Trim(),
            Answer = dto.Answer.Trim(),
            Metaphor = string.IsNullOrWhiteSpace(dto.Metaphor) ? null : dto.Metaphor.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        // Toda tarjeta nace agendada PARA HOY: el primer repaso es inmediato
        // (recordar lo recién aprendido también es recuerdo activo).
        card.Schedule = Sm2Scheduler.CreateInitial(card.Id);

        await _cards.AddAsync(card, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(card);
    }

    public async Task<CardDto> UpdateAsync(Guid id, UpdateCardDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var card = await _cards.GetWithScheduleAsync(id, ct)
            ?? throw new NotFoundException("Tarjeta", id);

        // Editar el contenido NO toca la agenda: el progreso de repaso se
        // conserva (mismo principio que en la reimportación, PRD §5.9).
        card.Question = dto.Question.Trim();
        card.Answer = dto.Answer.Trim();
        card.Metaphor = string.IsNullOrWhiteSpace(dto.Metaphor) ? null : dto.Metaphor.Trim();
        card.UpdatedAt = DateTime.UtcNow;

        _cards.Update(card);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(card);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var card = await _cards.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Tarjeta", id);

        _cards.Remove(card); // la agenda y los logs caen en cascada
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Cola sin filtro: el camino de siempre (todas las materias).</summary>
    public Task<List<DueCardDto>> GetDueAsync(CancellationToken ct = default) =>
        GetDueAsync(null, ct);

    public Task<List<DueCardDto>> GetDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default) =>
        GetDueAsync(subjectIds, null, ct);

    public Task<List<DueCardDto>> GetDueAsync(
        IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, CancellationToken ct = default) =>
        GetDueAsync(subjectIds, topicIds, continueReturn: false, ct);

    public async Task<List<DueCardDto>> GetDueAsync(
        IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, bool continueReturn, CancellationToken ct = default)
    {
        var due = await _cards.ListDueAsync(DateTime.UtcNow, subjectIds, topicIds, ct);

        // B1 (spec subject-pause): SIN filtros explícitos, la cola global excluye las materias en pausa y
        // aplica la cuota del regreso a las que están retomando. Con ?subjects=/?topics= explícitos NO se
        // filtra por pausa (pedir una materia a propósito entrega sus tarjetas igual).
        var sinFiltro = subjectIds is not { Count: > 0 } && topicIds is not { Count: > 0 };
        if (sinFiltro)
            due = await AplicarPausaYRegresoAsync(due, continueReturn, ct);

        if (due.Count == 0) return new();

        // Señal anti-ilusión (Fase 5.4d): se calcula por tarjeta desde su
        // historial de calificaciones (no se persiste). Aparece también en el
        // repaso normal, no solo en el modo deliberado.
        var recientes = await _study.GetRecentGradesAsync(due.Select(c => c.Id).ToList(), ct);

        // MEZCLA entre materias (PRD §5.4: cola "mezclable"): barajar evita
        // repasar en bloques monótonos por materia — es la semilla del
        // interleaving (la mezcla DIRIGIDA de 2–3 temas es /study/interleaved).
        var random = new Random();
        return due
            .OrderBy(_ => random.Next())
            .Select(c => new DueCardDto(
                c.Id,
                c.Question,
                c.Answer,
                c.Note?.Title ?? "",
                c.Note?.Topic?.Name ?? "",
                c.Note?.Topic?.Subject?.Name ?? "",
                c.Note?.Topic?.Subject?.Color,
                recientes.TryGetValue(c.Id, out var lista) && IllusionDetector.IsIllusion(lista),
                c.Metaphor,
                IsNewCard(c.Schedule),
                BuildPreview(c.Schedule)))
            .ToList();
    }

    /// <summary>
    /// Umbral de "tarjeta nueva" para el intervalo previsto (design D4): menos de 3
    /// repeticiones de repaso. Cubre las primeras calificaciones, cuando los
    /// intervalos son cortos y es donde más se aprende a calibrar.
    /// </summary>
    private const int NewCardThreshold = 3;

    private static bool IsNewCard(ReviewSchedule? schedule) =>
        schedule is not null && schedule.Repetitions < NewCardThreshold;

    /// <summary>
    /// QUÉ: calcula el intervalo de cada calificación clonando la agenda y aplicando
    /// Sm2Scheduler.Apply sobre la copia. POR QUÉ: reusar la función pura garantiza que
    /// lo previsto coincide con lo que pasa al calificar, y la copia evita mutar la
    /// agenda real. Devuelve null si la tarjeta no es nueva.
    /// </summary>
    private static IntervalPreviewDto? BuildPreview(ReviewSchedule? schedule)
    {
        if (!IsNewCard(schedule)) return null;
        var now = DateTime.UtcNow;

        int IntervalFor(Grade grade)
        {
            var clone = new ReviewSchedule
            {
                Interval = schedule!.Interval,
                EaseFactor = schedule.EaseFactor,
                Repetitions = schedule.Repetitions,
                NextReview = schedule.NextReview
            };
            Sm2Scheduler.Apply(clone, grade, now);
            return clone.Interval;
        }

        return new IntervalPreviewDto(
            IntervalFor(Grade.Again), IntervalFor(Grade.Hard),
            IntervalFor(Grade.Good), IntervalFor(Grade.Easy));
    }

    /// <summary>
    /// Aplica pausa y regreso a la cola global (B1, design D10). Excluye las materias en pausa; para las
    /// que están en REGRESO entrega solo su cuota del día (o la tanda siguiente con <paramref name="continueReturn"/>),
    /// ordenada por riesgo; y si una materia en regreso ya tiene sus vencidas dentro del tope, cierra el
    /// regreso (borra ResumedAt). Las materias activas pasan sin cambios.
    /// </summary>
    private async Task<List<Card>> AplicarPausaYRegresoAsync(List<Card> due, bool continueReturn, CancellationToken ct)
    {
        // Estados de pausa/regreso de las materias implicadas (las activas no están en este diccionario).
        var estados = (await _subjects.ListAsync(s => s.PausedAt != null || s.ResumedAt != null, ct))
            .ToDictionary(s => s.Id);
        if (estados.Count == 0) return due; // todas activas: nada que filtrar

        var ahora = DateTime.UtcNow;
        var (hoyDesde, hoyHasta) = LocalDay.UtcRange(DateOnly.FromDateTime(DateTime.Now));

        var resultado = new List<Card>();
        foreach (var grupo in due.GroupBy(c => c.Note!.Topic!.SubjectId))
        {
            if (!estados.TryGetValue(grupo.Key, out var materia))
            {
                resultado.AddRange(grupo); // materia activa
                continue;
            }
            if (materia.PausedAt is not null)
                continue; // EN PAUSA: fuera de la cola global

            // EN REGRESO. Fin del regreso: si sus vencidas caben en el tope, vuelve a activa y entran todas.
            var cards = grupo.ToList();
            if (ReturnPlan.FitsInCap(cards.Count))
            {
                materia.ResumedAt = null;
                _subjects.Update(materia);
                resultado.AddRange(cards);
                continue;
            }

            // Cuota del día: 20 − repasadas hoy en esa materia, las de más riesgo primero.
            var repasadasHoy = await _cards.CountReviewedBySubjectAsync(grupo.Key, hoyDesde, hoyHasta, ct);
            var inputs = cards.Select(c => new CardUrgencyInput(
                c.Id, c.Note!.Topic!.Id, grupo.Key, c.Schedule!.NextReview, c.Schedule.Interval)).ToList();
            var ordenados = ReturnPlan.OrderByRisk(inputs, ahora);
            var tanda = ReturnPlan.TakeForToday(ordenados, repasadasHoy, continueReturn).Select(i => i.CardId).ToHashSet();
            resultado.AddRange(cards.Where(c => tanda.Contains(c.Id)));
        }

        await _unitOfWork.SaveChangesAsync(ct); // persiste el fin de regreso, si alguna materia lo cumplió
        return resultado;
    }

    public Task<int> CountDueAsync(CancellationToken ct = default) =>
        CountDueAsync(null, ct);

    public async Task<int> CountDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default)
    {
        // Con filtro explícito: conteo directo (sin tocar la pausa). Sin filtro: el badge debe coincidir
        // con la cola global, que excluye las pausadas y aplica el regreso, así que se cuenta sobre ella.
        if (subjectIds is { Count: > 0 })
            return await _cards.CountDueAsync(DateTime.UtcNow, subjectIds, ct);
        return (await GetDueAsync((IReadOnlyCollection<Guid>?)null, null, ct)).Count;
    }

    public async Task<CardDto> ReviewAsync(Guid id, ReviewRequestDto dto, CancellationToken ct = default)
    {
        await _reviewValidator.ValidateAndThrowAsync(dto, ct);
        var calificacion = Sm2Scheduler.Parse(dto.Grade)!.Value;

        var card = await _cards.GetWithScheduleAsync(id, ct)
            ?? throw new NotFoundException("Tarjeta", id);
        if (card.Schedule is null)
            throw new NotFoundException("La tarjeta no tiene agenda de repaso.");

        var ahora = DateTime.UtcNow;

        // D1: copia de la agenda ANTES de que Apply la modifique, para poder deshacer.
        var previa = new ScheduleSnapshotDto(
            card.Schedule.Interval, card.Schedule.EaseFactor, card.Schedule.Repetitions,
            card.Schedule.NextReview, card.Schedule.LastResult);

        // 1) El algoritmo puro recalcula la agenda…
        Sm2Scheduler.Apply(card.Schedule, calificacion, ahora);
        _schedules.Update(card.Schedule);

        // 2) …y el hecho queda en el historial (materia prima de FSRS en v2).
        var log = new ReviewLog
        {
            Id = Guid.NewGuid(),
            CardId = card.Id,
            Date = ahora,
            Grade = Sm2Scheduler.Serialize(calificacion)
        };
        await _logs.AddAsync(log, ct);

        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(card) with { ReviewLogId = log.Id, PreviousSchedule = previa };
    }

    public async Task<NextReviewDto?> GetNextReviewAsync(CancellationToken ct = default)
    {
        var fechas = await _cards.ListFutureReviewDatesAsync(DateTime.UtcNow, ct);
        if (fechas.Count == 0) return null;

        // "Ese mismo día" es el día LOCAL del usuario, no el UTC (la base guarda UTC).
        var diaLocal = LocalDay.Today(fechas[0]);
        var mismoDia = fechas.Count(f => LocalDay.Today(f) == diaLocal);
        return new NextReviewDto(DateTime.SpecifyKind(fechas[0], DateTimeKind.Utc), mismoDia);
    }

    /// <summary>D1: ventana en la que se puede deshacer una calificación.</summary>
    private static readonly TimeSpan VentanaDeshacer = TimeSpan.FromSeconds(60);

    public async Task<CardDto> UndoReviewAsync(Guid cardId, UndoReviewDto dto, CancellationToken ct = default)
    {
        var card = await _cards.GetWithScheduleAsync(cardId, ct)
            ?? throw new NotFoundException("Tarjeta", cardId);
        if (card.Schedule is null)
            throw new NotFoundException("La tarjeta no tiene agenda de repaso.");

        var log = await _logs.GetByIdAsync(dto.ReviewLogId, ct)
            ?? throw new NotFoundException("Calificación", dto.ReviewLogId);

        if (log.CardId != cardId)
            throw new ConflictException("Esa calificación no pertenece a la tarjeta.");

        // Solo se deshace la ÚLTIMA: si hubo otra después, la agenda previa ya no es la que corresponde.
        var logsDeLaTarjeta = await _logs.ListAsync(l => l.CardId == cardId, ct);
        if (logsDeLaTarjeta.OrderByDescending(l => l.Date).First().Id != log.Id)
            throw new ConflictException("Solo se puede deshacer la última calificación de la tarjeta.");

        if (DateTime.UtcNow - log.Date > VentanaDeshacer)
            throw new ConflictException("Pasó demasiado tiempo para deshacer esta calificación.");

        var previa = dto.Previous;
        card.Schedule.Interval = previa.Interval;
        card.Schedule.EaseFactor = previa.EaseFactor;
        card.Schedule.Repetitions = previa.Repetitions;
        card.Schedule.NextReview = previa.NextReview;
        card.Schedule.LastResult = previa.LastResult;
        _schedules.Update(card.Schedule);
        _logs.Remove(log);

        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(card);
    }

    public async Task<CardDto> SetReviewRequestAsync(Guid id, bool requested, CancellationToken ct = default)
    {
        var card = await _cards.GetWithScheduleAsync(id, ct)
            ?? throw new NotFoundException("Tarjeta", id);

        // Marcar/desmarcar NO es editar: NO se toca UpdatedAt (si lo tocáramos, la marca se cerraría
        // sola al ponerla, D6). Poner la fecha abre la marca; null la quita.
        card.ReviewRequestedAt = requested ? DateTime.UtcNow : null;

        _cards.Update(card);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(card);
    }

    public async Task<List<PracticeCardStateDto>> GetPracticeStateByNoteAsync(Guid noteId, CancellationToken ct = default)
    {
        if (!await _notes.ExistsAsync(noteId, ct))
            throw new NotFoundException("Nota", noteId);

        return await BuildPracticeStateAsync(await _cards.ListByNoteAsync(noteId, ct), ct);
    }

    public async Task<List<PracticeCardStateDto>> GetPracticeStateByTopicAsync(Guid topicId, CancellationToken ct = default)
    {
        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        return await BuildPracticeStateAsync(await _cards.ListByTopicWithScheduleTrackedAsync(topicId, ct), ct);
    }

    /// <summary>
    /// Arma el estado de práctica de un conjunto de tarjetas (por nota o por tema): fallas, marcas y, desde D5, el nivel del
    /// mapa con los datos que lo explican. Los eventos (fallas y aciertos) se traen en lote, sin N+1.
    /// </summary>
    private async Task<List<PracticeCardStateDto>> BuildPracticeStateAsync(List<Card> cards, CancellationToken ct)
    {
        // Fallas desde la edición (umbral 1 = todas las que tienen al menos una falla) y marcas de
        // problema abiertas: se traen una vez y se cruzan por id (la base es chica).
        var fallas = (await _study.GetCardsFailedSinceEditAsync(1, ct))
            .ToDictionary(f => f.CardId, f => f.MissedSinceEdit);
        var problemasAbiertos = (await _study.GetProblemFlagsAsync(ct))
            .Where(m => m.CardUpdatedAt is null || m.CardUpdatedAt <= m.FlaggedAt)
            .Select(m => m.CardId)
            .ToHashSet();
        var aciertos = await _study.GetHitDatesSinceEditAsync(cards.Select(c => c.Id).ToList(), ct);
        var ahora = DateTime.UtcNow;

        return cards.Select(c =>
        {
            var fallasDesdeEdicion = fallas.GetValueOrDefault(c.Id, 0);
            // "Reportada" = aparece en el panel: marca de problema abierta O 3+ fallas desde la edición.
            var reportada = problemasAbiertos.Contains(c.Id) || fallasDesdeEdicion >= 3;
            var fechas = aciertos.GetValueOrDefault(c.Id) ?? new List<DateTime>();
            var aprobada = c.ApprovedAt is not null;
            // MISMO criterio que la cola reviews/due: aprobada y con el repaso ya vencido.
            var vencida = aprobada && c.Schedule is not null && c.Schedule.NextReview <= ahora;
            var nivel = CardLevelCalculator.Compute(
                new CardLevelInput(aprobada, vencida, fallasDesdeEdicion, fechas), ahora, TimeZoneInfo.Local);
            var diasDistintos = fechas
                .Select(f => LocalDay.Today(f))
                .Distinct()
                .Count();
            return new PracticeCardStateDto(
                c.Id, c.Question, aprobada, fallasDesdeEdicion, c.IsReviewRequestOpen, reportada,
                nivel.ToString(), fechas.Count, diasDistintos,
                fechas.Count > 0 ? DateTime.SpecifyKind(fechas.Max(), DateTimeKind.Utc) : null,
                c.Schedule is null ? null : DateTime.SpecifyKind(c.Schedule.NextReview, DateTimeKind.Utc));
        }).ToList();
    }

    public async Task<CardBatchResultDto> CreateLoteAsync(Guid topicId, CreateCardBatchDto dto, CancellationToken ct = default)
    {
        await _loteValidator.ValidateAndThrowAsync(dto, ct);

        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        var ahora = DateTime.UtcNow;

        // UNA nota contenedora ancla todo el banco: Card requiere NoteId, y la
        // nota da un lugar natural para pegar después el feedback de Claude y
        // para el round-trip con Obsidian (las tarjetas se exportan bajo su nota).
        var titulo = string.IsNullOrWhiteSpace(dto.NoteTitle)
            ? $"Banco de preguntas — {DateTime.Now:yyyy-MM-dd}"
            : dto.NoteTitle.Trim();

        var nota = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = topicId,
            Title = titulo,
            Body = $"Banco de {dto.Cards.Count} preguntas importado el {DateTime.Now:yyyy-MM-dd}. " +
                     "Cada pregunta es una tarjeta de repaso; practícalas en /rondas.",
            CreatedAt = ahora
        };
        nota.ContentHash = ComputeContentHash(nota);
        await _notes.AddAsync(nota, ct);

        foreach (var item in dto.Cards)
        {
            var card = new Card
            {
                Id = Guid.NewGuid(),
                NoteId = nota.Id,
                Question = item.Question.Trim(),
                Answer = item.Answer.Trim(),
                // Fase 7.5: tercer segmento opcional del formato pegado.
                Metaphor = string.IsNullOrWhiteSpace(item.Metaphor) ? null : item.Metaphor.Trim(),
                CreatedAt = ahora
            };
            // Como una tarjeta suelta: nace agendada para HOY (entra a la cola).
            card.Schedule = Sm2Scheduler.CreateInitial(card.Id);
            await _cards.AddAsync(card, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return new CardBatchResultDto(nota.Id, nota.Title, dto.Cards.Count);
    }

    // Igual que NoteService.ComputeContentHash: huella del contenido para el
    // round-trip. Duplicado mínimo y aislado (no se justifica un servicio nuevo).
    private static string ComputeContentHash(Note note)
    {
        var contenido = $"{note.Title}\n{note.Body}\n{note.Metaphor}";
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(contenido));
        return Convert.ToHexStringLower(bytes);
    }

    private static CardDto ToDto(Card c) => new(
        c.Id,
        c.NoteId,
        c.Question,
        c.Answer,
        c.Marker,
        c.Schedule?.Interval ?? 0,
        c.Schedule?.EaseFactor ?? 2.5,
        c.Schedule?.Repetitions ?? 0,
        c.Schedule?.NextReview ?? DateTime.UtcNow,
        c.Schedule?.LastResult,
        c.Metaphor,
        c.ApprovedAt,
        c.IsReviewRequestOpen,
        c.ReviewRequestedAt);
}
