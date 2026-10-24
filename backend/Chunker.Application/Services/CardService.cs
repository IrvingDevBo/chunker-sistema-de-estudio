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

    public async Task<List<DueCardDto>> GetDueAsync(
        IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, CancellationToken ct = default)
    {
        var due = await _cards.ListDueAsync(DateTime.UtcNow, subjectIds, topicIds, ct);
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

    public Task<int> CountDueAsync(CancellationToken ct = default) =>
        CountDueAsync(null, ct);

    public Task<int> CountDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default) =>
        _cards.CountDueAsync(DateTime.UtcNow, subjectIds, ct);

    public async Task<CardDto> ReviewAsync(Guid id, ReviewRequestDto dto, CancellationToken ct = default)
    {
        await _reviewValidator.ValidateAndThrowAsync(dto, ct);
        var calificacion = Sm2Scheduler.Parse(dto.Grade)!.Value;

        var card = await _cards.GetWithScheduleAsync(id, ct)
            ?? throw new NotFoundException("Tarjeta", id);
        if (card.Schedule is null)
            throw new NotFoundException("La tarjeta no tiene agenda de repaso.");

        var ahora = DateTime.UtcNow;

        // 1) El algoritmo puro recalcula la agenda…
        Sm2Scheduler.Apply(card.Schedule, calificacion, ahora);
        _schedules.Update(card.Schedule);

        // 2) …y el hecho queda en el historial (materia prima de FSRS en v2).
        await _logs.AddAsync(new ReviewLog
        {
            Id = Guid.NewGuid(),
            CardId = card.Id,
            Date = ahora,
            Grade = Sm2Scheduler.Serialize(calificacion)
        }, ct);

        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(card);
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
        c.ApprovedAt);
}
