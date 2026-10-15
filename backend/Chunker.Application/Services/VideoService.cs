using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Videos;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

public interface IVideoService
{
    Task<List<VideoDto>> GetAllAsync(Guid? subjectId = null, CancellationToken ct = default);
    Task<VideoDto> CreateAsync(CreateVideoDto dto, CancellationToken ct = default);
    Task<VideoDto> UpdateAsync(Guid id, UpdateVideoDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task LinkToNoteAsync(Guid noteId, Guid videoId, CancellationToken ct = default);
    Task UnlinkFromNoteAsync(Guid noteId, Guid videoId, CancellationToken ct = default);
}

/// <summary>
/// Referencias de video (PRD §5.5): CRUD + asociación N:N con notas.
/// La transcripción es texto pegado a mano — no hay scraping (no-objetivo v1).
/// </summary>
public class VideoService : IVideoService
{
    // IVideoRepository extiende el genérico: sirve para CRUD y además para el filtro por materia.
    private readonly IVideoRepository _videos;
    private readonly INoteRepository _notes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateVideoDto> _createValidator;
    private readonly IValidator<UpdateVideoDto> _updateValidator;

    public VideoService(
        IVideoRepository videos,
        INoteRepository notes,
        IUnitOfWork unitOfWork,
        IValidator<CreateVideoDto> createValidator,
        IValidator<UpdateVideoDto> updateValidator)
    {
        _videos = videos;
        _notes = notes;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    /// <summary>
    /// Lista de videos. CONCEPTO: parámetro opcional (<c>Guid? subjectId = null</c>). Sin materia (null)
    /// camino de siempre: todos los videos. Con materia: solo los de notas de esa materia.
    /// POR QUÉ el null es el camino viejo: el filtro es aditivo y el caso sin query no cambia.
    /// </summary>
    public async Task<List<VideoDto>> GetAllAsync(Guid? subjectId = null, CancellationToken ct = default)
    {
        var videos = subjectId is null
            ? await _videos.GetAllAsync(ct)
            : await _videos.ListBySubjectAsync(subjectId.Value, ct);
        return videos
            .OrderByDescending(v => v.CreatedAt)
            .Select(v => new VideoDto(v.Id, v.Url, v.Title, v.Platform,
                v.Transcript, v.CreatedAt, v.Notes.Count))
            .ToList();
    }

    public async Task<VideoDto> CreateAsync(CreateVideoDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        var video = new VideoReference
        {
            Id = Guid.NewGuid(),
            Url = dto.Url.Trim(),
            Title = dto.Title.Trim(),
            Platform = dto.Platform?.Trim(),
            Transcript = string.IsNullOrWhiteSpace(dto.Transcript) ? null : dto.Transcript.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _videos.AddAsync(video, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new VideoDto(video.Id, video.Url, video.Title, video.Platform,
            video.Transcript, video.CreatedAt, 0);
    }

    public async Task<VideoDto> UpdateAsync(Guid id, UpdateVideoDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var video = await _videos.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Video", id);

        video.Url = dto.Url.Trim();
        video.Title = dto.Title.Trim();
        video.Platform = dto.Platform?.Trim();
        video.Transcript = string.IsNullOrWhiteSpace(dto.Transcript) ? null : dto.Transcript.Trim();

        _videos.Update(video);
        await _unitOfWork.SaveChangesAsync(ct);

        return new VideoDto(video.Id, video.Url, video.Title, video.Platform,
            video.Transcript, video.CreatedAt, video.Notes.Count);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var video = await _videos.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Video", id);

        _videos.Remove(video); // las filas de NoteVideoReferences caen en cascada
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task LinkToNoteAsync(Guid noteId, Guid videoId, CancellationToken ct = default)
    {
        var note = await _notes.GetWithDetailsAsync(noteId, ct)
            ?? throw new NotFoundException("Nota", noteId);

        // tracked: true — el video se va a ASOCIAR a la nota (lección del bug #5).
        var video = (await _videos.ListAsync(v => v.Id == videoId, ct, tracked: true)).FirstOrDefault()
            ?? throw new NotFoundException("Video", videoId);

        if (note.Videos.Any(v => v.Id == videoId))
            throw new ConflictException("Ese video ya está asociado a la nota.");

        note.Videos.Add(video);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task UnlinkFromNoteAsync(Guid noteId, Guid videoId, CancellationToken ct = default)
    {
        var note = await _notes.GetWithDetailsAsync(noteId, ct)
            ?? throw new NotFoundException("Nota", noteId);

        var video = note.Videos.FirstOrDefault(v => v.Id == videoId)
            ?? throw new NotFoundException("Ese video no está asociado a la nota.");

        note.Videos.Remove(video);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}
