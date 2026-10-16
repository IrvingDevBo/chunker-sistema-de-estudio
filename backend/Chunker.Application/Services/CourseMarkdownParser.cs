using System.Globalization;

namespace Chunker.Application.Services;

/// <summary>
/// Una nota dentro de un curso jerárquico: título, cuerpo (en palabras del
/// estudiante), metáfora opcional y tarjetas.
/// CONCEPTO: reutiliza <see cref="ParsedCard"/> (el mismo record del round-trip),
/// pero por esta vía el Marker SIEMPRE es null: las tarjetas son contenido NUEVO,
/// no se reconcilian por ^marker.
/// POR QUÉ: un solo tipo de tarjeta mantiene coherente lo que luego crea el servicio.
/// </summary>
public record ParsedCourseNote(
    string Title,
    string Body,
    string? Metaphor,
    List<ParsedCard> Cards);

/// <summary>Un tema del curso: un nombre y sus notas, en el orden del archivo.</summary>
public record ParsedTopic(
    string Name,
    List<ParsedCourseNote> Notes);

/// <summary>
/// Resultado del parseo de un .md de curso completo (materia → temas → notas →
/// tarjetas).
/// CONCEPTO (anti-excepción): el motivo de rechazo del frontmatter se expone
/// como DATO en <c>RejectionReason</c> (patrón del flag IdInvalido de ParsedNote),
/// no como excepción. <c>IsValid</c> es azúcar sobre "no hay motivo".
/// POR QUÉ: el servicio de carga (grupo 3) decide qué hacer con el rechazo y lo
/// muestra en la UI; el parser no lanza, no escribe, no conoce la BD.
/// </summary>
public record ParsedCourse(
    string? Subject,
    string? Type,
    DateOnly? StudyDate,
    List<string> Tags,
    List<ParsedTopic> Topics,
    string? RejectionReason)
{
    /// <summary>true si el frontmatter obligatorio es válido (no hay motivo de rechazo).</summary>
    public bool IsValid => RejectionReason is null;
}

/// <summary>
/// CONCEPTO: Parser del formato de CARGA EN BLOQUE de un curso (FORMATO-CARGA-IA.md),
/// distinto del round-trip de una nota (<see cref="MarkdownParser"/>). Es otra
/// gramática: frontmatter de materia + N temas (## Tema:) + N notas (### Nota:) +
/// flashcards. Función pura: texto → <see cref="ParsedCourse"/>, sin tocar BD.
/// POR QUÉ parser aparte (design D1): mezclar ambos contratos en una sola función
/// arriesgaría el round-trip sin beneficio; cada parser queda simple y testeable.
///
/// DETERMINISMO: recibe <paramref name="today"/> como parámetro (igual que
/// Sm2Scheduler recibe la fecha ancla ya resuelta): la comprobación de "fecha de
/// estudio en el futuro" NO lee DateTime.Today escondido, para que sea reproducible.
/// </summary>
public static class CourseMarkdownParser
{
    public static ParsedCourse Parse(string content, DateOnly today)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n');
        int i = 0;

        // ---------- 1) Frontmatter de materia ----------
        // Parser YAML mínimo para el formato propio (como el round-trip): solo las
        // claves conocidas; cualquier otra línea se ignora. No es YAML general.
        string? subject = null;
        string? type = null;
        // `fechaRaw` guarda el texto crudo de fecha-estudio (null = clave ausente),
        // para distinguir "falta" de "mal formada" al armar el motivo de rechazo.
        string? fechaRaw = null;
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
                // Quita comentarios inline (FORMATO-CARGA-IA.md los usa tras '#').
                var hash = value.IndexOf('#');
                if (hash >= 0) value = value[..hash].Trim();

