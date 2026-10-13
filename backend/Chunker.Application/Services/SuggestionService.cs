using Chunker.Application.DTOs.Bridge;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Qué convendría hacer un día (Fase 10.4).</summary>
public interface ISuggestionService
{
    Task<SuggestionsDto> GetAsync(DateOnly fechaLocal, CancellationToken ct = default);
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
public class SuggestionService : ISuggestionService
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
    private readonly IBridgeRepository _puente;
    private readonly IReviewSpeedService _velocidad;

    public SuggestionService(
        ICardRepository cards,
        IStudyRepository study,
        IStudyService studyService,
        IBridgeRepository puente,
        IReviewSpeedService velocidad)
    {
        _cards = cards;
        _study = study;
        _studyService = studyService;
        _puente = puente;
        _velocidad = velocidad;
    }

    public async Task<SuggestionsDto> GetAsync(DateOnly fechaLocal, CancellationToken ct = default)
    {
        var velocidad = await _velocidad.CalculateAsync(ct);
        var items = new List<SuggestionItemDto>();

        items.AddRange(await ReviewsAsync(fechaLocal, velocidad.SecondsPerCard, ct));
        items.AddRange(await HardTopicsAsync(ct));
        items.AddRange(await ActionItemsAsync(ct));
        items.AddRange(await EstimatesAsync(ct));

        // ORDEN FIJO Y DETERMINISTA para que el planificador no reordene:
        // 1) los descartables SIEMPRE al final; 2) por urgencia; 3) por tipo.
        var ordenTipo = new Dictionary<string, int>
        {
            [SuggestionType.Review.Name()] = 0,
            [SuggestionType.HardTopic.Name()] = 1,
            [SuggestionType.ActionItem.Name()] = 2,
            [SuggestionType.UnusedEstimate.Name()] = 3,
        };
        var ordenUrgencia = new Dictionary<string, int>
        {
            [SuggestionUrgency.Overdue.Name()] = 0,
            [SuggestionUrgency.OnTime.Name()] = 1,
            [SuggestionUrgency.Optional.Name()] = 2,
        };

        var ordenados = items
            .OrderBy(i => i.Dismissible ? 1 : 0)
            .ThenBy(i => ordenUrgencia.GetValueOrDefault(i.Urgency, 9))
            .ThenBy(i => ordenTipo.GetValueOrDefault(i.Type, 9))
            .ToList();

        // El total suma solo lo NO descartable: es lo que el planificador
        // contrasta contra las horas reales del día.
        var minutosTotales = ordenados
            .Where(i => !i.Dismissible)
            .Sum(i => i.EstimatedMinutes ?? 0);

        return new SuggestionsDto(fechaLocal, minutosTotales, velocidad, ordenados);
    }

    // ------------------------------- repaso -------------------------------

