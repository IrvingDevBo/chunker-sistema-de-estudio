using System.Text.RegularExpressions;

namespace Chunker.Application.Services;

/// <summary>Resultado del parseo de un .md de Obsidian (lo que la app entiende).</summary>
public record ParsedCard(string? Marker, string Pregunta, string Respuesta);

public record ParsedNote(
    Guid? Id,
    string? Titulo,
    List<string> Tags,
    string Cuerpo,
    string? Metafora,
    List<ParsedCard> Cards);

/// <summary>
/// CONCEPTO: Parser del round-trip (PRD §5.9) — la operación INVERSA de
/// NoteMarkdownExporter. Función pura: texto → estructura, sin tocar BD.
///
/// Lee el formato del PRD §9:
///  - frontmatter YAML entre "---" (solo las claves que la app escribió:
///    id, titulo, tags). No es un parser YAML general: es deliberadamente
///    mínimo para el formato propio (robusto ante lo que Obsidian agregue).
///  - cuerpo = todo entre el "# Título" y la primera sección especial
///    (## Conecta con / ## Referencia de video / #flashcards / ---).
///  - "**Metáfora:** ..." se extrae del cuerpo a su campo.
///  - flashcards: líneas "pregunta :: respuesta ^marker" (el ^marker es
///    opcional: sin él, la tarjeta es NUEVA).
/// Los wikilinks de "Conecta con" NO se reimportan (decisión de alcance:
/// los enlaces se administran en la app; ver CONCEPTOS.md).
/// </summary>
public static partial class MarkdownParser
{
    [GeneratedRegex(@"^(?<pregunta>.+?)\s*::\s*(?<respuesta>.+?)(?:\s*\^(?<marker>[0-9a-fA-F]{8}))?\s*$")]
    private static partial Regex FlashcardRegex();

    public static ParsedNote Parse(string contenido)
    {
        var lineas = contenido.Replace("\r\n", "\n").Split('\n');
        int i = 0;

        // ---------- 1) Frontmatter YAML ----------
        Guid? id = null;
        string? tituloFm = null;
        var tags = new List<string>();

        if (lineas.Length > 0 && lineas[0].Trim() == "---")
        {
            i = 1;
            for (; i < lineas.Length && lineas[i].Trim() != "---"; i++)
            {
                var linea = lineas[i];
                var sep = linea.IndexOf(':');
                if (sep < 0) continue;
                var clave = linea[..sep].Trim().ToLowerInvariant();
                var valor = linea[(sep + 1)..].Trim();

                switch (clave)
                {
                    case "id" when Guid.TryParse(valor, out var g):
                        id = g;
                        break;
                    case "titulo":
                        tituloFm = valor.Trim('"').Replace("\\\"", "\"");
                        break;
                    case "tags":
                        // formato: [a, b, c]
                        tags = valor.Trim('[', ']')
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(t => t.ToLowerInvariant())
                            .ToList();
                        break;
                }
            }
            i++; // saltar el "---" de cierre
        }

        // ---------- 2) Cuerpo, metáfora y secciones ----------
        string? tituloH1 = null;
        string? metafora = null;
        var cuerpo = new List<string>();
        var cards = new List<ParsedCard>();
        bool enFlashcards = false;
        bool enOtraSeccion = false;

        for (; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var recortada = linea.Trim();

            if (recortada.StartsWith("# ") && tituloH1 is null)
            {
                tituloH1 = recortada[2..].Trim();
                continue;
            }
            if (recortada == "#flashcards")
            {
                enFlashcards = true;
                enOtraSeccion = false;
                continue;
            }
            // Secciones que el exportador escribe después del cuerpo: al
            // encontrarlas, el cuerpo terminó (no se reimportan desde el .md).
            if (recortada.StartsWith("## Conecta con") || recortada.StartsWith("## Referencia de video"))
            {
                enOtraSeccion = true;
                continue;
            }
            if (recortada == "---") // separador antes de #flashcards
                continue;

            if (enFlashcards)
            {
                var m = FlashcardRegex().Match(recortada);
                if (m.Success)
                {
                    cards.Add(new ParsedCard(
                        m.Groups["marker"].Success ? m.Groups["marker"].Value.ToLowerInvariant() : null,
                        m.Groups["pregunta"].Value.Trim(),
                        m.Groups["respuesta"].Value.Trim()));
                }
                continue;
            }

            if (enOtraSeccion)
                continue;

            if (recortada.StartsWith("**Metáfora:**"))
            {
                metafora = recortada["**Metáfora:**".Length..].Trim();
                continue;
            }

            cuerpo.Add(linea);
        }

        return new ParsedNote(
            id,
            tituloFm ?? tituloH1,
            tags,
            string.Join("\n", cuerpo).Trim(),
            metafora,
            cards);
    }
}
