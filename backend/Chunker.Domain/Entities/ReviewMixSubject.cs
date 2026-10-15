namespace Chunker.Domain.Entities;

/// <summary>
/// Puente N:N entre una mezcla y sus materias (tarea 4.1).
///
/// CONCEPTO: tabla de unión con CLAVE COMPUESTA (ReviewMixId, SubjectId) en vez de un Id propio.
/// POR QUÉ: la pareja (mezcla, materia) es la identidad natural; un Guid extra no aporta nada y
/// la clave compuesta impide que la misma materia entre dos veces en una mezcla.
///
/// No hereda de <c>Entity</c> a propósito: no tiene Id propio, su identidad es la pareja de FKs.
/// </summary>
public class ReviewMixSubject
{
    public Guid ReviewMixId { get; set; }
    public ReviewMix? ReviewMix { get; set; }

    public Guid SubjectId { get; set; }
    public Subject? Subject { get; set; }
}
