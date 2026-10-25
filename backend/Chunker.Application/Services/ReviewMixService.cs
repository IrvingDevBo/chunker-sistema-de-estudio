using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.ReviewMixes;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;

namespace Chunker.Application.Services;

/// <summary>
/// Mezclas guardadas (change datos-por-materia-y-mezcla-de-repaso, tarea 4.3). Crear, listar y borrar.
/// Flujo: validar DTO, comprobar que las materias existen, guardar la mezcla y confirmar con Unit of Work.
///
/// CONCEPTO: una mezcla guarda la ELECCIÓN de materias (un preset), no el progreso del repaso (LHTL: el
/// repaso espaciado ya cubre "continuar"). Por eso este servicio solo toca la tabla de mezclas y su puente.
/// </summary>
public class ReviewMixService : IReviewMixService
{
    private readonly IReviewMixRepository _mixes;
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<Topic> _topics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateReviewMixDto> _createValidator;

    // CONCEPTO: el servicio NO recibe repositorio de tarjetas. El borrado nunca las toca por construcción
    // (solo borra la fila de la mezcla); la garantía "borrar mezcla no toca tarjetas" la verifica el test
    // de servicio por el estado de la base/fakes, no por la inyección de dependencias.
    public ReviewMixService(
        IReviewMixRepository mixes,
        IRepository<Subject> subjects,
        IRepository<Topic> topics,
        IUnitOfWork unitOfWork,
        IValidator<CreateReviewMixDto> createValidator)
    {
        _mixes = mixes;
        _subjects = subjects;
        _topics = topics;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
    }

    public async Task<ReviewMixDto> CreateAsync(CreateReviewMixDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        var mezcla = new ReviewMix { Id = Guid.NewGuid(), Name = dto.Name.Trim() };

        if (dto.TopicIds is { Count: > 0 })
        {
            // Mezcla de TEMAS (A1b). Clave compuesta sin repetidos → deduplicar.
            var ids = dto.TopicIds.Distinct().ToList();
            var existentes = await _topics.ListAsync(t => ids.Contains(t.Id), ct);
            if (existentes.Count != ids.Count)
                throw new ValidationException(
                    "Uno o más temas de la mezcla no existen.",
                    new[] { new ValidationFailure(nameof(dto.TopicIds), "Uno o más temas no existen.") });

            mezcla.Topics = ids.Select(id => new ReviewMixTopic { TopicId = id }).ToList();
        }
        else
        {
            // Mezcla de MATERIAS (comportamiento previo).
            var ids = dto.SubjectIds!.Distinct().ToList();
            var existentes = await _subjects.ListAsync(s => ids.Contains(s.Id), ct);
            if (existentes.Count != ids.Count)
                throw new ValidationException(
                    "Una o más materias de la mezcla no existen.",
                    new[] { new ValidationFailure(nameof(dto.SubjectIds), "Una o más materias no existen.") });

            mezcla.Subjects = ids.Select(id => new ReviewMixSubject { SubjectId = id }).ToList();
        }

        await _mixes.AddAsync(mezcla, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Releer con detalles para devolver los temas con el nombre de su materia.
        return ToDto((await _mixes.GetWithDetailsAsync(mezcla.Id, ct))!);
    }

    public async Task<List<ReviewMixDto>> ListAsync(CancellationToken ct = default)
    {
        var mezclas = await _mixes.ListWithSubjectsAsync(ct);
        return mezclas.Select(ToDto).ToList();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var mezcla = await _mixes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Mezcla", id);

        // CONCEPTO: borrar solo la fila de la mezcla. EF y la BD (ON DELETE CASCADE) borran sus filas de la
        // puente; Subject, Topic y Card NO se tocan (design D5: la mezcla es solo un preset).
        _mixes.Remove(mezcla);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Entidad a DTO: ids de materias (si es de materias) y temas con su materia (si es de temas).</summary>
    private static ReviewMixDto ToDto(ReviewMix m) =>
        new(
            m.Id,
            m.Name,
            m.Subjects.Select(s => s.SubjectId).ToList(),
            m.Topics
                .Where(mt => mt.Topic is not null)
                .Select(mt => new ReviewMixTopicDto(mt.TopicId, mt.Topic!.Name, mt.Topic.Subject?.Name ?? ""))
                .ToList());
}
