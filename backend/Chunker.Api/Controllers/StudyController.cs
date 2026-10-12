using Chunker.Application.DTOs.Cards;
using Chunker.Application.DTOs.Study;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Práctica inteligente (PRD Fase 5.4). Endpoints que convierten el historial
/// (`ReviewLog`) y la dificultad existente en modos de estudio: práctica
/// deliberada, hard-start e intercalado real.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class StudyController : ControllerBase
{
    private readonly IStudyService _study;

    public StudyController(IStudyService study) => _study = study;

    /// <summary>Cola de repaso priorizada por lo que MÁS se falla (práctica deliberada).</summary>
    [HttpGet("reviews/deliberate")]
    [ProducesResponseType(typeof(List<DueCardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DueCardDto>>> GetDeliberate(CancellationToken ct) =>
        Ok(await _study.GetDeliberateAsync(ct));

    /// <summary>Temas ordenados por dificultad (empezar por lo difícil).</summary>
    [HttpGet("study/hard-start")]
    [ProducesResponseType(typeof(List<HardStartTopicDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HardStartTopicDto>>> GetHardStart(CancellationToken ct) =>
        Ok(await _study.GetHardStartAsync(ct));

    /// <summary>
    /// Sesión intercalada de 2–3 temas alternados. `temas` es una lista de ids
    /// separados por coma; si se omite, se sugieren automáticamente.
    /// </summary>
    [HttpGet("study/interleaved")]
    [ProducesResponseType(typeof(InterleavedSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InterleavedSessionDto>> GetInterleaved(
        [FromQuery] string? temas, CancellationToken ct)
    {
        var ids = (temas ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : (Guid?)null)
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .ToList();

        return Ok(await _study.GetInterleavedAsync(ids, ct));
    }

    /// <summary>
    /// Señal de rotación de bancos (Fase 6.4): temas dominados (pide un set más
    /// difícil) y tarjetas atascadas (reescríbelas). Solo lectura.
    /// </summary>
    [HttpGet("study/dominio")]
    [ProducesResponseType(typeof(SenalesDominioDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SenalesDominioDto>> GetDominio(CancellationToken ct) =>
        Ok(await _study.GetDominioAsync(ct));

    /// <summary>
    /// Fase 11.1: notas escritas que nunca se convirtieron en tarjetas (de días
    /// anteriores, dentro de los últimos 14 días, solo materias de Estudio).
    /// Solo lectura: el sistema AVISA, no genera tarjetas.
    /// </summary>
    [HttpGet("study/notas-sin-tarjetas")]
    [ProducesResponseType(typeof(NotasSinTarjetasDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<NotasSinTarjetasDto>> GetNotasSinTarjetas(CancellationToken ct) =>
        Ok(await _study.GetNotasSinTarjetasAsync(ct));

    /// <summary>
    /// Fase 11.3: tarjetas marcadas como problemáticas en una ronda y todavía
    /// sin editar. El reporte se cierra solo al editar la tarjeta.
    /// </summary>
    [HttpGet("study/tarjetas-reportadas")]
    [ProducesResponseType(typeof(List<TarjetaReportadaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TarjetaReportadaDto>>> GetTarjetasReportadas(CancellationToken ct) =>
        Ok(await _study.GetTarjetasReportadasAsync(ct));
}
