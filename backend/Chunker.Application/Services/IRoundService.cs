using Chunker.Application.DTOs.Rounds;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de rondas de práctica de entrevista (Fase 6.2/6.3/6.5).</summary>
public interface IRoundService
{
    /// <summary>Arma una ronda (elige y ordena las tarjetas) y la devuelve lista para practicar.</summary>
    Task<RoundDetailDto> CrearAsync(CreateRoundDto dto, CancellationToken ct = default);

    /// <summary>Historial de rondas, más recientes primero.</summary>
    Task<List<RoundSummaryDto>> ListAsync(CancellationToken ct = default);

    /// <summary>Detalle de una ronda (para practicar, retomar o revisar).</summary>
    Task<RoundDetailDto> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>La última ronda abierta (para ofrecer retomarla); null si no hay.</summary>
    Task<RoundDetailDto?> GetLatestOpenAsync(CancellationToken ct = default);

    /// <summary>Guarda mi respuesta (y auto-marcado opcional) a una tarjeta de la ronda.</summary>
    Task SaveAnswerAsync(Guid id, SaveAnswerDto dto, CancellationToken ct = default);

    /// <summary>Cierra la ronda (fija ClosedAt): queda lista para evaluar.</summary>
    Task<RoundDetailDto> CerrarAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// "Practicar de nuevo" (A2g): arma una ronda Selection barajada con las tarjetas que siguen vivas
    /// de la ronda dada (omite las borradas).
    /// </summary>
    Task<RoundDetailDto> RepetirAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Markdown de la ronda para pegar a Claude (Fase 6.3). Con conPrompt=true
    /// (Fase 11.4) antepone el prompt de evaluación: un solo pegado lleva
    /// instrucciones + ronda.
    /// </summary>
    Task<RoundMarkdownDto> GetMarkdownAsync(Guid id, bool conPrompt = false, CancellationToken ct = default);
}
