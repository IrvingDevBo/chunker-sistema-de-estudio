using System.Text;
using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;

namespace Chunker.Application.Services;

/// <summary>
/// FUNCIÓN PURA que genera el markdown de la bitácora de UNA materia (Fase 12.3).
/// Misma familia que <see cref="NoteMarkdownExporter"/> y
/// <see cref="RoundMarkdownExporter"/>: sin I/O, misma entrada → misma salida, y
/// el formato vive en el backend una sola vez.
///
/// A diferencia de las notas, aquí SÍ se devuelve un único documento y no un
/// archivo por entrada: la bitácora se lee como un diario en orden, no como
/// fichas independientes que vayan a Obsidian por separado.
/// </summary>
public static class JournalMarkdownExporter
{
    public static MarkdownExportDto Generate(string materiaNombre, IReadOnlyList<JournalEntryDto> entradas)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"# Bitácora — {materiaNombre}");
        sb.AppendLine();
        sb.AppendLine($"- **Entradas:** {entradas.Count}");
        if (entradas.Count > 0)
        {
            // Rango real cubierto: da contexto sin tener que leerlo entero.
            var desde = entradas.Min(e => e.Date).ToLocalTime();
            var hasta = entradas.Max(e => e.Date).ToLocalTime();
            sb.AppendLine($"- **Periodo:** {desde:yyyy-MM-dd} → {hasta:yyyy-MM-dd}");
            sb.AppendLine($"- **Tiempo de foco:** {entradas.Sum(e => e.FocusMinutes)} min");
        }
        sb.AppendLine();

        foreach (var e in entradas)
        {
            // Fecha LOCAL: la BD guarda UTC, pero quien lee la bitácora piensa
            // en el día en que se sentó a trabajar (mismo criterio que el puente).
            sb.AppendLine($"## {e.Date.ToLocalTime():yyyy-MM-dd HH:mm} — {e.TopicName}");
            sb.AppendLine($"*{e.FocusMinutes} min de foco*");
            sb.AppendLine();

            // Solo aparece en Trabajo: en Estudio estos campos quedan null y la
            // entrada sale limpia, sin viñetas vacías.
            if (!string.IsNullOrWhiteSpace(e.Goal))
                sb.AppendLine($"**Objetivo:** {e.Goal}");
            if (e.Achieved is bool logrado)
                sb.AppendLine($"**¿Logrado?** {(logrado ? "sí" : "no")}");
            if (!string.IsNullOrWhiteSpace(e.Goal) || e.Achieved is not null)
                sb.AppendLine();

            sb.AppendLine(e.Content);
            sb.AppendLine();
        }

        var archivo = $"bitacora-{Sanear(materiaNombre)}.md";
        return new MarkdownExportDto(archivo, sb.ToString());
    }

    /// <summary>Nombre de archivo seguro (misma idea que NoteMarkdownExporter).</summary>
    private static string Sanear(string nombre)
    {
        var limpio = new string(nombre
            .Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-')
            .ToArray());
        while (limpio.Contains("--")) limpio = limpio.Replace("--", "-");
        return limpio.Trim('-');
    }
}
