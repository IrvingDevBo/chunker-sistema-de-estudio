using System.Text;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>
/// CONCEPTO: FUNCIÓN PURA como servicio de dominio de la exportación.
/// Genera el markdown de Obsidian (PRD §9) a partir de una nota YA CARGADA:
/// no toca base de datos, no tiene estado, misma entrada → misma salida.
/// Por eso es una clase estática y no un servicio inyectado: no hay ninguna
/// dependencia que invertir, y así es trivial de testear (se le pasa una
/// Note en memoria y se asserta el string).
///
/// Estructura generada (PRD §9):
///   frontmatter YAML (id, titulo, materia, tema, tags, fecha, tecnica)
///   # Título + cuerpo
///   **Metáfora:** (si hay)
///   ## Conecta con → wikilinks [[...]] desde los NoteLink
///   #flashcards → una línea "pregunta :: respuesta ^marker" por tarjeta,
///   solo si la nota tiene tarjetas (sintaxis del plugin Spaced Repetition)
/// </summary>
public static class NoteMarkdownExporter
{
    public static string Generate(Note note)
    {
        var sb = new StringBuilder();

        // --- Frontmatter YAML: Obsidian lo lee como "propiedades" de la nota.
        // El id (GUID) es el ancla del round-trip (PRD §5.9): al reimportar
        // el .md, la app reconocerá la nota por este valor.
        sb.AppendLine("---");
        sb.AppendLine($"id: {note.Id}");
        sb.AppendLine($"titulo: \"{EscapeYaml(note.Title)}\"");
        sb.AppendLine($"materia: {note.Topic?.Subject?.Name}");
        sb.AppendLine($"tema: {note.Topic?.Name}");
        var tags = note.Tags.Select(t => t.Name).OrderBy(t => t).ToList();
        sb.AppendLine($"tags: [{string.Join(", ", tags)}]");
        sb.AppendLine($"fecha: {note.CreatedAt:yyyy-MM-dd}");
        sb.AppendLine("tecnica: recuerdo-activo");
        sb.AppendLine("---");
        sb.AppendLine();

        sb.AppendLine($"# {note.Title}");
        sb.AppendLine();
        sb.AppendLine(note.Body);

        if (!string.IsNullOrWhiteSpace(note.Metaphor))
        {
            sb.AppendLine();
            sb.AppendLine($"**Metáfora:** {note.Metaphor}");
        }

        // --- Wikilinks: cómo encaja este chunk con los demás (pilar 4).
        var links = note.OutgoingLinks
            .Where(l => l.To is not null)
            .Select(l => l.To!.Title)
            .OrderBy(t => t)
            .ToList();
        if (links.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Conecta con");
            foreach (var title in links)
                sb.AppendLine($"- [[{title}]]");
        }

        // --- Referencias de video (Fase 4, PRD §5.5): enlace markdown normal;
        // la transcripción NO viaja al .md (vive en el sistema).
        if (note.Videos.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Referencia de video");
            foreach (var video in note.Videos.OrderBy(v => v.Title))
                sb.AppendLine($"- [{video.Title}]({video.Url}) — transcripción guardada en el sistema");
        }

        // --- Flashcards (Fase 3, PRD §9): sintaxis "pregunta :: respuesta"
        // compatible con el plugin Spaced Repetition de Obsidian. El ^marker
        // (8 hex del GUID de la tarjeta) es el ancla que permite reimportar
        // sin perder el progreso de repaso.
        if (note.Cards.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine("#flashcards");
            foreach (var card in note.Cards.OrderBy(c => c.CreatedAt))
                sb.AppendLine($"{card.Question} :: {FlattenAnswer(card.Answer)} ^{card.Marker}");
        }

        return sb.ToString();
    }

    // El formato del plugin es UNA línea por tarjeta: los saltos de línea de
    // la respuesta se aplanan a espacios al exportar.
    private static string FlattenAnswer(string answer) =>
        answer.ReplaceLineEndings(" ").Trim();

    /// <summary>
    /// Nombre de archivo sugerido: el título saneado + .md (un archivo por
    /// nota = notas atómicas estilo Zettelkasten, decisión §12.4 del PRD).
    /// </summary>
    public static string FileName(Note note)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var clean = new string(note.Title.Select(c => invalidChars.Contains(c) ? '-' : c).ToArray()).Trim();
        return $"{clean}.md";
    }

    // Dentro de comillas dobles YAML, las comillas del texto se duplican.
    private static string EscapeYaml(string text) => text.Replace("\"", "\\\"");
}
