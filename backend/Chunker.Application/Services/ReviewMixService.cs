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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateReviewMixDto> _createValidator;

    // CONCEPTO: el servicio NO recibe repositorio de tarjetas. El borrado nunca las toca por construcción
    // (solo borra la fila de la mezcla); la garantía "borrar mezcla no toca tarjetas" la verifica el test
    // de servicio por el estado de la base/fakes, no por la inyección de dependencias.
    public ReviewMixService(
        IReviewMixRepository mixes,
        IRepository<Subject> subjects,
        IUnitOfWork unitOfWork,
        IValidator<CreateReviewMixDto> createValidator)
    {
        _mixes = mixes;
        _subjects = subjects;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
    }

    public async Task<ReviewMixDto> CreateAsync(CreateReviewMixDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        // CONCEPTO: la clave compuesta (ReviewMixId, SubjectId) de la puente no admite repetidos, así que
        // se deduplican los ids antes de guardar.
        var ids = dto.SubjectIds.Distinct().ToList();

        // CONCEPTO: integridad a nivel de aplicación: cada materia debe existir ANTES de guardar, para que
        // una mezcla nunca apunte a una materia fantasma. Si falta alguna, no se guarda nada.
        var existentes = await _subjects.ListAsync(s => ids.Contains(s.Id), ct);
        if (existentes.Count != ids.Count)
        {
            throw new ValidationException(
                "Una o más materias de la mezcla no existen.",
                new[] { new ValidationFailure(nameof(dto.SubjectIds), "Una o más materias no existen.") });
        }

        var mezcla = new ReviewMix
        {
            Id = Guid.NewGuid(),
            Name = dto.Name.Trim(),
            Subjects = ids.Select(id => new ReviewMixSubject { SubjectId = id }).ToList(),
        };

        await _mixes.AddAsync(mezcla, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(mezcla);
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

    /// <summary>Entidad a DTO: la mezcla expone sus materias como lista de ids.</summary>
    private static ReviewMixDto ToDto(ReviewMix m) =>
        new(m.Id, m.Name, m.Subjects.Select(s => s.SubjectId).ToList());
}
