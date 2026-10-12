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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateTopicDto> _createValidator;
    private readonly IValidator<UpdateTopicDto> _updateValidator;

    public TopicService(
        IRepository<Topic> topics,
        IRepository<Subject> subjects,
        IUnitOfWork unitOfWork,
        IValidator<CreateTopicDto> createValidator,
        IValidator<UpdateTopicDto> updateValidator)
    {
        _topics = topics;
        _subjects = subjects;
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
        return topics.OrderBy(t => t.Nombre).Select(t => t.ToDto()).ToList();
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
            Nombre = dto.Nombre.Trim(),
            Dificultad = dto.Dificultad,
            TiempoEstimadoMin = dto.TiempoEstimadoMin,   // Fase 8.4
            CreatedAt = DateTime.UtcNow
        };

        await _topics.AddAsync(topic, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return topic.ToDto();
    }

    public async Task<TopicDto> UpdateAsync(Guid id, UpdateTopicDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var topic = await _topics.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Tema", id);

        topic.Nombre = dto.Nombre.Trim();
        topic.Dificultad = dto.Dificultad;
        topic.TiempoEstimadoMin = dto.TiempoEstimadoMin;   // Fase 8.4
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
}
