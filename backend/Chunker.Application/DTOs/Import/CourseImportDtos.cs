namespace Chunker.Application.DTOs.Import;

/// <summary>
/// CONCEPTO: cuerpo de la petición de CARGA EN BLOQUE de un curso. El cliente manda el
/// CONTENIDO del .md (mismo patrón copiar/pegar que <c>/import/markdown</c>: no hay
/// acceso al vault de Obsidian desde el servidor, design D4).
///
/// POR QUÉ solo <c>Content</c>: la jerarquía (materia/tipo/fecha) vive DENTRO del
/// frontmatter del propio .md, que el servicio parsea; el servidor no necesita más datos.
/// </summary>
public record CourseImportRequestDto(string Content, Guid? SubjectId = null);

/// <summary>
/// CONCEPTO: resumen del resultado de la CARGA EN BLOQUE de un curso (spec
/// course-bulk-import, requisito "Resumen del resultado"). Es el contrato que la
/// vía de carga devuelve a la UI para que muestre QUÉ entró o POR QUÉ no entró nada.
///
/// POR QUÉ un DTO propio y no el <c>ImportSummaryDto</c> del round-trip: aquella vía
/// RECONCILIA notas por GUID (cuenta "actualizadas"); ésta CREA jerarquía nueva
/// (cuenta "creados" y distingue materia nueva de reutilizada). Mezclar las dos
/// semánticas en un mismo resumen confundiría a la UI (design D4).
///
/// Los conteos son de elementos CREADOS, no reutilizados: si la materia ya existía
/// (<see cref="SubjectReused"/> = true) o un tema se reutilizó, no suman. Así el
/// usuario ve exactamente lo que esta carga agregó.
/// </summary>
public record CourseImportSummaryDto(
    string SubjectName,
    bool SubjectReused,
    int TopicsCreated,
    int NotesCreated,
    int CardsCreated,
    string? RejectionReason)
{
    /// <summary>true si el archivo se aceptó (no hay motivo de rechazo).</summary>
    public bool Accepted => RejectionReason is null;
}
