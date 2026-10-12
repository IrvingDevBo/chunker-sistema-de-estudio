using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Interfaces;
using Chunker.Application.Mappings;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// CRUD de materias usando el repositorio GENÉRICO IRepository&lt;Subject&gt;:
/// como Subject no necesita consultas especiales, no hace falta un
/// repositorio específico (contraste con IUserRepository).
/// Flujo de cada operación: validar DTO → cargar/mapear entidad →
/// tocar el repositorio → confirmar con Unit of Work → devolver DTO.
/// </summary>
public class SubjectService : ISubjectService
{
    private readonly IRepository<Subject> _subjects;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateSubjectDto> _createValidator;
    private readonly IValidator<UpdateSubjectDto> _updateValidator;

    public SubjectService(
        IRepository<Subject> subjects,
        IUnitOfWork unitOfWork,
        IValidator<CreateSubjectDto> createValidator,
        IValidator<UpdateSubjectDto> updateValidator)
    {
        _subjects = subjects;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<List<SubjectDto>> GetAllAsync(CancellationToken ct = default)
    {
        var all = await _subjects.GetAllAsync(ct);
        // LINQ: proyección entidad → DTO antes de salir de la capa Application.
        return all.OrderBy(s => s.Nombre).Select(s => s.ToDto()).ToList();
    }

    public async Task<SubjectDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);
        return subject.ToDto();
    }

    public async Task<SubjectDto> CreateAsync(CreateSubjectDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        var subject = dto.ToEntity();
        await _subjects.AddAsync(subject, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return subject.ToDto();
    }

    public async Task<SubjectDto> UpdateAsync(Guid id, UpdateSubjectDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);

        dto.ApplyTo(subject);
        _subjects.Update(subject);
        await _unitOfWork.SaveChangesAsync(ct);

        return subject.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);

        _subjects.Remove(subject);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}
