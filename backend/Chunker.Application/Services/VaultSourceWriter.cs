using System.Globalization;
using System.Text;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>
/// CONCEPTO: FUNCIÓN PURA de exportación al Second Brain. Genera el artefacto <c>type: source</c>
/// a partir de una Note YA CARGADA: sin BD, sin disco, sin estado. Misma entrada → misma salida
/// (determinismo), y por eso es una clase estática, igual que <see cref="NoteMarkdownExporter"/>.
///
/// Fuente de verdad del formato: CONTRATO-SECOND-BRAIN.md, Parte 1 (sección 1.1 recalled-chunk).
///
/// POR QUÉ NO reusa <see cref="NoteMarkdownExporter"/>: ese exportador emite <c>#flashcards</c>,
/// <c>pregunta :: respuesta ^marker</c> y wikilinks <c>[[...]]</c>. Las tres cosas están PROHIBIDAS
/// por las reglas inviolables 2 y 4 del contrato (texto inerte). Solo se toma su FORMA (clase
/// estática, StringBuilder, frontmatter primero), no su contenido.
///
/// POR QUÉ el texto es determinista: el hash de exportación (VaultExport.ExportHash) compara lo
/// emitido. Si el orden de las colecciones de EF variara entre corridas, el hash cambiaría sin
/// que cambie el contenido y la exportación reescribiría archivos para nada.
/// </summary>
public static class VaultSourceWriter
{
    // Encabezados de sección copiados del contrato (texto exacto: el Second Brain los lee tal cual).
    private const string MetaphorHeading = "## Metaphor (from Chunker — archive only)";
    private const string QaHeading = "## Q&A (generated in Chunker — archive only, do not review here)";

    public static string Generate(Note note)
    {
        var sb = new StringBuilder();

        // CONCEPTO: ramificación por clase. POR QUÉ una sola clase con rama y no dos: ambas
        // comparten casi todo el frontmatter; duplicarlo sería mantener dos copias del mismo contrato.
        if (note.IsReference)
            return GenerateReference(sb, note);

        // --- Frontmatter: "propiedades" que el vault lee para identificar y rutear el artefacto.
        WriteFrontmatter(sb, note, sourceKind: "recalled-chunk", includeChunkerLinks: true);

        sb.Append("# ").Append(note.Title).Append('\n');

        // --- Content: el cuerpo dictado de memoria, texto plano. Siempre presente.
        WriteSection(sb, "## Content", note.Body.ReplaceLineEndings("\n").TrimEnd());

        // --- Metaphor: solo si la nota tiene una. Sin dato, sin sección (nada de secciones vacías).
        if (!string.IsNullOrWhiteSpace(note.Metaphor))
            WriteSection(sb, MetaphorHeading, note.Metaphor.ReplaceLineEndings("\n").Trim());

        // --- Q&A: lista de DATOS inertes (id completo + Q + A). El id completo de la tarjeta es
        // su identidad estable en el vault; ordenado por Id para que la salida sea determinista.
        var cards = note.Cards.OrderBy(c => c.Id).ToList();
        if (cards.Count > 0)
        {
            sb.Append('\n').Append(QaHeading).Append('\n');
            foreach (var card in cards)
            {
                sb.Append("- id: chunker-").Append(card.Id).Append('\n');
                sb.Append("  Q: ").Append(Flatten(card.Question)).Append('\n');
                sb.Append("  A: ").Append(Flatten(card.Answer)).Append('\n');
            }
        }

        return sb.ToString();
    }

    // Caracteres prohibidos en nombres de archivo del vault (contrato 1.1 y 1.5).
    private const string ProhibitedFileNameChars = "/\\:*?\"<>|";

    /// <summary>
    /// Nombre del archivo depositado: título saneado + sufijo de clase, <c>(source)</c> para
    /// recalled-chunk o <c>(reference)</c> para reference. Ejemplo: "Hooks de React (source).md".
    /// POR QUÉ el sufijo: el vault distingue las clases por el nombre además de por el frontmatter,
    /// y dos notas con el mismo título pero distinta clase no deben colisionar en la carpeta.
    /// </summary>
    public static string FileName(Note note)
    {
        // Cada carácter prohibido pasa a "-" (misma convención que NoteMarkdownExporter).
        var clean = new string(note.Title.Select(c => ProhibitedFileNameChars.Contains(c) ? '-' : c).ToArray()).Trim();
        var suffix = note.IsReference ? "reference" : "source";
        return $"{clean} ({suffix}).md";
    }

    // Clase reference (contrato 1.5): material de consulta. CONCEPTO: NO es un recuerdo cuajado,
    // así que no lleva Q&A ni metáfora aunque la nota los tuviera. POR QUÉ: el vault sí puede
    // destilarla, y mezclar datos de estudio aquí contaminaría material que no pasó por recuerdo activo.
    private static string GenerateReference(StringBuilder sb, Note note)
    {
        WriteFrontmatter(sb, note, sourceKind: "reference", includeChunkerLinks: false);

        sb.Append("# ").Append(note.Title).Append('\n');
        WriteSection(sb, "## Content", note.Body.ReplaceLineEndings("\n").TrimEnd());

        return sb.ToString();
    }

