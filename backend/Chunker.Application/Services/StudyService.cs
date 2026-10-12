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
        var due = await _cards.ListDueAsync(DateTime.UtcNow, ct);
        if (due.Count == 0) return new();

        var stats = await _study.GetFailureStatsAsync(ct);
        var recientes = await _study.GetRecentCalificacionesAsync(due.Select(c => c.Id).ToList(), ct);

        double Tasa(Card c) =>
            stats.TryGetValue(c.Id, out var s) && s.Total > 0 ? (double)s.Fallos / s.Total : 0;

        // Más fallado primero (práctica deliberada); a igualdad, lo que venció antes.
        return due
            .OrderByDescending(Tasa)
            .ThenBy(c => c.Schedule?.ProximoRepaso)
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
                .Where(t => t.Notas > 0)
                .OrderByDescending(t => t.Notas)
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
            .Select(g => g[0].Note!.Topic!.Nombre)
            .ToList();

        return new InterleavedSessionDto(
            nombres,
            alternadas.Select(c => ToDueDto(c, null)).ToList());
    }

    public async Task<SenalesDominioDto> GetDominioAsync(CancellationToken ct = default)
    {
        var contextos = await _study.GetCardContextsAsync(ct);
        if (contextos.Count == 0)
            return new SenalesDominioDto(new(), new());

        // Reutiliza los mismos insumos que la práctica deliberada / anti-ilusión:
        // (fallos, total) por tarjeta y las calificaciones recientes.
        var stats = await _study.GetFailureStatsAsync(ct);
        var recientes = await _study.GetRecentCalificacionesAsync(contextos.Select(c => c.CardId).ToList(), ct);

        // --- Temas DOMINADOS: agrupamos las tarjetas por tema y aplicamos la
        // función pura. Aciertos = Total - Fallos (fallo = otraVez|dificil).
        var dominados = new List<TemaDominadoDto>();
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

            if (DominioDetector.EsTemaDominado(totales, aciertos, out var tasa))
            {
                var primero = grupo.First();
                dominados.Add(new TemaDominadoDto(
                    primero.TopicId, primero.TopicNombre, primero.SubjectNombre,
                    grupo.Count(), Math.Round(tasa, 2)));
            }
        }

        // --- Tarjetas ATASCADAS: últimos 3 repasos todos fallo.
        var atascadas = contextos
            .Where(c => recientes.TryGetValue(c.CardId, out var lista) && DominioDetector.EstaAtascada(lista))
            .Select(c => new TarjetaAtascadaDto(c.CardId, c.Pregunta, c.TopicNombre, c.SubjectNombre))
            .ToList();

        return new SenalesDominioDto(
            dominados.OrderByDescending(d => d.TasaAciertos).ToList(),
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

    public async Task<NotasSinTarjetasDto> GetNotasSinTarjetasAsync(CancellationToken ct = default)
    {
        // La ventana se razona en días LOCALES y se traduce a UTC antes de
        // consultar (mismo criterio que el puente de la Fase 10: la BD guarda
        // UTC y el día del usuario es local).
        var hoyLocal = DateOnly.FromDateTime(DateTime.Now);
        var (desdeUtc, _) = RangoUtcDelDiaLocal(hoyLocal.AddDays(-DiasMaximos));
        var (_, hastaUtc) = RangoUtcDelDiaLocal(hoyLocal.AddDays(-DiasMinimos));

        var notas = await _study.GetNotasSinTarjetasAsync(desdeUtc, hastaUtc, ct);

        return new NotasSinTarjetasDto(
            notas.Count,
            notas
                .Select(n => new NotaSinTarjetasDto(
                    n.Id, n.Titulo, n.SubjectNombre, n.TopicNombre, n.TopicId, n.SubjectId,
                    Math.Max(0, (hoyLocal.DayNumber - DateOnly.FromDateTime(n.CreatedAt.ToLocalTime()).DayNumber))))
                .ToList());
    }

    /// <summary>
    /// Bordes de un día LOCAL expresados en UTC. Gemela de la de EvidenciaService:
    /// se repite aquí en lugar de acoplar dos casos de uso sin relación.
    /// </summary>
    private static (DateTime DesdeUtc, DateTime HastaUtc) RangoUtcDelDiaLocal(DateOnly fechaLocal)
    {
        var inicioLocal = DateTime.SpecifyKind(fechaLocal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local);
        var finLocal = DateTime.SpecifyKind(fechaLocal.ToDateTime(new TimeOnly(23, 59, 59, 999)), DateTimeKind.Local);
        return (inicioLocal.ToUniversalTime(), finLocal.ToUniversalTime());
    }

    // ---------------------------- Fase 11.3 ----------------------------

    public async Task<List<TarjetaReportadaDto>> GetTarjetasReportadasAsync(CancellationToken ct = default)
    {
        var marcas = await _study.GetMarcasDeProblemaAsync(ct);

        return marcas
            // AQUÍ está la política: una marca sigue ABIERTA mientras la tarjeta
            // no se haya editado DESPUÉS de marcarla. No hay botón de "resolver"
            // ni columna de estado — arreglar la tarjeta ES resolver el reporte,
            // y lo que se puede derivar no se almacena (como Card.Marker).
            .Where(m => m.CardUpdatedAt is null || m.CardUpdatedAt <= m.MarcadaEn)
            // Una tarjeta marcada en varias rondas aparece UNA vez: los avisos se
            // combinan con OR y las observaciones se apilan.
            .GroupBy(m => m.CardId)
            .Select(g =>
            {
                var ultima = g.OrderByDescending(m => m.MarcadaEn).First();
                return new TarjetaReportadaDto(
                    g.Key,
                    ultima.Pregunta,
                    ultima.NoteId,
                    ultima.TopicNombre,
                    ultima.SubjectNombre,
                    ultima.SubjectId,
                    ultima.TopicId,
                    g.Any(m => m.PreguntaConProblema),
                    g.Any(m => m.MetaforaConProblema),
                    g.Where(m => !string.IsNullOrWhiteSpace(m.Observacion))
                        .OrderByDescending(m => m.MarcadaEn)
                        .Select(m => m.Observacion!)
                        .ToList(),
                    ultima.MarcadaEn);
            })
            .OrderByDescending(t => t.UltimaMarcaEn)
            .ToList();
    }

    /// <summary>Card → DueCardDto con contexto y (si hay historial) la señal de ilusión.</summary>
    private static DueCardDto ToDueDto(Card c, Dictionary<Guid, List<string>>? recientes)
    {
        var ilusion = recientes is not null
            && recientes.TryGetValue(c.Id, out var lista)
            && IlusionDetector.EsIlusion(lista);

        return new DueCardDto(
            c.Id, c.Pregunta, c.Respuesta,
            c.Note?.Titulo ?? "",
            c.Note?.Topic?.Nombre ?? "",
            c.Note?.Topic?.Subject?.Nombre ?? "",
            c.Note?.Topic?.Subject?.Color,
            ilusion,
            c.Metafora);
    }
}
