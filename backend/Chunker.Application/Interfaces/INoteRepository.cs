using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de notas (mismo patrón que IUserRepository).
/// ¿Por qué existe? El repositorio genérico no carga RELACIONES (tags,
/// enlaces): eso es un detalle de EF Core (Include/ThenInclude) que no debe
/// filtrarse a la interfaz genérica. Aquí se declaran las consultas "ricas"
/// que la Fase 2 necesita; Infrastructure decide cómo materializarlas.
/// </summary>
public interface INoteRepository : IRepository<Note>
{
    /// <summary>Nota con tags, enlaces (y títulos de las notas destino), tema y materia.</summary>
    Task<Note?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);

    /// <summary>Todas las notas de un tema con sus detalles (para la Biblioteca y la exportación).</summary>
    Task<List<Note>> ListByTopicWithDetailsAsync(Guid topicId, CancellationToken ct = default);

    /// <summary>
    /// Fase 12.2: todas las notas de TODOS los temas de una materia, con detalles.
    /// Mismo formato de salida que la exportación por tema — lo único que cambia
    /// es el alcance de la consulta.
    /// </summary>
    Task<List<Note>> ListBySubjectWithDetailsAsync(Guid subjectId, CancellationToken ct = default);
}