                switch (key)
                {
                    case "materia":
                        subject = value.Length > 0 ? value : null;
                        break;
                    case "tipo":
                        type = value.Length > 0 ? value : null;
                        break;
                    case "fecha-estudio":
                        fechaRaw = value.Length > 0 ? value : null;
                        break;
                    case "tags":
                        // formato [a, b, c], normalizado a minúscula como el round-trip.
                        tags = value.Trim('[', ']')
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(t => t.ToLowerInvariant())
                            .ToList();
                        break;
                }
            }
            i++; // saltar el "---" de cierre
        }

        // ---------- 2) Temas, notas, metáfora y tarjetas ----------
        // Máquina de estados línea por línea (mismo estilo que MarkdownParser):
        // el tema/nota "actual" acumula hasta que aparece el siguiente encabezado.
        var topics = new List<ParsedTopic>();
        ParsedTopic? currentTopic = null;
        string? noteTitle = null;
        string? noteMetaphor = null;
        var noteBody = new List<string>();
        var noteCards = new List<ParsedCard>();
        bool inFlashcards = false;

        // Cierra la nota en curso (si hay) y la agrega al tema actual.
        void FlushNote()
        {
            if (noteTitle is null) return;
            currentTopic?.Notes.Add(new ParsedCourseNote(
                noteTitle,
                string.Join("\n", noteBody).Trim(),
                noteMetaphor,
                noteCards));
            noteTitle = null;
            noteMetaphor = null;
            noteBody = new List<string>();
            noteCards = new List<ParsedCard>();
            inFlashcards = false;
        }

        for (; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();

            if (trimmed.StartsWith("## Tema:"))
            {
                FlushNote();
                currentTopic = new ParsedTopic(trimmed["## Tema:".Length..].Trim(), new List<ParsedCourseNote>());
                topics.Add(currentTopic);
                continue;
            }
            if (trimmed.StartsWith("### Nota:"))
            {
                FlushNote();
                noteTitle = trimmed["### Nota:".Length..].Trim();
                continue;
            }
            if (trimmed == "#flashcards")
            {
                inFlashcards = true;
                continue;
            }

            if (inFlashcards)
            {
                // Tarjeta "pregunta :: respuesta" (misma convención que el round-trip),
                // pero SIN esperar ^marker: todo lo que sigue a "::" es la respuesta.
                var idx = trimmed.IndexOf("::", StringComparison.Ordinal);
                if (idx >= 0)
                {
                    var question = trimmed[..idx].Trim();
                    var answer = trimmed[(idx + 2)..].Trim();
                    if (question.Length > 0)
                        noteCards.Add(new ParsedCard(null, question, answer));
                }
                continue;
            }

            if (trimmed.StartsWith("**Metáfora:**"))
            {
                noteMetaphor = trimmed["**Metáfora:**".Length..].Trim();
                continue;
            }

            // Líneas de cuerpo: solo cuentan dentro de una nota.
            if (noteTitle is not null)
                noteBody.Add(line);
        }
        FlushNote();

        // ---------- 3) Validación del frontmatter obligatorio ----------
        // Se valida DESPUÉS de parsear (siempre devolvemos la estructura leída), y
        // el primer problema encontrado se reporta como RejectionReason.
        var reason = Validate(subject, type, fechaRaw, today, out var studyDate);

        return new ParsedCourse(subject, type, studyDate, tags, topics, reason);
    }

    /// <summary>
    /// Valida los campos obligatorios y resuelve <paramref name="studyDate"/>.
    /// Devuelve el motivo de rechazo (español, para la UI) o null si es válido.
    /// </summary>
    private static string? Validate(string? subject, string? type, string? fechaRaw, DateOnly today, out DateOnly? studyDate)
    {
        studyDate = null;

        if (string.IsNullOrWhiteSpace(subject))
            return "Falta el campo obligatorio 'materia'.";
        if (string.IsNullOrWhiteSpace(type))
            return "Falta el campo obligatorio 'tipo'.";

        bool esEstudio = string.Equals(type, "Estudio", StringComparison.OrdinalIgnoreCase);
        bool esTrabajo = string.Equals(type, "Trabajo", StringComparison.OrdinalIgnoreCase);
        if (!esEstudio && !esTrabajo)
            return $"El campo 'tipo' debe ser 'Estudio' o 'Trabajo' (se recibió '{type}').";

        // Solo Estudio exige fecha-estudio: Trabajo no genera repasos, así que no la pide.
        if (esEstudio)
        {
            if (fechaRaw is null)
                return "En una materia de Estudio, 'fecha-estudio' es obligatoria (formato YYYY-MM-DD).";

            // Formato EXACTO yyyy-MM-dd (TryParseExact no lanza; rechaza como dato).
            if (!DateOnly.TryParseExact(fechaRaw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return $"'fecha-estudio' no es una fecha válida en formato YYYY-MM-DD (se recibió '{fechaRaw}').";

            // Anti-retrodatado-del-futuro: no tiene sentido anclar un repaso a una
            // fecha que todavía no ocurrió. Compara contra `today` (parámetro).
            if (parsed > today)
                return $"'fecha-estudio' no puede estar en el futuro: no se puede retrodatar desde el futuro ({fechaRaw}).";

            studyDate = parsed;
        }

        return null;
    }
}
