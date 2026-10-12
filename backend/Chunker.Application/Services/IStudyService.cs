using Chunker.Application.DTOs.Cards;
using Chunker.Application.DTOs.Study;

namespace Chunker.Application.Services;

/// <summary>
/// Casos de uso de "práctica inteligente" (Fase 5.4): convierten el historial
/// (`ReviewLog`) y la dificultad en selección de estudio.
/// </summary>
public interface IStudyService
{
    /// <summary>Cola due priorizada por TASA DE FALLO (práctica deliberada, ficha 8).</summary>
    Task<List<DueCardDto>> GetDeliberateAsync(CancellationToken ct = default);

    /// <summary>Temas ordenados por dificultad desc (hard-start, ficha 19).</summary>
    Task<List<HardStartTopicDto>> GetHardStartAsync(CancellationToken ct = default);

    /// <summary>
    /// Sesión INTERCALADA (ficha 7): tarjetas de 2–3 temas alternadas entre sí.
    /// Si no se pasan temas, se sugieren automáticamente los de más tarjetas.
    /// </summary>
    Task<InterleavedSessionDto> GetInterleavedAsync(List<Guid> temaIds, CancellationToken ct = default);

    /// <summary>
    /// Fase 6.4: señal de rotación de bancos — temas ya dominados (pide un set
    /// más difícil) y tarjetas atascadas (reescríbelas). Solo lectura.
    /// </summary>
    Task<SenalesDominioDto> GetDominioAsync(CancellationToken ct = default);

    /// <summary>
    /// Fase 11.1: notas que se escribieron y nunca se convirtieron en tarjetas.
    /// Solo materias de Estudio, de días anteriores a hoy y dentro de la ventana
    /// de 14 días. Solo AVISA: la conversión sigue siendo manual y deliberada.
    /// </summary>
    Task<NotasSinTarjetasDto> GetNotasSinTarjetasAsync(CancellationToken ct = default);

    /// <summary>
    /// Fase 11.3: tarjetas marcadas como problemáticas en alguna ronda y que
    /// AÚN no se han editado. El reporte se cierra por derivación, sin botón.
    /// </summary>
    Task<List<TarjetaReportadaDto>> GetTarjetasReportadasAsync(CancellationToken ct = default);
}
