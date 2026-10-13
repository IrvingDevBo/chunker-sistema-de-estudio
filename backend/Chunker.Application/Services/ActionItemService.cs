using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.ActionItems;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// Pendientes por tarea/tema (Fase 8.3). CRUD pequeño: la lógica interesante
/// no está aquí sino en CUÁNDO se usan — se crean al cerrar un bloque y se
/// releen al abrir el siguiente, cerrando el ciclo entre sesiones.
/// </summary>
public class ActionItemService : IActionItemService
{
    private readonly IRepository<ActionItem> _pendientes;
    private readonly IRepository<Topic> _topics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateActionItemDto> _createValidator;

    public ActionItemService(
        IRepository<ActionItem> pendientes,
        IRepository<Topic> topics,
        IUnitOfWork unitOfWork,
        IValidator<CreateActionItemDto> createValidator)
    {
        _pendientes = pendientes;
        _topics = topics;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
    }

    public async Task<List<ActionItemDto>> GetByTopicAsync(
        Guid topicId, bool soloAbiertos, CancellationToken ct = default)
    {
        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        var lista = await _pendientes.ListAsync(
            p => p.TopicId == topicId && (!soloAbiertos || p.ResolvedAt == null), ct);

        // Abiertos primero y, dentro de cada grupo, los más antiguos arriba:
        // un cabo suelto viejo es el que más pesa. Son pocos por tema, así que
        // ordenar en memoria es más barato que una consulta específica.
        return lista
            .OrderBy(p => p.ResolvedAt.HasValue)
            .ThenBy(p => p.CreatedAt)
            .Select(ToDto)
            .ToList();
    }

    public async Task<ActionItemDto> CreateAsync(
        Guid topicId, CreateActionItemDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        var pendiente = new ActionItem
        {
            Id = Guid.NewGuid(),
            TopicId = topicId,
            Text = dto.Text.Trim(),
            CreatedInSessionId = dto.CreatedInSessionId,
            CreatedAt = DateTime.UtcNow
        };

        await _pendientes.AddAsync(pendiente, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(pendiente);
    }

    public async Task<ActionItemDto> ResolverAsync(Guid id, CancellationToken ct = default)
    {
        var pendiente = await _pendientes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Pendiente", id);

        // Idempotente: resolver dos veces no falla ni mueve la fecha original.
        pendiente.ResolvedAt ??= DateTime.UtcNow;

        _pendientes.Update(pendiente);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(pendiente);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var pendiente = await _pendientes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Pendiente", id);

        _pendientes.Remove(pendiente);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static ActionItemDto ToDto(ActionItem p) =>
        new(p.Id, p.TopicId, p.Text, p.CreatedInSessionId, p.CreatedAt, p.ResolvedAt);
}
