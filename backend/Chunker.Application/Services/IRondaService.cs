using Chunker.Application.DTOs.Rondas;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de rondas de práctica de entrevista (Fase 6.2/6.3/6.5).</summary>
public interface IRondaService
{
    /// <summary>Arma una ronda (elige y ordena las tarjetas) y la devuelve lista para practicar.</summary>
    Task<RondaDetalleDto> CrearAsync(CrearRondaDto dto, CancellationToken ct = default);

    /// <summary>Historial de rondas, más recientes primero.</summary>
    Task<List<RondaResumenDto>> ListAsync(CancellationToken ct = default);

    /// <summary>Detalle de una ronda (para practicar, retomar o revisar).</summary>
    Task<RondaDetalleDto> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>La última ronda abierta (para ofrecer retomarla); null si no hay.</summary>
    Task<RondaDetalleDto?> GetUltimaAbiertaAsync(CancellationToken ct = default);

    /// <summary>Guarda mi respuesta (y auto-marcado opcional) a una tarjeta de la ronda.</summary>
    Task GuardarRespuestaAsync(Guid id, GuardarRespuestaDto dto, CancellationToken ct = default);

    /// <summary>Cierra la ronda (fija CerradaAt): queda lista para evaluar.</summary>
    Task<RondaDetalleDto> CerrarAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Markdown de la ronda para pegar a Claude (Fase 6.3). Con conPrompt=true
    /// (Fase 11.4) antepone el prompt de evaluación: un solo pegado lleva
    /// instrucciones + ronda.
    /// </summary>
    Task<RondaMarkdownDto> GetMarkdownAsync(Guid id, bool conPrompt = false, CancellationToken ct = default);
}
