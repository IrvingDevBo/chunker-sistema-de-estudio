using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Rondas;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// Rondas de práctica de entrevista (Fase 6). Orquesta: elegir/ordenar las
/// tarjetas del alcance, persistir la ronda y sus respuestas, cerrarla y
/// exportarla. La SELECCIÓN es la política de esta fase y vive aquí; el formato
/// del markdown vive en la función pura <see cref="RondaMarkdownExporter"/>.
///
/// Regla dura: las rondas NUNCA califican SM-2. Son simulacro, no retención; el
/// repaso espaciado sigue en /repaso. El Turbo, además, ignora la agenda SM-2
/// pero tampoco la modifica (no toca ReviewSchedule ni ReviewLog).
/// </summary>
public class RondaService : IRondaService
{
    private readonly IRondaRepository _rondas;
    private readonly IStudyRepository _study;
    private readonly IRepository<Topic> _topics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearRondaDto> _crearValidator;
    private readonly IValidator<GuardarRespuestaDto> _guardarValidator;

    public RondaService(
        IRondaRepository rondas,
        IStudyRepository study,
        IRepository<Topic> topics,
        IUnitOfWork unitOfWork,
        IValidator<CrearRondaDto> crearValidator,
        IValidator<GuardarRespuestaDto> guardarValidator)
    {
        _rondas = rondas;
        _study = study;
        _topics = topics;
        _unitOfWork = unitOfWork;
        _crearValidator = crearValidator;
        _guardarValidator = guardarValidator;
    }

