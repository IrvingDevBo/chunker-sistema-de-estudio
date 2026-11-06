using System.Text;

namespace Chunker.Application.Services;

/// <summary>
/// El prompt con el que se pide la evaluación externa de una ronda (Fase 11.4).
///
/// POR QUÉ vive AQUÍ y no en el frontend: es la misma razón que la tabla Flowtime
/// de <see cref="BreakCalculator"/> (D-51). Un texto duplicado en dos capas
/// se desincroniza: se corrige en una y la otra sigue pidiendo lo viejo. Aquí
/// existe UNA vez, el front lo consume por API y no lo conoce.
///
/// POR QUÉ no es editable desde la app: un texto que se puede toquetear se
/// toquetea — y ajustar el prompt se siente productivo sin serlo. La práctica es
/// responder las preguntas, no afinar las instrucciones.
///
/// Lo que el sistema SABE (materia y temas de la ronda) se rellena solo; lo que
/// no puede saber queda como marcador entre corchetes, visible, para ajustarlo
/// al pegar.
/// </summary>
public static class RoundEvaluationPrompt
{
    /// <summary>
    /// Arma el prompt para una ronda con los temas indicados. Devuelve texto
    /// plano listo para anteponer al markdown de la ronda.
    /// </summary>
    public static string Compose(IReadOnlyList<string> temas)
    {
        var listaTemas = temas.Count > 0
            ? string.Join(", ", temas)
            : "[escribe aquí los temas]";

        var sb = new StringBuilder();

        sb.AppendLine("# Evalúa mi ronda de práctica");
        sb.AppendLine();
        sb.AppendLine($"Estoy practicando **{listaTemas}**, apuntando a un nivel **[ajusta: junior / semi-senior / senior]**.");
        sb.AppendLine("Abajo va una ronda completa: cada pregunta con su respuesta oficial y con la mía.");
        sb.AppendLine();
        sb.AppendLine("## Cómo quiero que trabajes (protocolo de tutor)");
        sb.AppendLine();
        sb.AppendLine("1. **Tu papel es de tutor, no de autor.** Las respuestas finales las escribo yo, con mis");
        sb.AppendLine("   palabras; tú explicas y verificas. Sé exigente: prefiero enterarme aquí que en una");
        sb.AppendLine("   entrevista real. Si algo lo dije con las palabras justas pero sin entenderlo, dímelo —");
        sb.AppendLine("   que suene bien no es saberlo.");
        sb.AppendLine("2. **Por cada respuesta MÍA**, contra la oficial: qué está bien, qué falta y qué está mal.");
        sb.AppendLine("   **No escribas la respuesta correcta completa**: dame pistas y explica el error para");
        sb.AppendLine("   que yo la reescriba.");
        sb.AppendLine("3. **Las que fallé**: pídeme que las reescriba, una por una, y verifica cada versión hasta");
        sb.AppendLine("   que esté bien. No sigas a la siguiente mientras esta no esté correcta.");
        sb.AppendLine("4. **Si una pregunta conviene partirla** en dos, dime cómo y pídeme que escriba yo las dos");
        sb.AppendLine("   respuestas.");
        sb.AppendLine("5. **Preguntas que faltan**: si ves huecos, sugiere preguntas nuevas dándome");
        sb.AppendLine("   **solo el texto de la pregunta**. La respuesta la escribo yo.");
        sb.AppendLine("6. **Si no estás segura** de que algo sea correcto, dilo explícitamente en lugar de");
        sb.AppendLine("   afirmarlo.");
        sb.AppendLine("7. **Al final**, arma el bloque para pegar en mi sistema, en el formato");
        sb.AppendLine("   `pregunta --- respuesta ===`, con el identificador `^marcador` de cada tarjeta que corregí");
        sb.AppendLine("   (o `^nueva-de` para las nuevas), usando MIS respuestas con mis palabras, sin cambiar mi");
        sb.AppendLine("   redacción.");
        sb.AppendLine();
        sb.AppendLine("## Cómo leer las marcas");
        sb.AppendLine();
        sb.AppendLine("- Cada pregunta lleva su identificador entre acentos graves, así: `^a3f9c201`.");
        sb.AppendLine("  **Cuando propongas corregir una tarjeta, cítala SIEMPRE por ese identificador**;");
        sb.AppendLine("  varias preguntas del mismo tema se parecen entre sí y citarlas por su texto es ambiguo.");
        sb.AppendLine("- `⚠️ Pregunta marcada como problemática por el usuario` — yo mismo, durante la ronda,");
        sb.AppendLine("  consideré que esa pregunta o su respuesta oficial están mal, vagas o desactualizadas.");
        sb.AppendLine("  Revísala con atención extra y propón la versión corregida.");
        sb.AppendLine("- `⚠️ Metáfora marcada como problemática por el usuario` — la analogía asociada no ayuda");
        sb.AppendLine("  o induce a error. Propón otra, o di claramente que ahí no hace falta ninguna.");
        sb.AppendLine("- `📌 Observación:` — mi nota al vuelo sobre qué le veo de malo. Tenla en cuenta.");
        sb.AppendLine();
        sb.AppendLine("Si una respuesta mía está vacía o dice \"(sin responder)\", no la penalices: no llegué a esa pregunta.");
        sb.AppendLine();
        sb.AppendLine("---");

        return sb.ToString();
    }
}
