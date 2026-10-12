using Chunker.Application.DTOs.Puente;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Qué convendría hacer un día (Fase 10.4).</summary>
public interface ISugerenciaService
{
    Task<SugerenciasDto> GetAsync(DateOnly fechaLocal, CancellationToken ct = default);
}

/// <summary>
/// Compone los candidatos del día REUTILIZANDO lo que ya calcula el sistema
/// (cola SM-2, hard-start, señal de dominio, pendientes, estimaciones). Aquí no
/// se reimplementa ninguna selección: si algo ya existe, se llama.
///
/// CHUNKER SUGIERE, NO DECIDE. Esta lista son candidatos con su porqué; quien
/// decide qué entra en el día es el planificador (y Irving). Por eso cada ítem
/// lleva `motivo` en texto redactado y `descartable` explícito: para poder
/// aceptar o soltar en segundos, sin culpa.
/// </summary>
public class SugerenciaService : ISugerenciaService
{
    /// <summary>
    /// Cuánto atraso, EN PROPORCIÓN al intervalo previsto, convierte un repaso
    /// en urgente.
    ///
    /// POR QUÉ PROPORCIONAL Y NO UN UMBRAL FIJO DE DÍAS: el intervalo que
    /// calcula SM-2 ya es una predicción de cuándo tu recuerdo baja al nivel
    /// objetivo. Llegar 1 día tarde a una tarjeta de intervalo 2 días es un
    /// desvío enorme; llegar 1 día tarde a una de 60 no es nada. Un umbral fijo
    /// trataría ambos casos igual — justo lo que el espaciado existe para
    /// evitar. Además el olvido es gradual: no hay un día en que la memoria se
    /// rompa de golpe.
    /// </summary>
    public const double FraccionAtrasoUrgente = 0.30;

    /// <summary>Piso: por debajo de 1 día de atraso nada es urgente (y cubre el intervalo 0 de las nuevas).</summary>
    public const int PisoAtrasoDias = 1;

    private readonly ICardRepository _cards;
    private readonly IStudyRepository _study;
    private readonly IStudyService _studyService;
    private readonly IPuenteRepository _puente;
    private readonly IVelocidadRepasoService _velocidad;

    public SugerenciaService(
        ICardRepository cards,
        IStudyRepository study,
        IStudyService studyService,
        IPuenteRepository puente,
        IVelocidadRepasoService velocidad)
    {
        _cards = cards;
        _study = study;
        _studyService = studyService;
        _puente = puente;
        _velocidad = velocidad;
    }

    public async Task<SugerenciasDto> GetAsync(DateOnly fechaLocal, CancellationToken ct = default)
    {
        var velocidad = await _velocidad.CalcularAsync(ct);
        var items = new List<SugerenciaItemDto>();

        items.AddRange(await RepasosAsync(fechaLocal, velocidad.SegundosPorTarjeta, ct));
        items.AddRange(await TemasDificilesAsync(ct));
        items.AddRange(await PendientesAsync(ct));
        items.AddRange(await EstimadosAsync(ct));

        // ORDEN FIJO Y DETERMINISTA para que el planificador no reordene:
        // 1) los descartables SIEMPRE al final; 2) por urgencia; 3) por tipo.
        var ordenTipo = new Dictionary<string, int>
        {
            [TipoSugerencia.Repaso.Nombre()] = 0,
            [TipoSugerencia.TemaDificil.Nombre()] = 1,
            [TipoSugerencia.Pendiente.Nombre()] = 2,
            [TipoSugerencia.EstimadoSinConsumir.Nombre()] = 3,
        };
        var ordenUrgencia = new Dictionary<string, int>
        {
            [UrgenciaSugerencia.Vencido.Nombre()] = 0,
            [UrgenciaSugerencia.ATiempo.Nombre()] = 1,
            [UrgenciaSugerencia.Opcional.Nombre()] = 2,
        };

        var ordenados = items
            .OrderBy(i => i.Descartable ? 1 : 0)
            .ThenBy(i => ordenUrgencia.GetValueOrDefault(i.Urgencia, 9))
            .ThenBy(i => ordenTipo.GetValueOrDefault(i.Tipo, 9))
            .ToList();

        // El total suma solo lo NO descartable: es lo que el planificador
        // contrasta contra las horas reales del día.
        var minutosTotales = ordenados
            .Where(i => !i.Descartable)
            .Sum(i => i.MinutosEstimados ?? 0);

        return new SugerenciasDto(fechaLocal, minutosTotales, velocidad, ordenados);
    }

    // ------------------------------- repaso -------------------------------

