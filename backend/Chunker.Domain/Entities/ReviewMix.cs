using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Mezcla de materias guardada (tarea 4.1): un PRESET con nombre que recuerda QUÉ materias
/// elegiste para repasar, para rearmar esa selección sin volver a elegir materia por materia.
///
/// Guarda la ELECCIÓN de materias, NO el progreso del repaso: el repaso espaciado (SM-2) ya
/// cubre "continuar", así que aquí no hay estado de sesión.
///
/// Las materias se modelan en la tabla puente <see cref="ReviewMixSubject"/> (FK a Subject), no
/// como una columna con ids separados por coma: así la BD impide ids colgados y la lista es
/// consultable.
/// </summary>
public class ReviewMix : Entity
{
    public string Name { get; set; } = string.Empty;

    // CONCEPTO: relación 1:N hacia la tabla puente. "ICollection" y no "List" para no atar el
    // dominio a una implementación concreta (mismo criterio que Subject.Topics).
    public ICollection<ReviewMixSubject> Subjects { get; set; } = new List<ReviewMixSubject>();

    /// <summary>
    /// A1b (spec scoped-review): los TEMAS de la mezcla, cuando es una mezcla de temas. Una mezcla es de
    /// materias XOR de temas, nunca de ambos (lo garantiza el validador).
    /// </summary>
    public ICollection<ReviewMixTopic> Topics { get; set; } = new List<ReviewMixTopic>();
}
