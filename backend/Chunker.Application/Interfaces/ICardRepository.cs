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
    /// Cola del día: tarjetas cuyo ProximoRepaso ya venció, con todo el
    /// contexto (nota→tema→materia) para mostrarlo al repasar.
    /// </summary>
    Task<List<Card>> ListDueAsync(DateTime ahora, CancellationToken ct = default);

    /// <summary>Cuántas tocan hoy (para el badge del tablero, sin traer datos).</summary>
    Task<int> CountDueAsync(DateTime ahora, CancellationToken ct = default);

    /// <summary>
    /// Fase 9: tarjetas cuyo próximo repaso cae dentro de la ventana
    /// [<paramref name="desde"/>, <paramref name="hasta"/>], con su agenda y su
    /// contexto (tema y materia) para poder titular el evento del calendario.
    /// </summary>
    Task<List<Card>> ListParaCalendarioAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default);
}
