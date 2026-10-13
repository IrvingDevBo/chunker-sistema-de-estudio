using System.Text.RegularExpressions;

namespace Chunker.Application.Services;

/// <summary>Resultado del parseo de un .md de Obsidian (lo que la app entiende).</summary>
public record ParsedCard(string? Marker, string Question, string Answer);

/// <summary>
/// Resultado del parseo de una nota. <c>Id</c> es null si la clave <c>id</c>
/// falta o es inválida; <c>IdInvalido</c> distingue esos dos casos.
/// CONCEPTO: flag explícito en lugar de exception. El parser es una función
/// pura (texto → estructura): reportar el problema como dato permite que el
/// import decida qué hacer (rechazar, avisar) sin que el parser lance errores.
/// Sin este flag, "id ausente" y "id corrupto" serían indistinguibles (ambos Id null).
/// </summary>
public record ParsedNote(
    Guid? Id,
    string? Title,
    List<string> Tags,
    string Body,
    string? Metaphor,
    List<ParsedCard> Cards,
    bool IdInvalido);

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
    [GeneratedRegex(@"^(?<question>.+?)\s*::\s*(?<answer>.+?)(?:\s*\^(?<marker>[0-9a-fA-F]{8}))?\s*$")]
    private static partial Regex FlashcardRegex();

    public static ParsedNote Parse(string content)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n');
        int i = 0;

        // ---------- 1) Frontmatter YAML ----------
        Guid? id = null;
        // CONCEPTO: flag de validación. Se activa solo si la clave `id` APARECE
        // pero no es un GUID (incluido el valor vacío). Clave ausente -> false.
        // POR QUÉ: un id corrupto no debe confundirse con "nota sin id"; el
        // import necesita saber la diferencia para no crear duplicados en silencio.
        bool idInvalido = false;
        string? titleFm = null;
        var tags = new List<string>();

        if (lines.Length > 0 && lines[0].Trim() == "---")
        {
            i = 1;
            for (; i < lines.Length && lines[i].Trim() != "---"; i++)
            {
                var line = lines[i];
                var sep = line.IndexOf(':');
                if (sep < 0) continue;
                var key = line[..sep].Trim().ToLowerInvariant();
                var value = line[(sep + 1)..].Trim();

                switch (key)
                {
                    case "id":
                        // Parseo tolerante: TryParse no lanza excepción. Si falla
                        // (valor no-GUID o vacío), Id queda null y se marca el flag,
                        // en vez de dejar caer la clave en ningún case (silencio).
                        if (Guid.TryParse(value, out var g))
                            id = g;
                        else
                            idInvalido = true;
                        break;
                    case "titulo":
                        titleFm = value.Trim('"').Replace("\\\"", "\"");
                        break;
                    case "tags":
                        // formato: [a, b, c]
                        tags = value.Trim('[', ']')
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(t => t.ToLowerInvariant())
                            .ToList();
                        break;
                }
            }
            i++; // saltar el "---" de cierre
        }

        // ---------- 2) Cuerpo, metáfora y secciones ----------
        string? titleH1 = null;
        string? metaphor = null;
        var body = new List<string>();
        var cards = new List<ParsedCard>();
        bool inFlashcards = false;
        bool inOtherSection = false;

        for (; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();

            if (trimmed.StartsWith("# ") && titleH1 is null)
            {
                titleH1 = trimmed[2..].Trim();
                continue;
            }
            if (trimmed == "#flashcards")
            {
                inFlashcards = true;
                inOtherSection = false;
                continue;
            }
            // Secciones que el exportador escribe después del cuerpo: al
            // encontrarlas, el cuerpo terminó (no se reimportan desde el .md).
            if (trimmed.StartsWith("## Conecta con") || trimmed.StartsWith("## Referencia de video"))
            {
                inOtherSection = true;
                continue;
            }
            if (trimmed == "---") // separador antes de #flashcards
                continue;

            if (inFlashcards)
            {
                var m = FlashcardRegex().Match(trimmed);
                if (m.Success)
                {
                    cards.Add(new ParsedCard(
                        m.Groups["marker"].Success ? m.Groups["marker"].Value.ToLowerInvariant() : null,
                        m.Groups["question"].Value.Trim(),
                        m.Groups["answer"].Value.Trim()));
                }
                continue;
            }

            if (inOtherSection)
                continue;

            if (trimmed.StartsWith("**Metáfora:**"))
            {
                metaphor = trimmed["**Metáfora:**".Length..].Trim();
                continue;
            }

            body.Add(line);
        }

        return new ParsedNote(
            id,
            titleFm ?? titleH1,
            tags,
            string.Join("\n", body).Trim(),
            metaphor,
            cards,
            idInvalido);
    }
}
