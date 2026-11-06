using Chunker.Application.Common;
using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.DTOs.Study;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>
/// Política de "práctica inteligente". Orquesta consultas (StudyRepository +
/// CardRepository) y aplica la lógica de selección/ponderación/alternancia.
/// No hay modelo nuevo: todo sale de ReviewLog y de la dificultad existente.
/// </summary>
public class StudyService : IStudyService
{
    private readonly IStudyRepository _study;
    private readonly ICardRepository _cards;

    public StudyService(IStudyRepository study, ICardRepository cards)
    {
        _study = study;
        _cards = cards;
    }

    public async Task<List<DueCardDto>> GetDeliberateAsync(CancellationToken ct = default)
    {
        var due = await _cards.ListDueAsync(DateTime.UtcNow, ct: ct);
        if (due.Count == 0) return new();

        var stats = await _study.GetFailureStatsAsync(ct);
        var recientes = await _study.GetRecentGradesAsync(due.Select(c => c.Id).ToList(), ct);

        double Tasa(Card c) =>
            stats.TryGetValue(c.Id, out var s) && s.Total > 0 ? (double)s.Fallos / s.Total : 0;

        // Más fallado primero (práctica deliberada); a igualdad, lo que venció antes.
        return due
            .OrderByDescending(Tasa)
            .ThenBy(c => c.Schedule?.NextReview)
            .Select(c => ToDueDto(c, recientes))
            .ToList();
    }

    public Task<List<HardStartTopicDto>> GetHardStartAsync(CancellationToken ct = default) =>
        _study.GetTopicsByDifficultyAsync(ct);

    public async Task<InterleavedSessionDto> GetInterleavedAsync(List<Guid> temaIds, CancellationToken ct = default)
    {
        // Auto-sugerencia: si no se eligieron temas, tomar hasta 3 con más notas.
        if (temaIds.Count == 0)
        {
            var sugeridos = (await _study.GetTopicsByDifficultyAsync(ct))
                .Where(t => t.Notes > 0)
                .OrderByDescending(t => t.Notes)
                .Take(3)
                .Select(t => t.TopicId)
                .ToList();
            temaIds = sugeridos;
        }

        if (temaIds.Count < 2)
            throw new ConflictException("El intercalado necesita al menos 2 temas (con tarjetas).");

        var cards = await _study.ListCardsByTopicsAsync(temaIds, ct);

        // ALTERNAR (round-robin) las tarjetas por tema: t1[0], t2[0], t3[0],
        // t1[1], t2[1]… Esto es el intercalado real — mezclar a propósito, no
        // solo barajar. Fuerza a cambiar de estrategia entre temas (ficha 7).
        var porTema = cards
            .GroupBy(c => c.Note!.TopicId)
            .Select(g => g.ToList())
            .ToList();

        var alternadas = new List<Card>();
        var maxLen = porTema.Count == 0 ? 0 : porTema.Max(g => g.Count);
        for (int i = 0; i < maxLen; i++)
            foreach (var grupo in porTema)
                if (i < grupo.Count)
                    alternadas.Add(grupo[i]);

        // Nombres de los temas realmente incluidos (en el orden de aparición).
        var nombres = porTema
            .Select(g => g[0].Note!.Topic!.Name)
            .ToList();

        return new InterleavedSessionDto(
            nombres,
            alternadas.Select(c => ToDueDto(c, null)).ToList());
    }

