using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Topics;
using Chunker.Application.Interfaces;
using Chunker.Application.Mappings;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// CRUD de temas. Nótese la validación de INTEGRIDAD REFERENCIAL en la capa
/// de negocio: antes de crear un tema se comprueba que la materia exista,
/// para responder un 404 claro en vez de dejar que SQLite lance un error de
/// clave foránea (que terminaría en un 500 sin contexto).
/// </summary>
public class TopicService : ITopicService
{
    private readonly IRepository<Topic> _topics;
    private readonly IRepository<Subject> _subjects;
    private readonly ICardRepository _cards;
    private readonly IRepository<ReviewSchedule> _schedules;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateTopicDto> _createValidator;
    private readonly IValidator<UpdateTopicDto> _updateValidator;

    public TopicService(
        IRepository<Topic> topics,
        IRepository<Subject> subjects,
        ICardRepository cards,
        IRepository<ReviewSchedule> schedules,
        IUnitOfWork unitOfWork,
        IValidator<CreateTopicDto> createValidator,
        IValidator<UpdateTopicDto> updateValidator)
    {
        _topics = topics;
        _subjects = subjects;
        _cards = cards;
        _schedules = schedules;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<List<TopicDto>> GetBySubjectAsync(Guid subjectId, CancellationToken ct = default)
    {
        if (!await _subjects.ExistsAsync(subjectId, ct))
            throw new NotFoundException("Materia", subjectId);

        // ListAsync con expresión lambda → EF lo traduce a WHERE SubjectId = ...
        var topics = await _topics.ListAsync(t => t.SubjectId == subjectId, ct);

        // Conteo de tarjetas EN PRÁCTICA por tema (change separar-practica-y-repaso-espaciado):
        // una sola consulta agregada para todos los temas de la materia; un tema sin tarjetas en
        // práctica no aparece en el diccionario y queda en 0.
        var enPractica = await _cards.CountInPracticeByTopicAsync(topics.Select(t => t.Id).ToList(), ct);

        return topics.OrderBy(t => t.Name)
            .Select(t => t.ToDto(enPractica.GetValueOrDefault(t.Id)))
            .ToList();
    }

    public async Task<TopicDto> CreateAsync(Guid subjectId, CreateTopicDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        if (!await _subjects.ExistsAsync(subjectId, ct))
            throw new NotFoundException("Materia", subjectId);

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            SubjectId = subjectId,
            Name = dto.Name.Trim(),
            Difficulty = dto.Difficulty,
            EstimatedTimeMin = dto.EstimatedTimeMin,   // Fase 8.4
            CreatedAt = DateTime.UtcNow
        };

        await _topics.AddAsync(topic, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return topic.ToDto();
    }

    public async Task<Guid> GetOrCreateConnectionsTopicAsync(Guid subjectId, CancellationToken ct = default)
    {
        if (!await _subjects.ExistsAsync(subjectId, ct))
            throw new NotFoundException("Materia", subjectId);

        // Se reconoce por la MARCA, no por el nombre: si el usuario lo renombró, sigue siendo este.
        var existentes = await _topics.ListAsync(t => t.SubjectId == subjectId && t.IsConnections, ct);
        if (existentes.Count > 0)
            return existentes[0].Id;

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            SubjectId = subjectId,
            Name = "Conexiones y escenarios",
            IsConnections = true,
            CreatedAt = DateTime.UtcNow
        };
        await _topics.AddAsync(topic, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return topic.Id;
    }

    public async Task<TopicDto> UpdateAsync(Guid id, UpdateTopicDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var topic = await _topics.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Tema", id);

        topic.Name = dto.Name.Trim();
        topic.Difficulty = dto.Difficulty;
        topic.EstimatedTimeMin = dto.EstimatedTimeMin;   // Fase 8.4
        _topics.Update(topic);
        await _unitOfWork.SaveChangesAsync(ct);

        return topic.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var topic = await _topics.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Tema", id);

        _topics.Remove(topic);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Aprobar un tema (change separar-practica-y-repaso-espaciado): sella
    /// <c>ApprovedAt</c> en TODAS sus tarjetas que estaban en práctica, dejando
    /// intactas las ya aprobadas. Es una acción MANUAL: el sistema nunca aprueba solo.
    ///
    /// Resiembra del primer repaso: las tarjetas SIN historial (Repetitions = 0 y sin
    /// LastResult) quedan agendadas desde la fecha de aprobación, no desde que se
    /// crearon — así una tarjeta creada hace semanas no aparece con atraso que el
    /// usuario nunca eligió. Las que YA tienen historial conservan su agenda intacta
    /// (es un dato real ganado con repasos reales). NO se fabrican calificaciones.
    /// </summary>
    public async Task ApproveAsync(Guid id, CancellationToken ct = default)
    {
        if (!await _topics.ExistsAsync(id, ct))
            throw new NotFoundException("Tema", id);

        var ahora = DateTime.UtcNow;
        var cards = await _cards.ListByTopicWithScheduleTrackedAsync(id, ct);

        foreach (var card in cards)
        {
            // Solo las que estaban EN PRÁCTICA: aprobar es idempotente sobre las ya aprobadas.
            if (card.ApprovedAt is not null) continue;

            card.ApprovedAt = ahora;
            _cards.Update(card);

            // Resiembra SOLO sin historial. POR QUÉ reusar CreateInitial: es la misma
            // ruta de siembra retrodatada de la carga en bloque de curso (ancla la
            // fecha, no fabrica historial). Repetitions = 0 y LastResult nulo = nunca repasada.
            if (card.Schedule is { Repetitions: 0, LastResult: null })
            {
                card.Schedule.NextReview = Sm2Scheduler.CreateInitial(card.Id, ahora).NextReview;
                _schedules.Update(card.Schedule);
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Devolver un tema a la práctica: pone <c>ApprovedAt</c> en nulo en sus tarjetas
    /// aprobadas, así dejan de aparecer en el repaso espaciado. NO borra la agenda ni
    /// el historial: el intervalo, el factor de facilidad y las calificaciones se
    /// conservan, para que aprobar de nuevo no pierda el progreso ganado.
    /// </summary>
    public async Task ReturnToPracticeAsync(Guid id, CancellationToken ct = default)
    {
        if (!await _topics.ExistsAsync(id, ct))
            throw new NotFoundException("Tema", id);

        var cards = await _cards.ListByTopicWithScheduleTrackedAsync(id, ct);
        foreach (var card in cards)
        {
            if (card.ApprovedAt is null) continue; // ya estaba en práctica
            card.ApprovedAt = null;
            _cards.Update(card);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }
}
