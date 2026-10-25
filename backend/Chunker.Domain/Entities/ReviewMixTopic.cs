namespace Chunker.Domain.Entities;

/// <summary>
/// Puente N:N entre una mezcla y sus TEMAS (A1b, spec scoped-review). Los temas pueden venir de materias
/// distintas: una mezcla de temas acota la cola de repaso a esos temas (no a materias enteras).
///
/// Como <see cref="ReviewMixSubject"/>, usa CLAVE COMPUESTA (ReviewMixId, TopicId) y no hereda de
/// <c>Entity</c>: su identidad es la pareja de FKs, y así el mismo tema no entra dos veces en una mezcla.
/// </summary>
public class ReviewMixTopic
{
    public Guid ReviewMixId { get; set; }
    public ReviewMix? ReviewMix { get; set; }

    public Guid TopicId { get; set; }
    public Topic? Topic { get; set; }
}
