namespace Chunker.Application.DTOs.Topics;

/// <summary>
/// Entrada para crear un tema. El SubjectId NO viene en el body: viaja en la
/// RUTA (POST api/subjects/{subjectId}/topics) porque el tema "pertenece" a
/// la materia — la URL expresa la jerarquía del chunking.
///
/// Fase 8.4: <paramref name="TiempoEstimadoMin"/> es opcional (cuánto crees
/// que tomará dominar el tema / terminar la tarea).
/// </summary>
public record CreateTopicDto(string Nombre, int? Dificultad, int? TiempoEstimadoMin = null);
