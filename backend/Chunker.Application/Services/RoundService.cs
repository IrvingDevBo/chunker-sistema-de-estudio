using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Rounds;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// Rondas de práctica de entrevista (Fase 6). Orquesta: elegir/ordenar las
/// tarjetas del alcance, persistir la ronda y sus respuestas, cerrarla y
/// exportarla. La SELECCIÓN es la política de esta fase y vive aquí; el formato
/// del markdown vive en la función pura <see cref="RoundMarkdownExporter"/>.
///
/// Regla dura: las rondas NUNCA califican SM-2. Son simulacro, no retención; el
/// repaso espaciado sigue en /repaso. El Turbo, además, ignora la agenda SM-2
/// pero tampoco la modifica (no toca ReviewSchedule ni ReviewLog).
/// </summary>
public class RoundService : IRoundService
{
    private readonly IRoundRepository _rondas;
    private readonly IStudyRepository _study;
    private readonly IRepository<Topic> _topics;
    private readonly ICardRepository _cards;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateRoundDto> _crearValidator;
    private readonly IValidator<SaveAnswerDto> _guardarValidator;

    public RoundService(
        IRoundRepository rondas,
        IStudyRepository study,
        IRepository<Topic> topics,
        ICardRepository cards,
        IUnitOfWork unitOfWork,
        IValidator<CreateRoundDto> crearValidator,
        IValidator<SaveAnswerDto> guardarValidator)
    {
        _rondas = rondas;
        _study = study;
        _topics = topics;
        _cards = cards;
        _unitOfWork = unitOfWork;
        _crearValidator = crearValidator;
        _guardarValidator = guardarValidator;
    }