    public async Task<MasterySignalsDto> GetMasteryAsync(CancellationToken ct = default)
    {
        var contextos = await _study.GetCardContextsAsync(ct);
        if (contextos.Count == 0)
            return new MasterySignalsDto(new(), new());

        // Reutiliza los mismos insumos que la práctica deliberada / anti-ilusión:
        // (fallos, total) por tarjeta y las calificaciones recientes.
        var stats = await _study.GetFailureStatsAsync(ct);
        var recientes = await _study.GetRecentGradesAsync(contextos.Select(c => c.CardId).ToList(), ct);

        // --- Temas DOMINADOS: agrupamos las tarjetas por tema y aplicamos la
        // función pura. Aciertos = Total - Fallos (fallo = otraVez|dificil).
        var dominados = new List<MasteredTopicDto>();
        foreach (var grupo in contextos.GroupBy(c => c.TopicId))
        {
            var totales = new List<int>();
            var aciertos = new List<int>();
            foreach (var card in grupo)
            {
                var (fallos, total) = stats.TryGetValue(card.CardId, out var s) ? s : (0, 0);
                totales.Add(total);
                aciertos.Add(total - fallos);
            }

            if (MasteryDetector.IsTopicMastered(totales, aciertos, out var tasa))
            {
                var primero = grupo.First();
                dominados.Add(new MasteredTopicDto(
                    primero.TopicId, primero.TopicName, primero.SubjectName,
                    grupo.Count(), Math.Round(tasa, 2)));
            }
        }

        // --- Tarjetas ATASCADAS: últimos 3 repasos todos fallo.
        var atascadas = contextos
            .Where(c => recientes.TryGetValue(c.CardId, out var lista) && MasteryDetector.IsStuck(lista))
            .Select(c => new StuckCardDto(c.CardId, c.Question, c.TopicName, c.SubjectName))
            .ToList();

        return new MasterySignalsDto(
            dominados.OrderByDescending(d => d.HitRate).ToList(),
            atascadas);
    }

    // ---------------------------- Fase 11.1 ----------------------------

    /// <summary>
    /// Desde qué antigüedad una nota sin tarjetas empieza a reclamar. Uno: la
    /// nota de HOY no molesta — aún estás en esa sesión y el paso de crear las
    /// tarjetas es parte de ella.
    /// </summary>
    private const int DiasMinimos = 1;

    /// <summary>
    /// Hasta cuándo tiene sentido avisar. Pasados 14 días la nota ya no es
    /// material recuperable, es arqueología: convertirla exige releerla entera.
    /// El tope existe para que la lista no crezca para siempre — una alerta que
    /// no se puede accionar se aprende a ignorar, y entonces deja de avisar de
    /// las que sí importan.
    /// </summary>
    private const int DiasMaximos = 14;

    public async Task<NotesWithoutCardsDto> GetNotesWithoutCardsAsync(CancellationToken ct = default)
    {
        // La ventana se razona en días LOCALES y se traduce a UTC antes de
        // consultar (mismo criterio que el puente de la Fase 10: la BD guarda
        // UTC y el día del usuario es local).
        var hoyLocal = DateOnly.FromDateTime(DateTime.Now);
        var (fromUtc, _) = LocalDay.UtcRange(hoyLocal.AddDays(-DiasMaximos));
        var (_, toUtc) = LocalDay.UtcRange(hoyLocal.AddDays(-DiasMinimos));

        var notas = await _study.GetNotesWithoutCardsAsync(fromUtc, toUtc, ct);

        return new NotesWithoutCardsDto(
            notas.Count,
            notas
                .Select(n => new NoteWithoutCardsDto(
                    n.Id, n.Title, n.SubjectName, n.TopicName, n.TopicId, n.SubjectId,
                    Math.Max(0, (hoyLocal.DayNumber - DateOnly.FromDateTime(n.CreatedAt.ToLocalTime()).DayNumber))))
                .ToList());
    }

    // ---------------------------- Fase 11.3 ----------------------------

    /// <summary>A2h: una tarjeta entra al panel por fallas con 3 o más "fallé" desde su última edición.</summary>
    private const int FailThreshold = 3;