    // Escribe el bloque "---" ... "---" en el orden del contrato. Los campos opcionales
    // (subject, topic, tags, course_url, chunker_links) se omiten si no hay dato.
    private static void WriteFrontmatter(StringBuilder sb, Note note, string sourceKind, bool includeChunkerLinks)
    {
        var subject = note.Topic?.Subject;

        sb.Append("---\n");
        sb.Append("type: source\n");
        sb.Append("origin: chunker\n");
        sb.Append("origin_id: chunker-").Append(note.Id).Append('\n');
        sb.Append("source_kind: ").Append(sourceKind).Append('\n');

        if (subject is not null && !string.IsNullOrWhiteSpace(subject.Name))
            sb.Append("subject: ").Append(Quote(subject.Name)).Append('\n');

        if (note.Topic is not null && !string.IsNullOrWhiteSpace(note.Topic.Name))
            sb.Append("topic: ").Append(Quote(note.Topic.Name)).Append('\n');

        // CONCEPTO: filtro en la frontera de exportación (guarda de seguridad del vault).
        // QUÉ: se omite el tag "flashcards" (sin distinguir mayúsculas) antes de emitir la línea tags:.
        // POR QUÉ: "flashcards" es el único tag que activa el motor de repaso del vault; si saliera
        // en el frontmatter, la nota se convertiría en tarjetas no deseadas. Se filtra aquí y no al
        // crear tags porque la restricción es sobre lo que se deposita en el vault: dentro de
        // Chunker el tag es inofensivo y el usuario puede seguir etiquetando libremente.
        // StringComparison.OrdinalIgnoreCase: comparación ordinal (sin sorpresas culturales) e
        // insensible a mayúsculas, para que "Flashcards" o "FLASHCARDS" tampoco se filtren.
        // TrimStart('#'): el usuario puede escribir "#flashcards" con almohadilla. NoteService solo
        // hace Trim() y ToLowerInvariant() sobre los tags guardados, así que el '#' inicial llega
        // intacto hasta aquí. Se ignora al comparar (no al guardar) para no tocar la normalización
        // de tags dentro de Chunker, y así el vault nunca recibe "#flashcards" en el frontmatter.
        // Tags ordenados (ordinal) para que la lista no dependa del orden de carga de EF.
        var tags = note.Tags
            .Select(t => t.Name)
            .Where(name => !string.Equals(name.TrimStart('#'), "flashcards", StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t, StringComparer.Ordinal)
            .ToList();
        if (tags.Count > 0)
            sb.Append("tags: [").Append(string.Join(", ", tags.Select(Quote))).Append("]\n");

        // course_url: POR QUÉ solo si hay dato: un valor vacío sería ruido que el vault interpretaría.
        if (subject is not null && !string.IsNullOrWhiteSpace(subject.CourseUrl))
            sb.Append("course_url: ").Append(Quote(subject.CourseUrl)).Append('\n');

        sb.Append("date: ").Append(note.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\n');
        sb.Append("lang: und\n");
        sb.Append("status: undistilled\n");

        // chunker_links: SOLO ids (nunca [[ ]]), ordenados por Guid para ser deterministas.
        // Opcional: si la nota no enlaza con nada, la línea no aparece.
        // Solo recalled-chunk lo lleva: el contrato (1.5) no lo define para reference.
        var linkIds = includeChunkerLinks
            ? note.OutgoingLinks.Select(l => l.ToNoteId).OrderBy(id => id).ToList()
            : new List<Guid>();
        if (linkIds.Count > 0)
            sb.Append("chunker_links: [").Append(string.Join(", ", linkIds.Select(id => $"chunker-{id}"))).Append("]\n");

        sb.Append("---\n");
    }

    // Una sección = línea en blanco + encabezado + contenido. El contrato separa secciones con
    // una línea vacía.
    private static void WriteSection(StringBuilder sb, string heading, string content)
    {
        sb.Append('\n').Append(heading).Append('\n');
        sb.Append(content).Append('\n');
    }

    // CONCEPTO: "aplanar" el texto para que cada dato ocupe UNA línea dentro de la lista inerte.
    // POR QUÉ: un salto de línea en la respuesta rompería el bloque id/Q/A de la tarjeta.
    private static string Flatten(string text) => text.ReplaceLineEndings(" ").Trim();

    // CONCEPTO: cadena YAML entre comillas dobles, con escape de \ y ".
    // POR QUÉ: un nombre con ":" o "#" rompería el frontmatter sin comillas; entre comillas el
    // valor siempre se lee como texto literal.
    private static string Quote(string value) =>
        "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
