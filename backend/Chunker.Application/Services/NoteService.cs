using System.Security.Cryptography;
using System.Text;
using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Notes;
using Chunker.Application.Interfaces;
using Chunker.Application.Mappings;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// CRUD de notas. Cada guardado recalcula el ContentHash (SHA-256 del
/// contenido): es la "huella digital" que en la Fase 4 permitirá detectar si
/// una nota cambió al reimportar un .md desde Obsidian (PRD §5.9) sin
/// comparar textos completos.
/// </summary>
public class NoteService : INoteService
{
    // Desde la Fase 2 el servicio usa el repositorio ESPECÍFICO (INoteRepository):
    // hereda todo el CRUD genérico y agrega las consultas con relaciones.
    private readonly INoteRepository _notes;
    private readonly IRepository<Topic> _topics;
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<Tag> _tags;
    private readonly IRepository<NoteLink> _links;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateNoteDto> _createValidator;
    private readonly IValidator<UpdateNoteDto> _updateValidator;
    private readonly IValidator<SetTagsDto> _tagsValidator;

    public NoteService(
        INoteRepository notes,
        IRepository<Topic> topics,
        IRepository<Subject> subjects,
        IRepository<Tag> tags,
        IRepository<NoteLink> links,
        IUnitOfWork unitOfWork,
        IValidator<CreateNoteDto> createValidator,
        IValidator<UpdateNoteDto> updateValidator,
        IValidator<SetTagsDto> tagsValidator)
    {
        _notes = notes;
        _topics = topics;
        _subjects = subjects;
        _tags = tags;
        _links = links;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _tagsValidator = tagsValidator;
    }

    public async Task<List<NoteDto>> GetByTopicAsync(Guid topicId, CancellationToken ct = default)
    {
        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        // Con detalles (tags y enlaces): la Biblioteca los muestra en la lista.
        // Más recientes primero: lo último que dictaste es lo primero que ves.
        var notes = await _notes.ListByTopicWithDetailsAsync(topicId, ct);
        return notes.Select(n => n.ToDto()).ToList();
    }

