using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Plans;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// Planner nocturno. Orquesta cargar/validar/persistir; el "por qué" pedagógico
/// (1–3 ítems, momento nocturno) vive en los comentarios de las entidades y en
/// el validador.
/// </summary>
public class PlanService : IPlanService
{
    private readonly IPlanRepository _plans;
    private readonly IRepository<PlanItem> _planItems;
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<Topic> _topics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreatePlanDto> _createValidator;
    private readonly IValidator<UpdatePlanDto> _updateValidator;

    public PlanService(
        IPlanRepository plans,
        IRepository<PlanItem> planItems,
        IRepository<Subject> subjects,
        IRepository<Topic> topics,
        IUnitOfWork unitOfWork,
        IValidator<CreatePlanDto> createValidator,
        IValidator<UpdatePlanDto> updateValidator)
    {
        _plans = plans;
        _planItems = planItems;
        _subjects = subjects;
        _topics = topics;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    // "Hoy" en fecha LOCAL del equipo, no UTC: el planner es un concepto humano
    // ("lo que estudio hoy") y esta es una app local que corre en la PC del
    // usuario, así que DateTime.Now es su fecha real. (Los stats usan UTC; esa
    // diferencia menor queda registrada como decisión de alcance.)
    private static DateOnly Hoy() => DateOnly.FromDateTime(DateTime.Now);

    public async Task<DailyPlanDto?> GetTodayAsync(CancellationToken ct = default) =>
        await GetByDateAsync(Hoy(), ct);

    public async Task<DailyPlanDto?> GetByDateAsync(DateOnly fecha, CancellationToken ct = default)
    {
        var plan = await _plans.GetByDateWithDetailsAsync(fecha, ct);
        return plan is null ? null : ToDto(plan);
    }

    public async Task<DailyPlanDto> CreateAsync(CreatePlanDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        var fecha = dto.Date ?? Hoy();

        // 1 plan por fecha: si ya existe, se edita con PUT, no se duplica.
        if (await _plans.ExistsForDateAsync(fecha, ct))
            throw new ConflictException($"Ya existe un plan para el {fecha:yyyy-MM-dd}. Edítalo en vez de crear otro.");

        var plan = new DailyPlan
        {
            Id = Guid.NewGuid(),
            Date = fecha,
            CreatedAt = DateTime.UtcNow
        };
        plan.Items = await BuildItemsAsync(plan.Id, dto.Items, ct);

        await _plans.AddAsync(plan, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Releer con detalles para devolver los nombres de materia/tema.
        return ToDto((await _plans.GetByIdWithDetailsAsync(plan.Id, ct))!);
    }

    public async Task<DailyPlanDto> UpdateAsync(Guid id, UpdatePlanDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var plan = await _plans.GetByIdWithDetailsAsync(id, ct)
            ?? throw new NotFoundException("Plan", id);

        // Reemplazo total de ítems (la UI manda el estado final). En vez de
        // mutar la colección de navegación (Clear + Add), que dejaba el change
        // tracker en un estado que provocaba UPDATE de filas inexistentes
        // (0 filas → DbUpdateConcurrencyException — bug de esta fase, ver
        // COMANDOS), se opera EXPLÍCITAMENTE sobre la tabla PlanItems:
        // borrar los viejos, insertar los nuevos. Es más claro y determinista.
        foreach (var viejo in plan.Items.ToList())
            _planItems.Remove(viejo);
        foreach (var nuevo in await BuildItemsAsync(plan.Id, dto.Items, ct))
            await _planItems.AddAsync(nuevo, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto((await _plans.GetByIdWithDetailsAsync(id, ct))!);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _plans.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Plan", id);

        _plans.Remove(plan); // los ítems caen en cascada
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Valida existencia y coherencia de las anclas y construye los ítems.</summary>
    private async Task<List<PlanItem>> BuildItemsAsync(
        Guid planId, List<CreatePlanItemDto> dtos, CancellationToken ct)
    {
        var items = new List<PlanItem>();
        foreach (var dto in dtos)
        {
            // Verificar que las anclas existan y que el tema pertenezca a la
            // materia (integridad referencial en la capa de negocio → 404/409
            // claros en vez de un error de FK crudo).
            if (dto.SubjectId is { } subjectId && !await _subjects.ExistsAsync(subjectId, ct))
                throw new NotFoundException("Materia", subjectId);

            if (dto.TopicId is { } topicId)
            {
                var topic = await _topics.GetByIdAsync(topicId, ct)
                    ?? throw new NotFoundException("Tema", topicId);
                if (topic.SubjectId != dto.SubjectId)
                    throw new ConflictException("El tema no pertenece a la materia indicada.");
            }

            items.Add(new PlanItem
            {
                Id = Guid.NewGuid(),
                DailyPlanId = planId,
                Text = dto.Text.Trim(),
                SubjectId = dto.SubjectId,
                TopicId = dto.TopicId
            });
        }
        return items;
    }

    private static DailyPlanDto ToDto(DailyPlan plan) => new(
        plan.Id,
        plan.Date,
        plan.Items
            .Select(i => new PlanItemDto(
                i.Id, i.Text,
                i.SubjectId, i.Subject?.Name,
                i.TopicId, i.Topic?.Name))
            .ToList());
}