    public async Task<RoundDetailDto> CrearAsync(CreateRoundDto dto, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(dto, ct);

        // A1a/A2g: con CardIds es una ronda de SELECCIÓN (exactamente esas tarjetas, barajadas).
        if (dto.CardIds is { Count: > 0 })
            return await CrearSeleccionAsync(dto.CardIds, ct);

        // Las anclas deben existir (integridad en la capa de negocio → 404 claro).
        foreach (var temaId in dto.TopicIds.Distinct())
            if (!await _topics.ExistsAsync(temaId, ct))
                throw new NotFoundException("Tema", temaId);

        // El Modo lo DERIVA el servidor, no el cliente.
        var modo = dto.Turbo
            ? RoundMode.Turbo
            : (dto.TopicIds.Count >= 2 ? RoundMode.Interleaved : RoundMode.ByTopic);

        var cards = await _study.ListCardsByTopicsWithScheduleAsync(dto.TopicIds, ct);
        if (cards.Count == 0)
            throw new ConflictException("Esos temas no tienen tarjetas. Pega o crea tarjetas primero.");

        // "Otra ronda sin repetir": las tarjetas ya vistas en la cadena no entran. Se filtra ANTES de
        // Seleccionar para conservar el orden SM-2 y el intercalado del resto.
        if (dto.ExcludeCardIds is { Count: > 0 })
        {
            var excluidas = dto.ExcludeCardIds.ToHashSet();
            cards = cards.Where(c => !excluidas.Contains(c.Id)).ToList();
            if (cards.Count == 0)
                throw new ConflictException("Ya recorriste todas las tarjetas de estos temas.");
        }

        var ahora = DateTime.UtcNow;
        var seleccion = Seleccionar(cards, dto, modo, ahora);

        var ronda = new PracticeRound
        {
            Id = Guid.NewGuid(),
            Date = DateOnly.FromDateTime(DateTime.Now), // fecha local (como el planner)
            Mode = modo,
            CreatedAt = ahora
        };
        // Anclas de alcance.
        foreach (var temaId in dto.TopicIds.Distinct())
            ronda.Topics.Add(new RoundTopic { Id = Guid.NewGuid(), PracticeRoundId = ronda.Id, TopicId = temaId });

        // Las tarjetas elegidas se materializan como respuestas PENDIENTES
        // (MiRespuesta null): así la ronda recuerda su conjunto ordenado y se
        // puede retomar (D-32).
        var orden = 0;
        foreach (var card in seleccion)
            ronda.Answers.Add(new RoundAnswer
            {
                Id = Guid.NewGuid(),
                PracticeRoundId = ronda.Id,
                CardId = card.Id,
                Order = orden++,
                CreatedAt = ahora
            });

        await _rondas.AddAsync(ronda, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDetail((await _rondas.GetDetailAsync(ronda.Id, ct))!);
    }

    /// <summary>
    /// Ronda de SELECCIÓN (A1a/A2g): exactamente las tarjetas indicadas, barajadas. Los temas ancla se
    /// derivan de las tarjetas (RoundTopic). Como toda práctica, NO toca la agenda SM-2. Las tarjetas
    /// borradas (ids que ya no existen) simplemente se omiten.
    /// </summary>
    private async Task<RoundDetailDto> CrearSeleccionAsync(IReadOnlyList<Guid> cardIds, CancellationToken ct)
    {
        var cards = await _cards.ListByIdsWithNoteAsync(cardIds, ct);
        if (cards.Count == 0)
            throw new ConflictException("Ninguna de esas tarjetas existe ya.");

        var ahora = DateTime.UtcNow;
        var rng = new Random();
        var barajadas = cards.OrderBy(_ => rng.Next()).ToList();

        var ronda = new PracticeRound
        {
            Id = Guid.NewGuid(),
            Date = DateOnly.FromDateTime(DateTime.Now),
            Mode = RoundMode.Selection,
            CreatedAt = ahora
        };
        // Temas derivados de las tarjetas elegidas (una ancla por tema distinto).
        foreach (var temaId in barajadas.Select(c => c.Note!.TopicId).Distinct())
            ronda.Topics.Add(new RoundTopic { Id = Guid.NewGuid(), PracticeRoundId = ronda.Id, TopicId = temaId });

        var orden = 0;
        foreach (var card in barajadas)
            ronda.Answers.Add(new RoundAnswer
            {
                Id = Guid.NewGuid(),
                PracticeRoundId = ronda.Id,
                CardId = card.Id,
                Order = orden++,
                CreatedAt = ahora
            });

        await _rondas.AddAsync(ronda, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDetail((await _rondas.GetDetailAsync(ronda.Id, ct))!);
    }

    public async Task<RoundDetailDto> RepetirAsync(Guid id, CancellationToken ct = default)
    {
        // "Practicar de nuevo" (A2g): toma las tarjetas que SIGUEN vivas de esa ronda y arma una
        // ronda Selection barajada. Las borradas desde entonces se omiten (sus RoundAnswer tienen
        // CardId null por SetNull).
        var original = await _rondas.GetDetailAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);

        var cardIds = original.Answers
            .Where(a => a.CardId.HasValue)
            .OrderBy(a => a.Order)
            .Select(a => a.CardId!.Value)
            .ToList();
        if (cardIds.Count == 0)
            throw new ConflictException("Esta ronda ya no tiene tarjetas vivas para repetir.");

        return await CrearSeleccionAsync(cardIds, ct);
    }

    public async Task<List<RoundSummaryDto>> ListAsync(CancellationToken ct = default)
    {
        var rondas = await _rondas.ListSummaryAsync(ct);
        return rondas.Select(ToResumen).ToList();
    }

    public async Task<RoundDetailDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var ronda = await _rondas.GetDetailAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);
        return ToDetail(ronda);
    }

    public async Task<RoundDetailDto?> GetLatestOpenAsync(CancellationToken ct = default)
    {
        var ronda = await _rondas.GetLatestOpenAsync(ct);
        if (ronda is null) return null;
        // Releer con detalle completo (tarjetas + respuestas) para poder retomar.
        return ToDetail((await _rondas.GetDetailAsync(ronda.Id, ct))!);
    }

    public async Task SaveAnswerAsync(Guid id, SaveAnswerDto dto, CancellationToken ct = default)
    {
        await _guardarValidator.ValidateAndThrowAsync(dto, ct);

        // Rastreada: se va a mutar y persistir.
        var ronda = await _rondas.GetDetailAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);
        if (ronda.ClosedAt is not null)
            throw new ConflictException("La ronda ya está cerrada.");

        var fila = ronda.Answers.FirstOrDefault(r => r.CardId == dto.CardId)
            ?? throw new NotFoundException("Esa tarjeta no pertenece a la ronda.");

        fila.MyAnswer = dto.MyAnswer.Trim();
        fila.Result = dto.Result is null ? null : EnumPersistence.ParseRoundResult(dto.Result);

        // Fase 11.2: marcas de problema de la tarjeta (no de mi respuesta).
        // La observación se normaliza a null si viene vacía o solo espacios:
        // una cadena en blanco haría creer que hay algo escrito.
        fila.QuestionFlagged = dto.QuestionFlagged;
        fila.MetaphorFlagged = dto.MetaphorFlagged;
        fila.Remark = string.IsNullOrWhiteSpace(dto.Remark) ? null : dto.Remark.Trim();
        // Sella CUÁNDO se marcó (11.3 compara contra Card.UpdatedAt). Si se
        // desmarcan las dos casillas, vuelve a null: no queda una marca fantasma.
        fila.FlaggedAt = (fila.QuestionFlagged || fila.MetaphorFlagged)
            ? DateTime.UtcNow
            : null;

        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<RoundDetailDto> CerrarAsync(Guid id, CancellationToken ct = default)
    {
        var ronda = await _rondas.GetDetailAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);

        // Idempotente: cerrar una ronda ya cerrada no falla (solo fija la hora
        // la primera vez).
        ronda.ClosedAt ??= DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDetail(ronda);
    }

    public async Task<RoundMarkdownDto> GetMarkdownAsync(Guid id, bool conPrompt = false, CancellationToken ct = default)
    {
        var ronda = await _rondas.GetDetailAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);
        return RoundMarkdownExporter.Generate(ToDetail(ronda), conPrompt);
    }

    // ----------------------- Selección (política 6.2/6.5) -----------------------

    /// <summary>
    /// Elige y ORDENA las tarjetas de la ronda según el modo:
    /// - Turbo: TODAS (barajadas por tema, alternadas si son varios), sin tope.
    /// - PorTema: cola SM-2 del tema (vencidas primero), tope <c>Tamano</c>.
    /// - Intercalada: cola SM-2 de cada tema, ALTERNADAS (round-robin), tope <c>Tamano</c>.
    /// </summary>
    private static List<Card> Seleccionar(List<Card> cards, CreateRoundDto dto, RoundMode modo, DateTime ahora)
    {
        // Agrupar por tema RESPETANDO el orden en que el usuario pidió los temas.
        var porTema = dto.TopicIds.Distinct()
            .Select(temaId => cards.Where(c => c.Note!.TopicId == temaId).ToList())
            .Where(g => g.Count > 0)
            .ToList();

        if (modo == RoundMode.Turbo)
        {
            var rng = new Random();
            var barajadas = porTema.Select(g => g.OrderBy(_ => rng.Next()).ToList()).ToList();
            // Un solo tema: la lista barajada. Varios: round-robin (sin tope).
            return barajadas.Count == 1 ? barajadas[0] : RoundRobin(barajadas, int.MaxValue);
        }

        // No-Turbo: ordenar cada tema por prioridad SM-2 (vencidas primero, luego
        // por próximo repaso más cercano). Las sin agenda van al final.
        var ordenadas = porTema
            .Select(g => g
                .OrderByDescending(c => c.Schedule != null && c.Schedule.NextReview <= ahora)
                .ThenBy(c => c.Schedule?.NextReview ?? DateTime.MaxValue)
                .ToList())
            .ToList();

        return modo == RoundMode.Interleaved
            ? RoundRobin(ordenadas, dto.Size)
            : ordenadas[0].Take(dto.Size).ToList();
    }

    /// <summary>
    /// Alterna listas por posición (t1[0], t2[0], t1[1], t2[1]…) hasta <paramref name="tope"/>.
    /// Es el interleaving real (ficha 7); reutiliza la misma idea que StudyService.
    /// </summary>
    private static List<Card> RoundRobin(List<List<Card>> grupos, int tope)
    {
        var resultado = new List<Card>();
        var maxLen = grupos.Count == 0 ? 0 : grupos.Max(g => g.Count);
        for (int i = 0; i < maxLen && resultado.Count < tope; i++)
            foreach (var grupo in grupos)
            {
                if (resultado.Count >= tope) break;
                if (i < grupo.Count) resultado.Add(grupo[i]);
            }
        return resultado;
    }

    // ------------------------------- Mapeo -------------------------------

    private static RoundDetailDto ToDetail(PracticeRound r) => new(
        r.Id,
        r.Date,
        r.Mode.ToDb(),
        r.CreatedAt,
        r.ClosedAt,
        r.Topics.Select(t => t.Topic?.Name ?? "(tema borrado)").ToList(),
        r.Answers
            .OrderBy(x => x.Order)
            .Select(x => new RoundItemDto(
                x.Id,
                x.Order,
                x.CardId,
                x.Card?.Question ?? "(tarjeta eliminada)",
                x.Card?.Answer ?? "",
                x.Card?.Note?.Topic?.Name ?? "",
                x.Card?.Note?.Topic?.Subject?.Name ?? "",
                x.Card?.Note?.Topic?.Subject?.Color,
                x.MyAnswer,
                x.Result?.ToDb(),
                x.Card?.Metaphor,
                x.QuestionFlagged,
                x.MetaphorFlagged,
                x.Remark,
                x.Card?.Marker))
            .ToList(),
        r.Topics.Where(t => t.TopicId.HasValue).Select(t => t.TopicId!.Value).ToList());

    private static RoundSummaryDto ToResumen(PracticeRound r) => new(
        r.Id,
        r.Date,
        r.Mode.ToDb(),
        r.ClosedAt,
        r.Topics.Select(t => t.Topic?.Name ?? "(tema borrado)").ToList(),
        r.Answers.Count,
        r.Answers.Count(x => !string.IsNullOrWhiteSpace(x.MyAnswer)));
}
