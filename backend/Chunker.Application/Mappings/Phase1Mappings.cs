using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.DTOs.Topics;
using Chunker.Domain.Entities;

namespace Chunker.Application.Mappings;

/// <summary>
/// Mapeos manuales de las entidades de la Fase 1 (mismo criterio que
/// SubjectMappings: explícito, sin AutoMapper — decisión registrada).
/// </summary>
public static class Phase1Mappings
{
    public static TopicDto ToDto(this Topic t, int cardsInPractice = 0) =>
        new(t.Id, t.SubjectId, t.Name, t.Difficulty, t.CreatedAt, t.EstimatedTimeMin, cardsInPractice, t.IsConnections);

    public static NoteDto ToDto(this Note n) =>
        new(n.Id, n.TopicId, n.Title, n.Body, n.Metaphor, n.Difficulty, n.CreatedAt, n.UpdatedAt,
            // Si las relaciones no fueron cargadas (Include), quedan listas
            // vacías: el DTO nunca es null en colecciones.
            n.Tags.Select(t => t.Name).OrderBy(x => x).ToList(),
            n.OutgoingLinks
                .Where(l => l.To is not null)
                .Select(l => new NoteLinkDto(l.ToNoteId, l.To!.Title))
                .OrderBy(l => l.Title)
                .ToList(),
            n.Cards.Count,
            n.Videos
                .Select(v => new Application.DTOs.Videos.VideoRefDto(v.Id, v.Title, v.Url))
                .OrderBy(v => v.Title)
                .ToList(),
            // Puente al vault: la marca viaja siempre (la edición y el detalle de la nota la necesitan).
            IsReference: n.IsReference,
            Resource: n.Resource,
            // Origen (change note-pomodoro-origin): se arma acá, no en el repositorio, para que la
            // regla "sin tema cae a solo la fecha" viva en un solo lugar. Si PomodoroSession no fue
            // incluida (Include), o su Topic no fue incluido/ya no existe, el "?." deja el campo en
            // null sin reventar — exactamente el fallback defensivo que pide la spec.
            PomodoroStartedAt: n.PomodoroSession?.StartedAt,
            PomodoroTopicName: n.PomodoroSession?.Topic?.Name);

    public static PomodoroSessionDto ToDto(this PomodoroSession p) =>
        new(p.Id, p.SubjectId, p.TopicId, p.FocusPhaseMin, p.NotesPhaseMin,
            p.OffScreenPhaseMin, p.StartedAt, p.CompletedAt,
            p.Mode.ToDb(),
            p.ActualFocusSec, p.ActualNotesSec,
            // El descanso sugerido solo tiene sentido en cronómetro y cuando ya
            // se midieron los tiempos reales. La tabla vive en BreakCalculator
            // (una sola vez); aquí solo se consulta.
            p.Mode == SessionMode.Stopwatch && (p.ActualFocusSec is not null || p.ActualNotesSec is not null)
                ? Services.BreakCalculator.BreakMinFromSeconds((p.ActualFocusSec ?? 0) + (p.ActualNotesSec ?? 0))
                : null,
            p.Goal, p.EstimatedMin, p.Achieved, p.Journal,
            // Tarea 3.3/3.4: estado explícito y marca de pausa (ver D1/D6).
            p.Status.ToDb(), p.PausedAt);

    public static DistractionDto ToDto(this Distraction d) =>
        new(d.Id, d.Text, d.CreatedAt);
}
