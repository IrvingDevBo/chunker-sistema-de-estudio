using Chunker.Application.DTOs.Study;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implementa las consultas de práctica inteligente con agregación en SQL
/// (GROUP BY/COUNT) sobre ReviewLog y Cards. Aquí `ReviewLog` deja de ser una
/// simple bitácora y se vuelve INSUMO ACTIVO de la selección de estudio.
/// </summary>
public class StudyRepository : IStudyRepository
{
    private readonly ChunkerDbContext _context;

    public StudyRepository(ChunkerDbContext context) => _context = context;

    public async Task<Dictionary<Guid, (int Fallos, int Total)>> GetFailureStatsAsync(CancellationToken ct = default)
    {
        // "otraVez" y "dificil" cuentan como FALLO (lo que más cuesta). GROUP BY
        // en SQL; se proyecta a tipo ANÓNIMO (no a un record, por el bug #6:
        // EF no traduce el constructor de un record dentro de la proyección).
        var stats = await _context.ReviewLogs
            .GroupBy(l => l.CardId)
            .Select(g => new
            {
                CardId = g.Key,
                Total = g.Count(),
                Fallos = g.Count(l => l.Calificacion == "otraVez" || l.Calificacion == "dificil")
            })
            .ToListAsync(ct);

        return stats.ToDictionary(s => s.CardId, s => (s.Fallos, s.Total));
    }

    public async Task<Dictionary<Guid, List<string>>> GetRecentCalificacionesAsync(
        List<Guid> cardIds, CancellationToken ct = default)
    {
        if (cardIds.Count == 0) return new();

        // Se traen los logs de esas tarjetas ordenados por fecha desc y se
        // agrupan en memoria (las tarjetas "due" son pocas — barato).
        var logs = await _context.ReviewLogs
            .AsNoTracking()
            .Where(l => cardIds.Contains(l.CardId))
            .OrderByDescending(l => l.Fecha)
            .Select(l => new { l.CardId, l.Calificacion })
            .ToListAsync(ct);

        return logs
            .GroupBy(l => l.CardId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Calificacion).ToList());
    }

    public async Task<List<HardStartTopicDto>> GetTopicsByDifficultyAsync(CancellationToken ct = default)
    {
        var raw = await _context.Topics
            .AsNoTracking()
            .Select(t => new
            {
                t.Id,
                t.Nombre,
                t.SubjectId,
                SubjectNombre = t.Subject!.Nombre,
                t.Dificultad,
                Notas = t.Notes.Count
            })
            // Dificultad desc con NULLS al final: se ordena primero por "tiene
            // dificultad" y luego por el valor.
            .OrderByDescending(t => t.Dificultad.HasValue)
            .ThenByDescending(t => t.Dificultad)
            .ThenBy(t => t.Nombre)
            .ToListAsync(ct);

        return raw
            .Select(t => new HardStartTopicDto(t.Id, t.Nombre, t.SubjectId, t.SubjectNombre, t.Dificultad, t.Notas))
            .ToList();
    }

    public async Task<List<Card>> ListCardsByTopicsAsync(List<Guid> topicIds, CancellationToken ct = default) =>
        await _context.Cards
            .AsNoTracking()
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Note != null && topicIds.Contains(c.Note.TopicId))
            .ToListAsync(ct);

    public async Task<List<Card>> ListCardsByTopicsWithScheduleAsync(List<Guid> topicIds, CancellationToken ct = default) =>
        await _context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Note != null && topicIds.Contains(c.Note.TopicId))
            .ToListAsync(ct);

    public async Task<List<CardContexto>> GetCardContextsAsync(CancellationToken ct = default) =>
        // Proyección directa a la BD (no se traen entidades completas): cada
        // tarjeta con su tema y materia. Se materializa a un record en memoria
        // (EF no traduce el constructor de un record en la proyección — bug #6).
        (await _context.Cards
            .AsNoTracking()
            .Where(c => c.Note != null)
            .Select(c => new
            {
                c.Id,
                c.Pregunta,
                c.Note!.TopicId,
                TopicNombre = c.Note.Topic!.Nombre,
                SubjectNombre = c.Note.Topic.Subject!.Nombre
            })
            .ToListAsync(ct))
            .Select(x => new CardContexto(x.Id, x.Pregunta, x.TopicId, x.TopicNombre, x.SubjectNombre))
            .ToList();

    public async Task<List<NotaSinTarjetas>> GetNotasSinTarjetasAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default) =>
        (await _context.Notes
            .AsNoTracking()
            // El filtro que decide la señal: CERO tarjetas. Se traduce a un
            // NOT EXISTS, no a traer las tarjetas y contarlas en memoria.
            .Where(n => !n.Cards.Any())
            .Where(n => n.CreatedAt >= desdeUtc && n.CreatedAt <= hastaUtc)
            // Solo materias de ESTUDIO: en un proyecto de Trabajo la nota es
            // bitácora de lo que hiciste, no material para repasar. Pedir
            // convertirla en flashcards sería justo lo contrario de su función.
            .Where(n => n.Topic!.Subject!.Tipo == TipoMateria.Estudio)
            .Select(n => new
            {
                n.Id,
                n.Titulo,
                n.TopicId,
                TopicNombre = n.Topic!.Nombre,
                n.Topic.SubjectId,
                SubjectNombre = n.Topic.Subject!.Nombre,
                n.CreatedAt,
            })
            .ToListAsync(ct))
            .Select(x => new NotaSinTarjetas(
                x.Id, x.Titulo, x.TopicId, x.TopicNombre, x.SubjectId, x.SubjectNombre, x.CreatedAt))
            // Más reciente primero: lo fresco es lo que aún puedes convertir
            // sin releer la nota entera.
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

    public async Task<List<MarcaDeProblema>> GetMarcasDeProblemaAsync(CancellationToken ct = default) =>
        (await _context.RespuestasRonda
            .AsNoTracking()
            // Solo las filas que marcan algo, y que aún apuntan a una tarjeta
            // viva (CardId es SetNull: si borraste la tarjeta, no hay nada que
            // corregir).
            .Where(r => r.PreguntaConProblema || r.MetaforaConProblema)
            .Where(r => r.MarcadaEn != null)
            .Where(r => r.CardId != null && r.Card!.Note != null)
            .Select(r => new
            {
                CardId = r.CardId!.Value,
                r.Card!.Pregunta,
                r.Card.NoteId,
                r.Card.Note!.TopicId,
                TopicNombre = r.Card.Note.Topic!.Nombre,
                r.Card.Note.Topic.SubjectId,
                SubjectNombre = r.Card.Note.Topic.Subject!.Nombre,
                CardUpdatedAt = r.Card.UpdatedAt,
                r.PreguntaConProblema,
                r.MetaforaConProblema,
                r.Observacion,
                MarcadaEn = r.MarcadaEn!.Value,
            })
            .ToListAsync(ct))
            .Select(x => new MarcaDeProblema(
                x.CardId, x.Pregunta, x.NoteId, x.TopicId, x.TopicNombre,
                x.SubjectId, x.SubjectNombre, x.CardUpdatedAt,
                x.PreguntaConProblema, x.MetaforaConProblema, x.Observacion, x.MarcadaEn))
            .ToList();
}
