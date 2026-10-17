using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de tarjetas: consultas con relaciones (agenda,
/// nota→tema→materia) que el repositorio genérico no puede expresar.
/// </summary>
public interface ICardRepository : IRepository<Card>
{
    /// <summary>Tarjeta con su agenda de repaso (rastreada, para aplicar SM-2).</summary>
    Task<Card?> GetWithScheduleAsync(Guid id, CancellationToken ct = default);

    /// <summary>Tarjetas de una nota con su agenda.</summary>
    Task<List<Card>> ListByNoteAsync(Guid noteId, CancellationToken ct = default);

    /// <summary>
    /// Cuántas tarjetas EN PRÁCTICA (ApprovedAt nulo) tiene cada tema de la lista.
    /// GROUP BY en SQL; un tema sin ninguna tarjeta en práctica NO aparece en el
    /// diccionario (el llamador asume 0). Alimenta el "N tarjetas sin aprobar" del tema.
    /// </summary>
    Task<Dictionary<Guid, int>> CountInPracticeByTopicAsync(
        IReadOnlyCollection<Guid> topicIds, CancellationToken ct = default);

    /// <summary>
    /// Tarjetas de un tema (vía nota) con su agenda, RASTREADAS para mutarlas:
    /// aprobar un tema y devolverlo a la práctica cambian <c>Card.ApprovedAt</c> y
    /// (al aprobar) la fecha del próximo repaso. Sin AsNoTracking a propósito.
    /// </summary>
    Task<List<Card>> ListByTopicWithScheduleTrackedAsync(Guid topicId, CancellationToken ct = default);

    /// <summary>
    /// Cola del día: tarjetas cuyo ProximoRepaso ya venció, con todo el
    /// contexto (nota→tema→materia) para mostrarlo al repasar.
    /// <paramref name="subjectIds"/> opcional: null o vacío = todas las materias;
    /// con ids, solo las vencidas de esas materias (el orden lo decide el servicio).
    /// <paramref name="topicIds"/> opcional (cierre guiado de ronda): acota además a esos temas;
    /// combinado con <paramref name="subjectIds"/> es la INTERSECCIÓN (AND). Null o vacío = sin filtro.
    /// </summary>
    Task<List<Card>> ListDueAsync(
        DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null,
        IReadOnlyCollection<Guid>? topicIds = null, CancellationToken ct = default);

    /// <summary>
    /// Cuántas tocan hoy (para el badge del tablero, sin traer datos).
    /// <paramref name="subjectIds"/> opcional con el mismo criterio que <see cref="ListDueAsync"/>.
    /// </summary>
    Task<int> CountDueAsync(
        DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null, CancellationToken ct = default);

    /// <summary>
    /// Fase 9: tarjetas cuyo próximo repaso cae dentro de la ventana
    /// [<paramref name="desde"/>, <paramref name="hasta"/>], con su agenda y su
    /// contexto (tema y materia) para poder titular el evento del calendario.
    /// </summary>
    Task<List<Card>> ListForCalendarAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default);
}