    public async Task<NoteDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var note = await _notes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);
        return note.ToDto();
    }

    public async Task<NoteDto> CreateAsync(CreateNoteDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        if (!await _topics.ExistsAsync(dto.TopicId, ct))
            throw new NotFoundException("Tema", dto.TopicId);

        var note = new Note
        {
            Id = Guid.NewGuid(), // Guid estable: viajará en el frontmatter del .md
            TopicId = dto.TopicId,
            Titulo = dto.Titulo.Trim(),
            Cuerpo = dto.Cuerpo.Trim(),
            Metafora = string.IsNullOrWhiteSpace(dto.Metafora) ? null : dto.Metafora.Trim(),
            Dificultad = dto.Dificultad,
            CreatedAt = DateTime.UtcNow
        };
        note.ContentHash = ComputeContentHash(note);

        await _notes.AddAsync(note, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return note.ToDto();
    }

    public async Task<NoteDto> UpdateAsync(Guid id, UpdateNoteDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var note = await _notes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);

        note.Titulo = dto.Titulo.Trim();
        note.Cuerpo = dto.Cuerpo.Trim();
        note.Metafora = string.IsNullOrWhiteSpace(dto.Metafora) ? null : dto.Metafora.Trim();
        note.Dificultad = dto.Dificultad;
        note.UpdatedAt = DateTime.UtcNow;
        note.ContentHash = ComputeContentHash(note);

        _notes.Update(note);
        await _unitOfWork.SaveChangesAsync(ct);

        return note.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var note = await _notes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);

        _notes.Remove(note);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    // ------------------- Fase 2: tags, enlaces y exportación -------------------

    public async Task<NoteDto> SetTagsAsync(Guid id, SetTagsDto dto, CancellationToken ct = default)
    {
        await _tagsValidator.ValidateAndThrowAsync(dto, ct);

        var note = await _notes.GetWithDetailsAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);

        // Normalizar: minúsculas + sin espacios extremos + sin duplicados.
        // "React" y " react " son el mismo tag.
        var nombres = dto.Tags
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 0)
            .Distinct()
            .ToList();

        // Reutilizar los tags que ya existen y crear solo los nuevos
        // (el índice único de Nombre lo garantiza también a nivel BD).
        // tracked: true — van a asociarse a la nota; si vinieran sin rastrear,
        // EF los tomaría por nuevos e intentaría re-insertarlos (500 por el
        // índice único). Bug real de esta fase, documentado en COMANDOS.md.
        var existentes = await _tags.ListAsync(t => nombres.Contains(t.Nombre), ct, tracked: true);
        var nuevos = nombres
            .Except(existentes.Select(t => t.Nombre))
            .Select(nombre => new Tag { Id = Guid.NewGuid(), Nombre = nombre })
            .ToList();
        foreach (var tag in nuevos)
            await _tags.AddAsync(tag, ct);

        // Reemplazo completo del conjunto (la UI manda el estado final):
        // EF Core sincroniza la tabla intermedia NoteTags por su cuenta.
        note.Tags.Clear();
        foreach (var tag in existentes.Concat(nuevos))
            note.Tags.Add(tag);

        await _unitOfWork.SaveChangesAsync(ct);
        return note.ToDto();
    }

    public async Task<NoteDto> AddLinkAsync(Guid id, CreateLinkDto dto, CancellationToken ct = default)
    {
        if (dto.ToNoteId == id)
            throw new ConflictException("Una nota no puede enlazarse consigo misma.");

        var note = await _notes.GetWithDetailsAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);

        if (!await _notes.ExistsAsync(dto.ToNoteId, ct))
            throw new NotFoundException("Nota destino", dto.ToNoteId);

        if (note.LinksSalientes.Any(l => l.ToNoteId == dto.ToNoteId))
            throw new ConflictException("Ese enlace ya existe.");

        await _links.AddAsync(new NoteLink
        {
            Id = Guid.NewGuid(),
            FromNoteId = id,
            ToNoteId = dto.ToNoteId
        }, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Releer con detalles para devolver el DTO con el enlace y su título.
        var actualizada = await _notes.GetWithDetailsAsync(id, ct);
        return actualizada!.ToDto();
    }

    public async Task<NoteDto> RemoveLinkAsync(Guid id, Guid toNoteId, CancellationToken ct = default)
    {
        var note = await _notes.GetWithDetailsAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);

        var link = note.LinksSalientes.FirstOrDefault(l => l.ToNoteId == toNoteId)
            ?? throw new NotFoundException("No existe ese enlace entre las notas.");

        _links.Remove(link);
        await _unitOfWork.SaveChangesAsync(ct);

        note.LinksSalientes.Remove(link);
        return note.ToDto();
    }

    public async Task<MarkdownExportDto> GetMarkdownAsync(Guid id, CancellationToken ct = default)
    {
        var note = await _notes.GetWithDetailsAsync(id, ct)
            ?? throw new NotFoundException("Nota", id);

        // La generación es una función pura: el servicio solo carga y delega.
        return new MarkdownExportDto(
            NoteMarkdownExporter.NombreArchivo(note),
            NoteMarkdownExporter.Generar(note));
    }

    public async Task<List<MarkdownExportDto>> GetMarkdownByTopicAsync(Guid topicId, CancellationToken ct = default)
    {
        if (!await _topics.ExistsAsync(topicId, ct))
            throw new NotFoundException("Tema", topicId);

        // Un .md por nota (decisión §12.4): se devuelve la lista y el cliente
        // decide cómo agruparla al copiar.
        var notes = await _notes.ListByTopicWithDetailsAsync(topicId, ct);
        return notes
            .Select(n => new MarkdownExportDto(
                NoteMarkdownExporter.NombreArchivo(n),
                NoteMarkdownExporter.Generar(n)))
            .ToList();
    }

    public async Task<List<MarkdownExportDto>> GetMarkdownBySubjectAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        if (!await _subjects.ExistsAsync(subjectId, ct))
            throw new NotFoundException("Materia", subjectId);

        // Devuelve una LISTA, igual que la exportación por tema, y no un texto
        // concatenado: el separador entre archivos vive en el cliente (D-16) y
        // duplicarlo aquí crearía una segunda fuente de verdad del formato.
        var notes = await _notes.ListBySubjectWithDetailsAsync(subjectId, ct);
        return notes
            .Select(n => new MarkdownExportDto(
                NoteMarkdownExporter.NombreArchivo(n),
                NoteMarkdownExporter.Generar(n)))
            .ToList();
    }

    /// <summary>
    /// CONCEPTO: hash de contenido (SHA-256, hex de 64 chars).
    /// Dos notas con el mismo contenido producen el mismo hash; cambiar una
    /// letra lo cambia por completo. El separador '\n' evita ambigüedades
    /// (que "ab"+"c" y "a"+"bc" den lo mismo). SHA-256 aquí NO es para
    /// seguridad (eso es PBKDF2 en contraseñas), es para DETECTAR CAMBIOS.
    /// </summary>
    private static string ComputeContentHash(Note note)
    {
        var contenido = $"{note.Titulo}\n{note.Cuerpo}\n{note.Metafora}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(contenido));
        return Convert.ToHexStringLower(bytes);
    }
}
