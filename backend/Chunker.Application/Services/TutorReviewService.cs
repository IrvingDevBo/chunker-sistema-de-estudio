using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Notes;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

public interface ITutorReviewService
{
    /// <summary>Prompt de "Revisar con IA" de una NOTA: su Recurso, sus tarjetas y el prompt de nota.</summary>
    Task<TutorReviewDto> ForNoteAsync(Guid noteId, CancellationToken ct = default);

    /// <summary>Prompt de "Revisar con IA" de una SELECCIÓN de tarjetas: solo los recursos de sus notas.</summary>
    Task<TutorReviewDto> ForSelectionAsync(IReadOnlyList<Guid> cardIds, CancellationToken ct = default);

    /// <summary>
    /// Prompt de CONEXIÓN entre temas elegidos, o de BÚSQUEDA PROFUNDA de la materia si no se dan temas
    /// (A2f, spec connection-questions).
    /// </summary>
    Task<TutorReviewDto> ConnectionPromptAsync(Guid subjectId, IReadOnlyList<Guid>? topicIds, CancellationToken ct = default);
}

/// <summary>
/// Arma los textos de "Revisar con IA" (spec ai-tutor-review, design D5). Carga los datos y delega el
/// formato en <see cref="TutorPrompts"/> (función pura). El marcador sale de una sola fuente (Card.Marker).
/// </summary>
public class TutorReviewService : ITutorReviewService
{
    private readonly INoteRepository _notes;
    private readonly ICardRepository _cards;
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<Topic> _topics;

    public TutorReviewService(
        INoteRepository notes, ICardRepository cards, IRepository<Subject> subjects, IRepository<Topic> topics)
    {
        _notes = notes;
        _cards = cards;
        _subjects = subjects;
        _topics = topics;
    }

    public async Task<TutorReviewDto> ConnectionPromptAsync(
        Guid subjectId, IReadOnlyList<Guid>? topicIds, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(subjectId, ct)
            ?? throw new NotFoundException("Materia", subjectId);

        // Con temas elegidos: prompt de conexión que los nombra. Sin temas: búsqueda profunda.
        if (topicIds is { Count: > 0 })
        {
            var ids = topicIds.ToList();
            var temas = await _topics.ListAsync(t => t.SubjectId == subjectId && ids.Contains(t.Id), ct);
            // Conserva el orden pedido.
            var nombres = topicIds
                .Select(id => temas.FirstOrDefault(t => t.Id == id)?.Name)
                .Where(n => n is not null)
                .Select(n => n!)
                .ToList();
            return new TutorReviewDto(TutorPrompts.ConnectionReview(subject.Name, nombres));
        }

        return new TutorReviewDto(TutorPrompts.DeepSearchReview(subject.Name));
    }

    public async Task<TutorReviewDto> ForNoteAsync(Guid noteId, CancellationToken ct = default)
    {
        var note = await _notes.GetByIdAsync(noteId, ct)
            ?? throw new NotFoundException("Nota", noteId);

        var cards = (await _cards.ListByNoteAsync(noteId, ct))
            .Select(ToTutorCard)
            .ToList();

        return new TutorReviewDto(TutorPrompts.NoteReview(note.Title, note.Resource, cards));
    }

    public async Task<TutorReviewDto> ForSelectionAsync(IReadOnlyList<Guid> cardIds, CancellationToken ct = default)
    {
        var cards = await _cards.ListByIdsWithNoteAsync(cardIds, ct);
        // Conservar el ORDEN pedido por el llamador (la selección viene ya ordenada).
        var porId = cards.ToDictionary(c => c.Id);
        var ordenadas = cardIds.Where(porId.ContainsKey).Select(id => porId[id]).ToList();

        // Solo los recursos de las notas IMPLICADAS (una vez cada una, en orden de aparición).
        var vistas = new HashSet<Guid>();
        var recursos = new List<(string Titulo, string Recurso)>();
        foreach (var c in ordenadas)
        {
            if (c.Note is null || c.Note.Resource is null) continue;
            if (vistas.Add(c.Note.Id))
                recursos.Add((c.Note.Title, c.Note.Resource));
        }

        var tutorCards = ordenadas.Select(ToTutorCard).ToList();
        return new TutorReviewDto(TutorPrompts.SelectionReview(recursos, tutorCards));
    }

    private static TutorCard ToTutorCard(Chunker.Domain.Entities.Card c) =>
        new(c.Marker, c.Question, c.Answer, c.Metaphor);
}
