using System.Linq.Expressions;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Videos;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Common;
using Chunker.Domain.Entities;

namespace Chunker.Tests.Fakes;

/// <summary>
/// FAKES en memoria para testear ImportService sin BD ni EF. Cada fake implementa
/// TODOS los miembros de su interfaz (no solo los que usa ImportService), pero
/// los que el import no toca lanzan NotSupportedException: si algún día el import
/// empieza a usarlos, el test falla con un mensaje claro en vez de devolver datos
/// falsos en silencio.
/// POR QUÉ fakes a mano y no Moq/NSubstitute: el proyecto de tests no tiene esos
/// paquetes y no se agregan dependencias solo para esto.
/// </summary>

/// <summary>Repositorio genérico en memoria. Guarda las llamadas de escritura para que el test
/// pueda afirmar que NO se tocó nada cuando el import rechaza un archivo.</summary>
public class FakeRepository<T> : IRepository<T> where T : Entity
{
    public List<T> Items { get; } = new();
    public List<T> Actualizados { get; } = new();

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(Items.FirstOrDefault(e => e.Id == id));

    public Task<List<T>> GetAllAsync(CancellationToken ct = default)
        => Task.FromResult(Items.ToList());

    public Task<List<T>> ListAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default, bool tracked = false)
        => Task.FromResult(Items.Where(predicate.Compile()).ToList());

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(Items.Any(e => e.Id == id));

    public Task AddAsync(T entity, CancellationToken ct = default)
    {
        Items.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(T entity) => Actualizados.Add(entity);

    public void Remove(T entity) => Items.Remove(entity);
}

/// <summary>Repositorio de notas: suma las consultas "ricas" (con detalles) sobre el genérico.</summary>
public class FakeNoteRepository : FakeRepository<Note>, INoteRepository
{
    // Devuelve la MISMA instancia guardada: así el test puede comprobar si el import
    // mutó la nota (título, tags) después de reconciliarla.
    public Task<Note?> GetWithDetailsAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(Items.FirstOrDefault(n => n.Id == id));

    public Task<List<Note>> ListByTopicWithDetailsAsync(Guid topicId, CancellationToken ct = default)
        => throw new NotSupportedException("ImportService no lista notas por tema.");

    public Task<List<Note>> ListBySubjectWithDetailsAsync(Guid subjectId, CancellationToken ct = default)
        => throw new NotSupportedException("ImportService no lista notas por materia.");
}

/// <summary>
/// Servicio de notas falso. UpdateAsync y SetTagsAsync aplican el cambio sobre la nota
/// del fake (igual que el real) y registran la llamada, así el test distingue
/// "el import llamó a UpdateAsync" de "la nota cambió por otra vía".
/// </summary>
public class FakeNoteService : INoteService
{
    private readonly FakeNoteRepository _notas;

    public FakeNoteService(FakeNoteRepository notas) => _notas = notas;

    public List<(Guid Id, UpdateNoteDto Dto)> Updates { get; } = new();
    public List<(Guid Id, SetTagsDto Dto)> SetTagsCalls { get; } = new();

    // Recursos (A2b): el import no los usa; no se implementan en el fake.
    public Task<ResourcesMarkdownDto> GetResourcesByTopicAsync(Guid topicId, CancellationToken ct = default) =>
        throw new NotImplementedException();

    public Task<ResourcesMarkdownDto> GetResourcesBySubjectAsync(Guid subjectId, CancellationToken ct = default) =>
        throw new NotImplementedException();

    public Task<NoteDto> UpdateAsync(Guid id, UpdateNoteDto dto, CancellationToken ct = default)
    {
        Updates.Add((id, dto));
        var nota = _notas.Items.Single(n => n.Id == id);
        nota.Title = dto.Title;
        nota.Body = dto.Body;
        nota.Metaphor = dto.Metaphor;
        nota.Difficulty = dto.Difficulty;
        return Task.FromResult(ToDto(nota));
    }