    public async Task<RondaDetalleDto> CrearAsync(CrearRondaDto dto, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(dto, ct);

        // Las anclas deben existir (integridad en la capa de negocio → 404 claro).
        foreach (var temaId in dto.TemaIds.Distinct())
            if (!await _topics.ExistsAsync(temaId, ct))
                throw new NotFoundException("Tema", temaId);

        // El Modo lo DERIVA el servidor, no el cliente.
        var modo = dto.Turbo
            ? ModoRonda.Turbo
            : (dto.TemaIds.Count >= 2 ? ModoRonda.Intercalada : ModoRonda.PorTema);

        var cards = await _study.ListCardsByTopicsWithScheduleAsync(dto.TemaIds, ct);
        if (cards.Count == 0)
            throw new ConflictException("Esos temas no tienen tarjetas. Pega o crea tarjetas primero.");

        var ahora = DateTime.UtcNow;
        var seleccion = Seleccionar(cards, dto, modo, ahora);

        var ronda = new RondaPractica
        {
            Id = Guid.NewGuid(),
            Fecha = DateOnly.FromDateTime(DateTime.Now), // fecha local (como el planner)
            Modo = modo,
            CreatedAt = ahora
        };
        // Anclas de alcance.
        foreach (var temaId in dto.TemaIds.Distinct())
            ronda.Temas.Add(new RondaTema { Id = Guid.NewGuid(), RondaPracticaId = ronda.Id, TopicId = temaId });

        // Las tarjetas elegidas se materializan como respuestas PENDIENTES
        // (MiRespuesta null): así la ronda recuerda su conjunto ordenado y se
        // puede retomar (D-32).
        var orden = 0;
        foreach (var card in seleccion)
            ronda.Respuestas.Add(new RespuestaRonda
            {
                Id = Guid.NewGuid(),
                RondaPracticaId = ronda.Id,
                CardId = card.Id,
                Orden = orden++,
                CreatedAt = ahora
            });

        await _rondas.AddAsync(ronda, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDetalle((await _rondas.GetDetalleAsync(ronda.Id, ct))!);
    }

    public async Task<List<RondaResumenDto>> ListAsync(CancellationToken ct = default)
    {
        var rondas = await _rondas.ListResumenAsync(ct);
        return rondas.Select(ToResumen).ToList();
    }

    public async Task<RondaDetalleDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var ronda = await _rondas.GetDetalleAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);
        return ToDetalle(ronda);
    }

    public async Task<RondaDetalleDto?> GetUltimaAbiertaAsync(CancellationToken ct = default)
    {
        var ronda = await _rondas.GetUltimaAbiertaAsync(ct);
        if (ronda is null) return null;
        // Releer con detalle completo (tarjetas + respuestas) para poder retomar.
        return ToDetalle((await _rondas.GetDetalleAsync(ronda.Id, ct))!);
    }

    public async Task GuardarRespuestaAsync(Guid id, GuardarRespuestaDto dto, CancellationToken ct = default)
    {
        await _guardarValidator.ValidateAndThrowAsync(dto, ct);

        // Rastreada: se va a mutar y persistir.
        var ronda = await _rondas.GetDetalleAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);
        if (ronda.CerradaAt is not null)
            throw new ConflictException("La ronda ya está cerrada.");

        var fila = ronda.Respuestas.FirstOrDefault(r => r.CardId == dto.CardId)
            ?? throw new NotFoundException("Esa tarjeta no pertenece a la ronda.");

        fila.MiRespuesta = dto.MiRespuesta.Trim();
        fila.Resultado = dto.Resultado is null ? null : Enum.Parse<ResultadoRonda>(dto.Resultado);

        // Fase 11.2: marcas de problema de la tarjeta (no de mi respuesta).
        // La observación se normaliza a null si viene vacía o solo espacios:
        // una cadena en blanco haría creer que hay algo escrito.
        fila.PreguntaConProblema = dto.PreguntaConProblema;
        fila.MetaforaConProblema = dto.MetaforaConProblema;
        fila.Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();
        // Sella CUÁNDO se marcó (11.3 compara contra Card.UpdatedAt). Si se
        // desmarcan las dos casillas, vuelve a null: no queda una marca fantasma.
        fila.MarcadaEn = (fila.PreguntaConProblema || fila.MetaforaConProblema)
            ? DateTime.UtcNow
            : null;

        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<RondaDetalleDto> CerrarAsync(Guid id, CancellationToken ct = default)
    {
        var ronda = await _rondas.GetDetalleAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);

        // Idempotente: cerrar una ronda ya cerrada no falla (solo fija la hora
        // la primera vez).
        ronda.CerradaAt ??= DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDetalle(ronda);
    }

    public async Task<RondaMarkdownDto> GetMarkdownAsync(Guid id, bool conPrompt = false, CancellationToken ct = default)
    {
        var ronda = await _rondas.GetDetalleAsync(id, ct)
            ?? throw new NotFoundException("Ronda", id);
        return RondaMarkdownExporter.Generar(ToDetalle(ronda), conPrompt);
    }

    // ----------------------- Selección (política 6.2/6.5) -----------------------

    /// <summary>
    /// Elige y ORDENA las tarjetas de la ronda según el modo:
    /// - Turbo: TODAS (barajadas por tema, alternadas si son varios), sin tope.
    /// - PorTema: cola SM-2 del tema (vencidas primero), tope <c>Tamano</c>.
    /// - Intercalada: cola SM-2 de cada tema, ALTERNADAS (round-robin), tope <c>Tamano</c>.
    /// </summary>
    private static List<Card> Seleccionar(List<Card> cards, CrearRondaDto dto, ModoRonda modo, DateTime ahora)
    {
        // Agrupar por tema RESPETANDO el orden en que el usuario pidió los temas.
        var porTema = dto.TemaIds.Distinct()
            .Select(temaId => cards.Where(c => c.Note!.TopicId == temaId).ToList())
            .Where(g => g.Count > 0)
            .ToList();

        if (modo == ModoRonda.Turbo)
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
                .OrderByDescending(c => c.Schedule != null && c.Schedule.ProximoRepaso <= ahora)
                .ThenBy(c => c.Schedule?.ProximoRepaso ?? DateTime.MaxValue)
                .ToList())
            .ToList();

        return modo == ModoRonda.Intercalada
            ? RoundRobin(ordenadas, dto.Tamano)
            : ordenadas[0].Take(dto.Tamano).ToList();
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

    private static RondaDetalleDto ToDetalle(RondaPractica r) => new(
        r.Id,
        r.Fecha,
        r.Modo.ToString(),
        r.CreatedAt,
        r.CerradaAt,
        r.Temas.Select(t => t.Topic?.Nombre ?? "(tema borrado)").ToList(),
        r.Respuestas
            .OrderBy(x => x.Orden)
            .Select(x => new RondaItemDto(
                x.Id,
                x.Orden,
                x.CardId,
                x.Card?.Pregunta ?? "(tarjeta eliminada)",
                x.Card?.Respuesta ?? "",
                x.Card?.Note?.Topic?.Nombre ?? "",
                x.Card?.Note?.Topic?.Subject?.Nombre ?? "",
                x.Card?.Note?.Topic?.Subject?.Color,
                x.MiRespuesta,
                x.Resultado?.ToString(),
                x.Card?.Metafora,
                x.PreguntaConProblema,
                x.MetaforaConProblema,
                x.Observacion,
                x.Card?.Marker))
            .ToList());

    private static RondaResumenDto ToResumen(RondaPractica r) => new(
        r.Id,
        r.Fecha,
        r.Modo.ToString(),
        r.CerradaAt,
        r.Temas.Select(t => t.Topic?.Nombre ?? "(tema borrado)").ToList(),
        r.Respuestas.Count,
        r.Respuestas.Count(x => !string.IsNullOrWhiteSpace(x.MiRespuesta)));
}
