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
///   (el bloque #flashcards lo añadirá la Fase 3 cuando existan tarjetas)
/// </summary>
public static class NoteMarkdownExporter
{
    public static string Generar(Note nota)
    {
        var sb = new StringBuilder();

        // --- Frontmatter YAML: Obsidian lo lee como "propiedades" de la nota.
        // El id (GUID) es el ancla del round-trip (PRD §5.9): al reimportar
        // el .md, la app reconocerá la nota por este valor.
        sb.AppendLine("---");
        sb.AppendLine($"id: {nota.Id}");
        sb.AppendLine($"titulo: \"{EscaparYaml(nota.Titulo)}\"");
        sb.AppendLine($"materia: {nota.Topic?.Subject?.Nombre}");
        sb.AppendLine($"tema: {nota.Topic?.Nombre}");
        var tags = nota.Tags.Select(t => t.Nombre).OrderBy(t => t).ToList();
        sb.AppendLine($"tags: [{string.Join(", ", tags)}]");
        sb.AppendLine($"fecha: {nota.CreatedAt:yyyy-MM-dd}");
        sb.AppendLine("tecnica: recuerdo-activo");
        sb.AppendLine("---");
        sb.AppendLine();

        sb.AppendLine($"# {nota.Titulo}");
        sb.AppendLine();
        sb.AppendLine(nota.Cuerpo);

        if (!string.IsNullOrWhiteSpace(nota.Metafora))
        {
            sb.AppendLine();
            sb.AppendLine($"**Metáfora:** {nota.Metafora}");
        }

        // --- Wikilinks: cómo encaja este chunk con los demás (pilar 4).
        var enlaces = nota.LinksSalientes
            .Where(l => l.To is not null)
            .Select(l => l.To!.Titulo)
            .OrderBy(t => t)
            .ToList();
        if (enlaces.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Conecta con");
            foreach (var titulo in enlaces)
                sb.AppendLine($"- [[{titulo}]]");
        }

        // --- Referencias de video (Fase 4, PRD §5.5): enlace markdown normal;
        // la transcripción NO viaja al .md (vive en el sistema).
        if (nota.Videos.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Referencia de video");
            foreach (var video in nota.Videos.OrderBy(v => v.Titulo))
                sb.AppendLine($"- [{video.Titulo}]({video.Url}) — transcripción guardada en el sistema");
        }

        // --- Flashcards (Fase 3, PRD §9): sintaxis "pregunta :: respuesta"
        // compatible con el plugin Spaced Repetition de Obsidian. El ^marker
        // (8 hex del GUID de la tarjeta) es el ancla que permite reimportar
        // sin perder el progreso de repaso.
        if (nota.Cards.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine("#flashcards");
            foreach (var card in nota.Cards.OrderBy(c => c.CreatedAt))
                sb.AppendLine($"{card.Pregunta} :: {AplanarRespuesta(card.Respuesta)} ^{card.Marker}");
        }

        return sb.ToString();
    }

    // El formato del plugin es UNA línea por tarjeta: los saltos de línea de
    // la respuesta se aplanan a espacios al exportar.
    private static string AplanarRespuesta(string respuesta) =>
        respuesta.ReplaceLineEndings(" ").Trim();

    /// <summary>
    /// Nombre de archivo sugerido: el título saneado + .md (un archivo por
    /// nota = notas atómicas estilo Zettelkasten, decisión §12.4 del PRD).
    /// </summary>
    public static string NombreArchivo(Note nota)
    {
        var invalidos = Path.GetInvalidFileNameChars();
        var limpio = new string(nota.Titulo.Select(c => invalidos.Contains(c) ? '-' : c).ToArray()).Trim();
        return $"{limpio}.md";
    }

    // Dentro de comillas dobles YAML, las comillas del texto se duplican.
    private static string EscaparYaml(string texto) => texto.Replace("\"", "\\\"");
}