    public async Task<List<ReportedCardDto>> GetReportedCardsAsync(CancellationToken ct = default)
    {
        var marcas = await _study.GetProblemFlagsAsync(ct);
        var porFallas = (await _study.GetCardsFailedSinceEditAsync(FailThreshold, ct))
            .ToDictionary(f => f.CardId);
        // D3: la marca "revisar" del repaso también reporta la tarjeta (se cierra al editarla).
        var porRevisar = (await _study.GetOpenReviewRequestsAsync(ct)).ToDictionary(r => r.CardId);

        // Origins: sin duplicados y en el orden Round, ReviewFlag, Fails.
        List<string> Origenes(bool ronda, Guid cardId)
        {
            var lista = new List<string>();
            if (ronda) lista.Add("Round");
            if (porRevisar.ContainsKey(cardId)) lista.Add("ReviewFlag");
            if (porFallas.ContainsKey(cardId)) lista.Add("Fails");
            return lista;
        }

        var reportadas = marcas
            // AQUÍ está la política: una marca sigue ABIERTA mientras la tarjeta
            // no se haya editado DESPUÉS de marcarla. No hay botón de "resolver"
            // ni columna de estado — arreglar la tarjeta ES resolver el reporte,
            // y lo que se puede derivar no se almacena (como Card.Marker).
            .Where(m => m.CardUpdatedAt is null || m.CardUpdatedAt <= m.FlaggedAt)
            // Una tarjeta marcada en varias rondas aparece UNA vez: los avisos se
            // combinan con OR y las observaciones se apilan.
            .GroupBy(m => m.CardId)
            .Select(g =>
            {
                var ultima = g.OrderByDescending(m => m.FlaggedAt).First();
                DateTime? fechaRevisar = porRevisar.TryGetValue(g.Key, out var rv) ? rv.RequestedAt : null;
                return new ReportedCardDto(
                    g.Key,
                    ultima.Question,
                    ultima.NoteId,
                    ultima.TopicName,
                    ultima.SubjectName,
                    ultima.SubjectId,
                    ultima.TopicId,
                    g.Any(m => m.QuestionFlagged),
                    g.Any(m => m.MetaphorFlagged),
                    g.Where(m => !string.IsNullOrWhiteSpace(m.Remark))
                        .OrderByDescending(m => m.FlaggedAt)
                        .Select(m => m.Remark!)
                        .ToList(),
                    // La fecha más reciente entre las fuentes.
                    fechaRevisar is not null && fechaRevisar > ultima.FlaggedAt ? fechaRevisar.Value : ultima.FlaggedAt,
                    // Si además acumuló 3 fallas desde la edición, se marca el motivo "falló 3 veces".
                    porFallas.ContainsKey(g.Key),
                    Origenes(true, g.Key));
            })
            .ToList();

        // Tarjetas que llegan SOLO por la marca "revisar" y/o por fallas (sin marca de problema abierta):
        // una fila por tarjeta, sin avisos ni observaciones.
        var yaListadas = reportadas.Select(r => r.CardId).ToHashSet();
        var otras = porRevisar.Keys.Concat(porFallas.Keys).Distinct()
            .Where(id => !yaListadas.Contains(id))
            .Select(id =>
            {
                var rv = porRevisar.GetValueOrDefault(id);
                var fl = porFallas.GetValueOrDefault(id);
                var fechas = new List<DateTime>();
                if (rv is not null) fechas.Add(rv.RequestedAt);
                if (fl is not null) fechas.Add(fl.LastFailAt);
                return new ReportedCardDto(
                    id,
                    rv?.Question ?? fl!.Question,
                    rv?.NoteId ?? fl!.NoteId,
                    rv?.TopicName ?? fl!.TopicName,
                    rv?.SubjectName ?? fl!.SubjectName,
                    rv?.SubjectId ?? fl!.SubjectId,
                    rv?.TopicId ?? fl!.TopicId,
                    false, false, new List<string>(), fechas.Max(),
                    FailedThreeTimes: fl is not null,
                    Origins: Origenes(false, id));
            });

        return reportadas
            .Concat(otras)
            .OrderByDescending(t => t.LastFlaggedAt)
            .ToList();
    }

    /// <summary>Card → DueCardDto con contexto y (si hay historial) la señal de ilusión.</summary>
    private static DueCardDto ToDueDto(Card c, Dictionary<Guid, List<string>>? recientes)
    {
        var ilusion = recientes is not null
            && recientes.TryGetValue(c.Id, out var lista)
            && IllusionDetector.IsIllusion(lista);

        return new DueCardDto(
            c.Id, c.Question, c.Answer,
            c.Note?.Title ?? "",
            c.Note?.Topic?.Name ?? "",
            c.Note?.Topic?.Subject?.Name ?? "",
            c.Note?.Topic?.Subject?.Color,
            ilusion,
            c.Metaphor);
    }
}