    public Task<NoteDto> SetTagsAsync(Guid id, SetTagsDto dto, CancellationToken ct = default)
    {
        SetTagsCalls.Add((id, dto));
        var nota = _notas.Items.Single(n => n.Id == id);
        nota.Tags = dto.Tags.Select(t => new Tag { Id = Guid.NewGuid(), Name = t }).ToList();
        return Task.FromResult(ToDto(nota));
    }

    private static NoteDto ToDto(Note n) => new(
        n.Id, n.TopicId, n.Title, n.Body, n.Metaphor, n.Difficulty, n.CreatedAt, n.UpdatedAt,
        n.Tags.Select(t => t.Name).ToList(),
        new List<NoteLinkDto>(),
        n.Cards.Count,
        new List<VideoRefDto>());

    public Task<List<NoteDto>> GetByTopicAsync(Guid topicId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<NoteDto>> GetBySubjectAsync(Guid subjectId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<NoteDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<NoteDto> CreateAsync(CreateNoteDto dto, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task DeleteAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<NoteDto> AddLinkAsync(Guid id, CreateLinkDto dto, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<NoteDto> RemoveLinkAsync(Guid id, Guid toNoteId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<MarkdownExportDto> GetMarkdownAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<MarkdownExportDto>> GetMarkdownByTopicAsync(Guid topicId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<MarkdownExportDto>> GetMarkdownBySubjectAsync(Guid subjectId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
}

/// <summary>
/// Servicio de tarjetas falso. Solo registra Create/Update: son las únicas escrituras
/// de tarjetas que hace el import, y el test las usa para afirmar "no se tocó nada".
/// </summary>
public class FakeCardService : ICardService
{
    public List<(Guid NoteId, CreateCardDto Dto)> Creadas { get; } = new();
    public List<(Guid Id, UpdateCardDto Dto)> Actualizadas { get; } = new();

    public Task<CardDto> CreateAsync(Guid noteId, CreateCardDto dto, CancellationToken ct = default)
    {
        Creadas.Add((noteId, dto));
        return Task.FromResult(new CardDto(Guid.NewGuid(), noteId, dto.Question, dto.Answer,
            Guid.NewGuid().ToString("N")[..8], 0, 2.5, 0, DateTime.UtcNow, null, dto.Metaphor));
    }

    public Task<CardDto> UpdateAsync(Guid id, UpdateCardDto dto, CancellationToken ct = default)
    {
        Actualizadas.Add((id, dto));
        return Task.FromResult(new CardDto(id, Guid.Empty, dto.Question, dto.Answer,
            id.ToString("N")[..8], 0, 2.5, 0, DateTime.UtcNow, null, dto.Metaphor));
    }

    public Task<List<CardDto>> GetByNoteAsync(Guid noteId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<CardDto> SetReviewRequestAsync(Guid id, bool requested, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<PracticeCardStateDto>> GetPracticeStateByNoteAsync(Guid noteId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task DeleteAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<DueCardDto>> GetDueAsync(CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<int> CountDueAsync(CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<DueCardDto>> GetDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<DueCardDto>> GetDueAsync(IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<DueCardDto>> GetDueAsync(IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, bool continueReturn, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<int> CountDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<CardDto> ReviewAsync(Guid id, ReviewRequestDto dto, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<List<PracticeCardStateDto>> GetPracticeStateByTopicAsync(Guid topicId, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<NextReviewDto?> GetNextReviewAsync(CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<CardDto> UndoReviewAsync(Guid cardId, UndoReviewDto dto, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
    public Task<CardBatchResultDto> CreateLoteAsync(Guid topicId, CreateCardBatchDto dto, CancellationToken ct = default)
        => throw new NotSupportedException("No usado por ImportService.");
}

/// <summary>Unit of Work falso: cuenta cuántas veces se confirmó el lote.</summary>
public class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCalls { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCalls++;
        return Task.FromResult(0);
    }
}
