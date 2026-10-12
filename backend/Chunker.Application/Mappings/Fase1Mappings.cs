using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.DTOs.Topics;
using Chunker.Domain.Entities;

namespace Chunker.Application.Mappings;

/// <summary>
/// Mapeos manuales de las entidades de la Fase 1 (mismo criterio que
/// SubjectMappings: explícito, sin AutoMapper — decisión registrada).
/// </summary>
public static class Fase1Mappings
{
    public static TopicDto ToDto(this Topic t) =>
        new(t.Id, t.SubjectId, t.Nombre, t.Dificultad, t.CreatedAt, t.TiempoEstimadoMin);

    public static NoteDto ToDto(this Note n) =>
        new(n.Id, n.TopicId, n.Titulo, n.Cuerpo, n.Metafora, n.Dificultad, n.CreatedAt, n.UpdatedAt,
            // Si las relaciones no fueron cargadas (Include), quedan listas
            // vacías: el DTO nunca es null en colecciones.
            n.Tags.Select(t => t.Nombre).OrderBy(x => x).ToList(),
            n.LinksSalientes
                .Where(l => l.To is not null)
                .Select(l => new NoteLinkDto(l.ToNoteId, l.To!.Titulo))
                .OrderBy(l => l.Titulo)
                .ToList(),
            n.Cards.Count,
            n.Videos
                .Select(v => new Application.DTOs.Videos.VideoRefDto(v.Id, v.Titulo, v.Url))
                .OrderBy(v => v.Titulo)
                .ToList());

    public static PomodoroSessionDto ToDto(this PomodoroSession p) =>
        new(p.Id, p.SubjectId, p.TopicId, p.FaseFocoMin, p.FaseNotasMin,
            p.FaseSinPantallaMin, p.StartedAt, p.CompletedAt,
            p.Modo.ToString(),
            p.FocoRealSeg, p.NotasRealSeg,
            // El descanso sugerido solo tiene sentido en cronómetro y cuando ya
            // se midieron los tiempos reales. La tabla vive en CalculadoraDescanso
            // (una sola vez); aquí solo se consulta.
            p.Modo == ModoSesion.Cronometro && (p.FocoRealSeg is not null || p.NotasRealSeg is not null)
                ? Services.CalculadoraDescanso.DescansoMinDesdeSegundos((p.FocoRealSeg ?? 0) + (p.NotasRealSeg ?? 0))
                : null,
            p.Objetivo, p.EstimadoMin, p.Logrado, p.Bitacora);

    public static DistractionDto ToDto(this Distraction d) =>
        new(d.Id, d.Texto, d.CreatedAt);
}
