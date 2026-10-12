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
    private readonly IValidator<CreateCardLoteDto> _loteValidator;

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
        IValidator<CreateCardLoteDto> loteValidator)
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
            Pregunta = dto.Pregunta.Trim(),
            Respuesta = dto.Respuesta.Trim(),
            Metafora = string.IsNullOrWhiteSpace(dto.Metafora) ? null : dto.Metafora.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        // Toda tarjeta nace agendada PARA HOY: el primer repaso es inmediato
        // (recordar lo recién aprendido también es recuerdo activo).
        card.Schedule = Sm2Scheduler.CrearInicial(card.Id);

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
        card.Pregunta = dto.Pregunta.Trim();
        card.Respuesta = dto.Respuesta.Trim();
        card.Metafora = string.IsNullOrWhiteSpace(dto.Metafora) ? null : dto.Metafora.Trim();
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

    public async Task<List<DueCardDto>> GetDueAsync(CancellationToken ct = default)
    {
        var due = await _cards.ListDueAsync(DateTime.UtcNow, ct);
        if (due.Count == 0) return new();

        // Señal anti-ilusión (Fase 5.4d): se calcula por tarjeta desde su
        // historial de calificaciones (no se persiste). Aparece también en el
        // repaso normal, no solo en el modo deliberado.
        var recientes = await _study.GetRecentCalificacionesAsync(due.Select(c => c.Id).ToList(), ct);

        // MEZCLA entre materias (PRD §5.4: cola "mezclable"): barajar evita
        // repasar en bloques monótonos por materia — es la semilla del
        // interleaving (la mezcla DIRIGIDA de 2–3 temas es /study/interleaved).
        var random = new Random();
        return due
            .OrderBy(_ => random.Next())
            .Select(c => new DueCardDto(
                c.Id,
                c.Pregunta,
                c.Respuesta,
                c.Note?.Titulo ?? "",
                c.Note?.Topic?.Nombre ?? "",
                c.Note?.Topic?.Subject?.Nombre ?? "",
                c.Note?.Topic?.Subject?.Color,
                recientes.TryGetValue(c.Id, out var lista) && IlusionDetector.EsIlusion(lista),
                c.Metafora))
            .ToList();
    }

    public Task<int> CountDueAsync(CancellationToken ct = default) =>
        _cards.CountDueAsync(DateTime.UtcNow, ct);

    public async Task<CardDto> ReviewAsync(Guid id, ReviewRequestDto dto, CancellationToken ct = default)
    {
        await _reviewValidator.ValidateAndThrowAsync(dto, ct);
        var calificacion = Sm2Scheduler.Parsear(dto.Calificacion)!.Value;

        var card = await _cards.GetWithScheduleAsync(id, ct)
            ?? throw new NotFoundException("Tarjeta", id);
        if (card.Schedule is null)
            throw new NotFoundException("La tarjeta no tiene agenda de repaso.");

        var ahora = DateTime.UtcNow;

        // 1) El algoritmo puro recalcula la agenda…
        Sm2Scheduler.Aplicar(card.Schedule, calificacion, ahora);
        _schedules.Update(card.Schedule);

        // 2) …y el hecho queda en el historial (materia prima de FSRS en v2).
        await _logs.AddAsync(new ReviewLog
        {
            Id = Guid.NewGuid(),
            CardId = card.Id,
            Fecha = ahora,
            Calificacion = Sm2Scheduler.ACadena(calificacion)
        }, ct);

        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(card);
    }

    public async Task<CardLoteResultDto> CreateLoteAsync(Guid topicId, CreateCardLoteDto dto, CancellationToken ct = default)
    {
        await _loteValidator.ValidateAndThrowAsync(dto, ct);

        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        var ahora = DateTime.UtcNow;

        // UNA nota contenedora ancla todo el banco: Card requiere NoteId, y la
        // nota da un lugar natural para pegar después el feedback de Claude y
        // para el round-trip con Obsidian (las tarjetas se exportan bajo su nota).
        var titulo = string.IsNullOrWhiteSpace(dto.TituloNota)
            ? $"Banco de preguntas — {DateTime.Now:yyyy-MM-dd}"
            : dto.TituloNota.Trim();

        var nota = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = topicId,
            Titulo = titulo,
            Cuerpo = $"Banco de {dto.Tarjetas.Count} preguntas importado el {DateTime.Now:yyyy-MM-dd}. " +
                     "Cada pregunta es una tarjeta de repaso; practícalas en /rondas.",
            CreatedAt = ahora
        };
        nota.ContentHash = ComputeContentHash(nota);
        await _notes.AddAsync(nota, ct);

        foreach (var item in dto.Tarjetas)
        {
            var card = new Card
            {
                Id = Guid.NewGuid(),
                NoteId = nota.Id,
                Pregunta = item.Pregunta.Trim(),
                Respuesta = item.Respuesta.Trim(),
                // Fase 7.5: tercer segmento opcional del formato pegado.
                Metafora = string.IsNullOrWhiteSpace(item.Metafora) ? null : item.Metafora.Trim(),
                CreatedAt = ahora
            };
            // Como una tarjeta suelta: nace agendada para HOY (entra a la cola).
            card.Schedule = Sm2Scheduler.CrearInicial(card.Id);
            await _cards.AddAsync(card, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return new CardLoteResultDto(nota.Id, nota.Titulo, dto.Tarjetas.Count);
    }

    // Igual que NoteService.ComputeContentHash: huella del contenido para el
    // round-trip. Duplicado mínimo y aislado (no se justifica un servicio nuevo).
    private static string ComputeContentHash(Note note)
    {
        var contenido = $"{note.Titulo}\n{note.Cuerpo}\n{note.Metafora}";
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(contenido));
        return Convert.ToHexStringLower(bytes);
    }

    private static CardDto ToDto(Card c) => new(
        c.Id,
        c.NoteId,
        c.Pregunta,
        c.Respuesta,
        c.Marker,
        c.Schedule?.Intervalo ?? 0,
        c.Schedule?.EaseFactor ?? 2.5,
        c.Schedule?.Repeticiones ?? 0,
        c.Schedule?.ProximoRepaso ?? DateTime.UtcNow,
        c.Schedule?.UltimoResultado,
        c.Metafora);
}
