namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// DTO de salida de una nota/chunk. Desde la Fase 2 incluye sus tags y
/// enlaces salientes (el chunking completo: la pieza + cómo encaja).
/// </summary>
public record NoteDto(
    Guid Id,
    Guid TopicId,
    string Title,
    string Body,
    string? Metaphor,
    int? Difficulty,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<string> Tags,
    List<NoteLinkDto> Links,
    int Cards,
    List<Videos.VideoRefDto> Videos,
    // Puente al vault (Fase 1): estado de exportación de la nota. Son opcionales a propósito: solo la
    // LISTA por tema los calcula (con una consulta en lote); en las demás respuestas van en null, que
    // significa "no calculado aquí", no "nunca exportada".
    string? VaultStatus = null,
    DateTime? VaultExportedAt = null,
    // Puente al vault (change add-vault-export): marca de material de referencia (source_kind reference).
    bool IsReference = false,
    // change polish-ui-and-ux (D6): nombre del tema de la nota. Solo lo rellena GET subjects/{id}/notes, donde la
    // lista mezcla temas y el usuario necesita saber de cuál es cada nota; en el resto va null ("no calculado aquí").
    string? TopicName = null,
    // Recurso (A2a, spec note-resource): la fuente de esta nota, tal cual se pegó. null = sin Recurso.
    string? Resource = null,
    // Origen (change note-pomodoro-origin): el pomodoro en que nació esta nota, si nació en uno.
    // QUÉ: SOLO fecha de inicio + nombre del tema de LA SESIÓN (no confundir con TopicName, que es
    // el tema de la nota misma). POR QUÉ ningún minuto/duración: LHTL ficha 14 (ilusión de
    // productividad) — mostrar "estudiaste 25 min" no mide aprendizaje, así que ni se expone.
    // Ambos quedan null si la nota no nació en un pomodoro, o si la sesión referenciada ya no
    // tiene su tema (estado defensivo: cae a solo la fecha).
    DateTime? PomodoroStartedAt = null,
    string? PomodoroTopicName = null);
