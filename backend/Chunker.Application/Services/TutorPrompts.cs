using System.Text;

namespace Chunker.Application.Services;

/// <summary>Una tarjeta para el prompt: su marcador (8 hex del Id) + su contenido.</summary>
public record TutorCard(string Marker, string Question, string Answer, string? Metaphor);

/// <summary>
/// Textos que Chunker arma para la IA externa (change study-core-ai-tutor-loop-and-pause, D5).
///
/// POR QUÉ viven en el backend: son funciones puras y se prueban como tales, igual que
/// <see cref="RoundEvaluationPrompt"/>. Así el marcador y el formato salen de una sola fuente y el
/// frontend solo copia el texto. La IA actúa como TUTOR, no como autora: valida, explica y pide
/// reformular, pero las preguntas y respuestas siguen siendo del usuario.
/// </summary>
public static class TutorPrompts
{
    /// <summary>
    /// Une los Recursos en un Markdown con una sección <c>## título</c> por nota, en el orden recibido.
    /// El Recurso va TAL CUAL: no se recorta ni se divide (spec note-resource).
    /// </summary>
    public static string RecursosMarkdown(IEnumerable<(string Titulo, string Recurso)> notas)
    {
        var secciones = notas.Select(n => $"## {n.Titulo}\n\n{n.Recurso}");
        return string.Join("\n\n", secciones);
    }