    private async Task<List<SugerenciaItemDto>> RepasosAsync(
        DateOnly fecha, int segundosPorTarjeta, CancellationToken ct)
    {
        // Todo lo que vence HASTA el final del día pedido (incluye lo ya vencido).
        var (_, hastaUtc) = EvidenciaService.RangoUtcDelDiaLocal(fecha);
        var due = await _cards.ListDueAsync(hastaUtc, ct);
        if (due.Count == 0) return new();

        // Señal de dominio (Fase 6) → marca temas descartables sin costo.
        var dominio = await _studyService.GetDominioAsync(ct);
        var temasDominados = dominio.Dominados.Select(d => d.TopicId).ToHashSet();

        // Señal anti-ilusión (D-41): sube la urgencia aunque no esté vencida.
        var recientes = await _study.GetRecentCalificacionesAsync(due.Select(c => c.Id).ToList(), ct);

        var referencia = hastaUtc;

        return due
            .Where(c => c.Note?.Topic is not null)
            // Se agrupa por el ID del tema, NO por el objeto Topic: la consulta
            // viene sin seguimiento (AsNoTracking) y EF materializa una
            // instancia de Topic distinta por cada tarjeta, así que agrupar por
            // referencia daba un grupo de UNA tarjeta por cada tarjeta.
            .GroupBy(c => c.Note!.Topic!.Id)
            .Select(g =>
            {
                var tema = g.First().Note!.Topic!;
                var tarjetas = g.Count();

                // Atraso del grupo = el de la tarjeta más atrasada.
                var diasAtraso = g.Max(c => (int)Math.Floor((referencia - c.Schedule!.ProximoRepaso).TotalDays));
                // Umbral proporcional al intervalo previsto, con piso de 1 día.
                var intervaloTipico = g.Max(c => c.Schedule!.Intervalo);
                var umbral = Math.Max(PisoAtrasoDias, (int)Math.Round(intervaloTipico * FraccionAtrasoUrgente));

                var hayIlusion = g.Any(c =>
                    recientes.TryGetValue(c.Id, out var lista) && IlusionDetector.EsIlusion(lista));

                var dominado = temasDominados.Contains(tema.Id);

                var urgencia = dominado
                    ? UrgenciaSugerencia.Opcional
                    : (hayIlusion || diasAtraso >= umbral)
                        ? UrgenciaSugerencia.Vencido
                        : UrgenciaSugerencia.ATiempo;

                var minutos = (int)Math.Ceiling(tarjetas * segundosPorTarjeta / 60.0);

                return new SugerenciaItemDto(
                    TipoSugerencia.Repaso.Nombre(),
                    $"Repasar {tarjetas} {(tarjetas == 1 ? "tarjeta" : "tarjetas")} de {tema.Nombre}",
                    tema.SubjectId,
                    tema.Subject?.Nombre,
                    tema.Subject?.Tipo.ToString(),
                    tema.Id,
                    tema.Nombre,
                    minutos,
                    urgencia.Nombre(),
                    dominado,
                    "Repaso espaciado (SM-2)",
                    dominado
                        ? MotivosSugerencia.RepasoDominado(tarjetas, tema.Nombre)
                        : MotivosSugerencia.Repaso(tarjetas, diasAtraso, hayIlusion));
            })
            .ToList();
    }

    // ---------------------------- tema difícil ----------------------------

    private async Task<List<SugerenciaItemDto>> TemasDificilesAsync(CancellationToken ct)
    {
        // Reutiliza el hard-start existente: temas por dificultad desc.
        var temas = await _studyService.GetHardStartAsync(ct);

        return temas
            .Where(t => t.Dificultad is >= 4 && t.Notas > 0)   // solo lo realmente duro
            .Take(2)                                           // no inundar el día
            .Select(t => new SugerenciaItemDto(
                TipoSugerencia.TemaDificil.Nombre(),
                $"Empezar por lo difícil: {t.TopicNombre}",
                t.SubjectId, t.SubjectNombre, null,
                t.TopicId, t.TopicNombre,
                null,                                          // el estimado del tema lo aporta 'estimadoSinConsumir'
                UrgenciaSugerencia.ATiempo.Nombre(),
                false,
                "Empezar por lo difícil + modo difuso",
                MotivosSugerencia.TemaDificil(t.TopicNombre, t.Dificultad)))
            .ToList();
    }

    // ----------------------------- pendientes -----------------------------

    private async Task<List<SugerenciaItemDto>> PendientesAsync(CancellationToken ct)
    {
        var porTema = await _puente.GetPendientesPorTemaAsync(ct);

        return porTema
            .Take(3)
            .Select(p => new SugerenciaItemDto(
                TipoSugerencia.Pendiente.Nombre(),
                $"Retomar {p.Abiertos} {(p.Abiertos == 1 ? "pendiente" : "pendientes")} de {p.Tema}",
                p.SubjectId, p.Materia, p.TipoMateria.ToString(),
                p.TopicId, p.Tema,
                null,                                          // un cabo suelto no tiene duración conocida
                UrgenciaSugerencia.ATiempo.Nombre(),
                false,
                "Cerrar ciclos abiertos",
                MotivosSugerencia.Pendiente(p.Abiertos, p.Tema, p.PrimerTexto)))
            .ToList();
    }

    // ------------------------ estimado sin consumir ------------------------

    private async Task<List<SugerenciaItemDto>> EstimadosAsync(CancellationToken ct)
    {
        var estimaciones = await _puente.GetEstimacionesTrabajoAsync(ct);

        return estimaciones
            .Take(3)
            .Select(e =>
            {
                var restan = e.EstimadoMin - e.RealMin;
                return new SugerenciaItemDto(
                    TipoSugerencia.EstimadoSinConsumir.Nombre(),
                    $"Avanzar {e.Tema} (~{restan} min restantes)",
                    e.SubjectId, e.Materia, nameof(TipoMateria.Trabajo),
                    e.TopicId, e.Tema,
                    restan,
                    UrgenciaSugerencia.Opcional.Nombre(),
                    false,
                    "Estimación vs. tiempo real",
                    MotivosSugerencia.EstimadoSinConsumir(e.Tema, restan, e.EstimadoMin, e.RealMin));
            })
            .ToList();
    }
}
