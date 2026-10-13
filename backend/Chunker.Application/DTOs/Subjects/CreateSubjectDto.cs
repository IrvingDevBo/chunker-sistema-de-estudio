namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// DTO de entrada para crear una materia. Es distinto del DTO de salida:
/// el cliente NO manda Id ni CreatedAt (los genera el servidor). Tener DTOs
/// separados por operación evita "mass assignment" (que un cliente malicioso
/// setee campos que no le corresponden).
///
/// Fase 8.1: <paramref name="Type"/> es opcional; si no viene, es "Estudio"
/// (así las llamadas anteriores a esta fase siguen funcionando igual).
/// </summary>
public record CreateSubjectDto(string Name, string? Description, string? Color, string? Type = null);