    private async Task<List<SuggestionItemDto>> ReviewsAsync(
        DateOnly fecha, int segundosPorTarjeta, CancellationToken ct)
    {
        // Todo lo que vence HASTA el final del día pedido (incluye lo ya vencido).
        var (_, toUtc) = EvidenceService.LocalDayUtcRange(fecha);
        var due = await _cards.ListDueAsync(toUtc, ct);
        if (due.Count == 0) return new();

        // Señal de dominio (Fase 6) → marca temas descartables sin costo.
        var dominio = await _studyService.GetMasteryAsync(ct);
        var temasDominados = dominio.Mastered.Select(d => d.TopicId).ToHashSet();

        // Señal anti-ilusión (D-41): sube la urgencia aunque no esté vencida.
        var recientes = await _study.GetRecentGradesAsync(due.Select(c => c.Id).ToList(), ct);

        var referencia = toUtc;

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
                var diasAtraso = g.Max(c => (int)Math.Floor((referencia - c.Schedule!.NextReview).TotalDays));
                // Umbral proporcional al intervalo previsto, con piso de 1 día.
                var intervaloTipico = g.Max(c => c.Schedule!.Interval);
                var umbral = Math.Max(PisoAtrasoDias, (int)Math.Round(intervaloTipico * FraccionAtrasoUrgente));

                var hayIlusion = g.Any(c =>
                    recientes.TryGetValue(c.Id, out var lista) && IllusionDetector.IsIllusion(lista));

                var dominado = temasDominados.Contains(tema.Id);

                var urgencia = dominado
                    ? SuggestionUrgency.Optional
                    : (hayIlusion || diasAtraso >= umbral)
                        ? SuggestionUrgency.Overdue
                        : SuggestionUrgency.OnTime;

                var minutos = (int)Math.Ceiling(tarjetas * segundosPorTarjeta / 60.0);

                return new SuggestionItemDto(
                    SuggestionType.Review.Name(),
                    $"Repasar {tarjetas} {(tarjetas == 1 ? "tarjeta" : "tarjetas")} de {tema.Name}",
                    tema.SubjectId,
                    tema.Subject?.Name,
                    tema.Subject?.Type.ToDb(),
                    tema.Id,
                    tema.Name,
                    minutos,
                    urgencia.Name(),
                    dominado,
                    "Repaso espaciado (SM-2)",
                    dominado
                        ? SuggestionReasons.MasteredReview(tarjetas, tema.Name)
                        : SuggestionReasons.Review(tarjetas, diasAtraso, hayIlusion));
            })
            .ToList();
    }

    // ---------------------------- tema difícil ----------------------------

    private async Task<List<SuggestionItemDto>> HardTopicsAsync(CancellationToken ct)
    {
        // Reutiliza el hard-start existente: temas por dificultad desc.
        var temas = await _studyService.GetHardStartAsync(ct);

        return temas
            .Where(t => t.Difficulty is >= 4 && t.Notes > 0)   // solo lo realmente duro
            .Take(2)                                           // no inundar el día
            .Select(t => new SuggestionItemDto(
                SuggestionType.HardTopic.Name(),
                $"Empezar por lo difícil: {t.TopicName}",
                t.SubjectId, t.SubjectName, null,
                t.TopicId, t.TopicName,
                null,                                          // el estimado del tema lo aporta 'estimadoSinConsumir'
                SuggestionUrgency.OnTime.Name(),
                false,
                "Empezar por lo difícil + modo difuso",
                SuggestionReasons.HardTopic(t.TopicName, t.Difficulty)))
            .ToList();
    }

    // ----------------------------- pendientes -----------------------------

    private async Task<List<SuggestionItemDto>> ActionItemsAsync(CancellationToken ct)
    {
        var porTema = await _puente.GetActionItemsByTopicAsync(ct);

        return porTema
            .Take(3)
            .Select(p => new SuggestionItemDto(
                SuggestionType.ActionItem.Name(),
                $"Retomar {p.Open} {(p.Open == 1 ? "pendiente" : "pendientes")} de {p.Topic}",
                p.SubjectId, p.Subject, p.SubjectType.ToDb(),
                p.TopicId, p.Topic,
                null,                                          // un cabo suelto no tiene duración conocida
                SuggestionUrgency.OnTime.Name(),
                false,
                "Cerrar ciclos abiertos",
                SuggestionReasons.ActionItem(p.Open, p.Topic, p.FirstText)))
            .ToList();
    }

    // ------------------------ estimado sin consumir ------------------------

    private async Task<List<SuggestionItemDto>> EstimatesAsync(CancellationToken ct)
    {
        var estimaciones = await _puente.GetWorkEstimatesAsync(ct);

        return estimaciones
            .Take(3)
            .Select(e =>
            {
                var restan = e.EstimatedMin - e.ActualMin;
                return new SuggestionItemDto(
                    SuggestionType.UnusedEstimate.Name(),
                    $"Avanzar {e.Topic} (~{restan} min restantes)",
                    e.SubjectId, e.Subject, SubjectType.Work.ToDb(),
                    e.TopicId, e.Topic,
                    restan,
                    SuggestionUrgency.Optional.Name(),
                    false,
                    "Estimación vs. tiempo real",
                    SuggestionReasons.UnusedEstimate(e.Topic, restan, e.EstimatedMin, e.ActualMin));
            })
            .ToList();
    }
}
