using Chunker.Application.DTOs.Notes;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de notas/chunks (la unidad atómica de conocimiento).</summary>
public interface INoteService
{
    Task<List<NoteDto>> GetByTopicAsync(Guid topicId, CancellationToken ct = default);
    /// <summary>change polish-ui-and-ux (D6): notas de TODOS los temas de la materia, cada una con su tema.</summary>
    Task<List<NoteDto>> GetBySubjectAsync(Guid subjectId, CancellationToken ct = default);
    /// <summary>A2b: los Recursos de las notas del tema, en el orden de la lista, como Markdown para copiar.</summary>
    Task<ResourcesMarkdownDto> GetResourcesByTopicAsync(Guid topicId, CancellationToken ct = default);
    /// <summary>A2b: los Recursos de las notas de TODOS los temas de la materia, como Markdown para copiar.</summary>
    Task<ResourcesMarkdownDto> GetResourcesBySubjectAsync(Guid subjectId, CancellationToken ct = default);
    Task<NoteDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<NoteDto> CreateAsync(CreateNoteDto dto, CancellationToken ct = default);
    Task<NoteDto> UpdateAsync(Guid id, UpdateNoteDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    // --- Fase 2: chunking completo + exportación Obsidian ---
    Task<NoteDto> SetTagsAsync(Guid id, SetTagsDto dto, CancellationToken ct = default);
    Task<NoteDto> AddLinkAsync(Guid id, CreateLinkDto dto, CancellationToken ct = default);
    Task<NoteDto> RemoveLinkAsync(Guid id, Guid toNoteId, CancellationToken ct = default);
    Task<MarkdownExportDto> GetMarkdownAsync(Guid id, CancellationToken ct = default);
    Task<List<MarkdownExportDto>> GetMarkdownByTopicAsync(Guid topicId, CancellationToken ct = default);

    /// <summary>Fase 12.2: un .md por nota, de TODOS los temas de la materia.</summary>
    Task<List<MarkdownExportDto>> GetMarkdownBySubjectAsync(Guid subjectId, CancellationToken ct = default);
}
