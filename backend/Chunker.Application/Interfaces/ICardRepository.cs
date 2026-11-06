using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Proyección LIVIANA de una tarjeta para el cálculo de urgencia (B5, design D9): solo lo que la
/// urgencia por tarjeta necesita, sin cargar pregunta/respuesta ni navegaciones completas.
/// </summary>
public record CardUrgencyInput(Guid CardId, Guid TopicId, Guid SubjectId, DateTime NextReview, int Interval);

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
    /// D7: fechas de próximo repaso (UTC) de las tarjetas APROBADAS cuyo repaso es posterior a <paramref name="ahora"/>,
    /// ordenadas de la más próxima a la más lejana. Mismo filtro de aprobación que la cola de repaso.
    /// </summary>
    Task<List<DateTime>> ListFutureReviewDatesAsync(DateTime ahora, CancellationToken ct = default);

    /// <summary>
    /// Importador "Actualizar preguntas" (spec card-update-import, design D4): TODAS las tarjetas
    /// con su nota y su agenda, RASTREADAS para poder mutarlas al aplicar. La búsqueda por marcador
    /// (los 8 hex del Id) es GLOBAL y se resuelve en memoria, porque la base es chica y el marcador
    /// no es una columna. Sin AsNoTracking a propósito.
    /// </summary>
    Task<List<Card>> ListAllWithNoteAndScheduleTrackedAsync(CancellationToken ct = default);

    /// <summary>
    /// Tarjetas con ids concretos, cada una con su nota (para armar el prompt de selección y el estado
    /// por tarjeta). Solo lectura.
    /// </summary>
    Task<List<Card>> ListByIdsWithNoteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>
    /// Proyección liviana de TODAS las tarjetas APROBADAS para el cálculo de urgencia del tablero
    /// (B5, design D9): CardId, TopicId, SubjectId, NextReview e Interval. Reemplaza el par
    /// GetCardContextsAsync + ListCardsByTopicsWithScheduleAsync, trayendo solo esas columnas.
    /// </summary>
    Task<List<CardUrgencyInput>> ListUrgencyInputsAsync(CancellationToken ct = default);

    /// <summary>
    /// Cuántas tarjetas de una materia se repasaron en la ventana [desde, hasta) (B1, regreso escalonado):
    /// cuenta los <c>ReviewLog</c> de ese rango cuyas tarjetas pertenecen a la materia. Alimenta la cuota
    /// del día (<c>20 − repasadas hoy</c>).
    /// </summary>
    Task<int> CountReviewedBySubjectAsync(Guid subjectId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>
    /// Fase 9: tarjetas cuyo próximo repaso cae dentro de la ventana
    /// [<paramref name="desde"/>, <paramref name="hasta"/>], con su agenda y su
    /// contexto (tema y materia) para poder titular el evento del calendario.
    /// </summary>
    Task<List<Card>> ListForCalendarAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default);
}
