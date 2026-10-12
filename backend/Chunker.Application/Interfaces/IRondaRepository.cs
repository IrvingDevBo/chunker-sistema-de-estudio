using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de rondas de práctica (Fase 6). Consultas con
/// relaciones (temas, respuestas→tarjeta→nota→tema→materia) que el repositorio
/// genérico no puede expresar.
/// </summary>
public interface IRondaRepository : IRepository<RondaPractica>
{
    /// <summary>Ronda con sus temas y sus respuestas (con la tarjeta y su contexto), ordenadas.</summary>
    Task<RondaPractica?> GetDetalleAsync(Guid id, CancellationToken ct = default);

    /// <summary>Historial de rondas (con temas y respuestas, para contar), más recientes primero.</summary>
    Task<List<RondaPractica>> ListResumenAsync(CancellationToken ct = default);

    /// <summary>La última ronda ABIERTA (CerradaAt null), para ofrecer retomarla; null si no hay.</summary>
    Task<RondaPractica?> GetUltimaAbiertaAsync(CancellationToken ct = default);
}