    /// <summary>
    /// Prompt de "Revisar con IA" desde una NOTA (spec ai-tutor-review): el Recurso de la nota, sus
    /// tarjetas con su marcador y el protocolo de tutor. Además pide sugerir las preguntas que faltan,
    /// de una en una, preguntando "¿estás de acuerdo?".
    /// </summary>
    public static string NoteReview(string noteTitle, string? resource, IReadOnlyList<TutorCard> cards)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Revisa mis tarjetas como tutor");
        sb.AppendLine();
        AppendTutorProtocol(sb);
        sb.AppendLine();
        sb.AppendLine("Además, **sugiéreme las preguntas que faltan** para cubrir el recurso, pero de **una en una**:");
        sb.AppendLine("propón una, pregúntame \"¿estás de acuerdo?\" y espera mi respuesta antes de seguir con la siguiente.");
        sb.AppendLine("Cierra con un resumen que yo apruebo antes de darme el texto final.");
        sb.AppendLine();
        AppendResource(sb, noteTitle, resource);
        AppendCards(sb, cards);
        AppendFormat(sb);
        return sb.ToString();
    }

    /// <summary>
    /// Prompt de "Revisar con IA" desde la PRÁCTICA, el repaso o el panel de reportadas
    /// (spec ai-tutor-review): SOLO los recursos de las notas implicadas y las tarjetas elegidas con su
    /// marcador. Pide aclarar y mejorar, partir con <c>^nueva-de</c> si hace falta, y NO pide preguntas faltantes.
    /// </summary>
    public static string SelectionReview(
        IReadOnlyList<(string Titulo, string Recurso)> recursos, IReadOnlyList<TutorCard> cards)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Revisa estas tarjetas como tutor");
        sb.AppendLine();
        AppendTutorProtocol(sb);
        sb.AppendLine();
        sb.AppendLine("Si una tarjeta mezcla dos ideas, **pártela**: deja la original y entrega la nueva con una");
        sb.AppendLine("línea `^nueva-de <marcador de la original>` al principio.");
        sb.AppendLine();
        if (recursos.Count > 0)
        {
            sb.AppendLine("## Recursos de las notas de estas tarjetas");
            sb.AppendLine();
            sb.AppendLine(RecursosMarkdown(recursos));
            sb.AppendLine();
        }
        AppendCards(sb, cards);
        AppendFormat(sb);
        return sb.ToString();
    }

    /// <summary>
    /// Prompt de CONEXIÓN entre temas elegidos (A2f, spec connection-questions). Invierte el protocolo:
    /// la IA pregunta, el usuario responde primero y afinan juntos; la tarjeta guarda la respuesta del
    /// usuario. Pide entregar <c># título</c>, <c>## Fuentes</c> y las tarjetas en el formato del importador.
    /// </summary>
    public static string ConnectionReview(string subjectName, IReadOnlyList<string> topicNames)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Preguntas de conexión");
        sb.AppendLine();
        sb.AppendLine($"En la materia **{subjectName}**, ayúdame a conectar estos temas entre sí: " +
                      $"**{string.Join("**, **", topicNames)}**.");
        sb.AppendLine();
        AppendInvertedProtocol(sb);
        AppendConnectionFormat(sb);
        return sb.ToString();
    }

    /// <summary>
    /// Prompt de BÚSQUEDA PROFUNDA de una materia (A2f): escenarios reales con fuentes externas citadas.
    /// La búsqueda la hace la IA externa. También invierte el protocolo y pide <c># título</c>,
    /// <c>## Fuentes</c> (obligatorias) y tarjetas en el formato del importador.
    /// </summary>
    public static string DeepSearchReview(string subjectName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Búsqueda profunda: escenarios reales");
        sb.AppendLine();
        sb.AppendLine($"Para la materia **{subjectName}**, busca **escenarios reales** donde estos conceptos " +
                      "se apliquen (casos, incidentes, decisiones de diseño) y **cita las fuentes externas** de cada uno.");
        sb.AppendLine();
        AppendInvertedProtocol(sb);
        AppendConnectionFormat(sb);
        return sb.ToString();
    }

    // Protocolo INVERTIDO (conexión y búsqueda profunda): la IA pregunta, el usuario responde PRIMERO.
    private static void AppendInvertedProtocol(StringBuilder sb)
    {
        sb.AppendLine("Trabaja como mi **tutor**, invirtiendo el orden habitual:");
        sb.AppendLine();
        sb.AppendLine("1. Hazme **una** pregunta a la vez y **espera mi respuesta primero** — no des tú la respuesta de entrada.");
        sb.AppendLine("2. Cuando responda, ayúdame a **afinarla** hasta que quede bien. La tarjeta guarda MI respuesta, no una tuya.");
        sb.AppendLine("3. Recién cuando la demos por buena, pasamos a la siguiente.");
        sb.AppendLine();
    }

    private static void AppendConnectionFormat(StringBuilder sb)
    {
        sb.AppendLine("## Cómo entregar el resultado");
        sb.AppendLine();
        sb.AppendLine("Al final, dame todo junto, listo para pegar en \"Actualizar preguntas\":");
        sb.AppendLine();
        sb.AppendLine("- Una línea `# título` con el nombre de esta sesión de conexión.");
        sb.AppendLine("- Una sección `## Fuentes` con las fuentes citadas (en la búsqueda profunda son OBLIGATORIAS).");
        sb.AppendLine("- Después de las fuentes, una línea `===` para separar la cabecera de las tarjetas.");
        sb.AppendLine("- Luego las tarjetas en el formato del importador: `---` separa pregunta / respuesta / metáfora,");
        sb.AppendLine("  `===` separa una tarjeta de la siguiente. Son tarjetas NUEVAS, así que no llevan `^marcador`.");
    }

    // El protocolo de tutor, compartido por los dos prompts. NO menciona "preguntas que faltan":
    // eso es exclusivo del prompt de nota.
    private static void AppendTutorProtocol(StringBuilder sb)
    {
        sb.AppendLine("Actúa como mi **tutor**, no como autor. Para cada tarjeta:");
        sb.AppendLine();
        sb.AppendLine("1. **Valida la respuesta contra el recurso** que te paso. Si está bien, sigue sin aclarar de más.");
        sb.AppendLine("2. Si está mal o incompleta, **explícame por qué** y **pídeme que la reformule**; afinamos juntos");
        sb.AppendLine("   hasta que quede bien.");
        sb.AppendLine("3. **No reescribas la respuesta por tu cuenta**: las palabras tienen que ser mías. Tú guías, yo redacto.");
    }

    private static void AppendResource(StringBuilder sb, string noteTitle, string? resource)
    {
        if (string.IsNullOrWhiteSpace(resource))
        {
            sb.AppendLine("> (Esta nota no tiene Recurso: sin fuente no puedes validar contra ella, solo revisar la forma.)");
            sb.AppendLine();
            return;
        }
        sb.AppendLine($"## Recurso de \"{noteTitle}\"");
        sb.AppendLine();
        sb.AppendLine(resource);
        sb.AppendLine();
    }

    private static void AppendCards(StringBuilder sb, IReadOnlyList<TutorCard> cards)
    {
        sb.AppendLine("## Mis tarjetas");
        sb.AppendLine();
        for (var i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (i > 0) sb.AppendLine("===");
            sb.AppendLine($"^{c.Marker}");
            sb.AppendLine(c.Question);
            sb.AppendLine("---");
            sb.AppendLine(c.Answer);
            if (!string.IsNullOrWhiteSpace(c.Metaphor))
            {
                sb.AppendLine("---");
                sb.AppendLine(c.Metaphor);
            }
        }
        sb.AppendLine();
    }

    private static void AppendFormat(StringBuilder sb)
    {
        sb.AppendLine("## Cómo entregar el resultado");
        sb.AppendLine();
        sb.AppendLine("Dame las tarjetas finales en texto plano, listas para pegar en \"Actualizar preguntas\":");
        sb.AppendLine();
        sb.AppendLine("- Cada tarjeta empieza con su línea de marcador: `^marcador` para una que ya existe,");
        sb.AppendLine("  `^nueva-de marcador` para una nueva que sale de partir otra, o SIN línea de marcador si es");
        sb.AppendLine("  del todo nueva.");
        sb.AppendLine("- Dentro de la tarjeta, `---` separa pregunta / respuesta / metáfora (la metáfora es opcional).");
        sb.AppendLine("- `===` separa una tarjeta de la siguiente.");
        sb.AppendLine("- Conserva el `^marcador` EXACTO de cada tarjeta que te di; es como sé a cuál corresponde.");
    }
}
