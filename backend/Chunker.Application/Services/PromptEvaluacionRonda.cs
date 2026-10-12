using System.Text;

namespace Chunker.Application.Services;

/// <summary>
/// El prompt con el que se pide la evaluación externa de una ronda (Fase 11.4).
///
/// POR QUÉ vive AQUÍ y no en el frontend: es la misma razón que la tabla Flowtime
/// de <see cref="CalculadoraDescanso"/> (D-51). Un texto duplicado en dos capas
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
public static class PromptEvaluacionRonda
{
    /// <summary>
    /// Arma el prompt para una ronda con los temas indicados. Devuelve texto
    /// plano listo para anteponer al markdown de la ronda.
    /// </summary>
    public static string Componer(IReadOnlyList<string> temas)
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
        sb.AppendLine("## Qué necesito de ti");
        sb.AppendLine();
        sb.AppendLine("1. **Evalúa cada respuesta MÍA** contra la oficial: qué está bien, qué falta, qué está");
        sb.AppendLine("   directamente mal, y una nota de 1 a 5. Sé exigente: prefiero enterarme aquí que en");
        sb.AppendLine("   una entrevista real. Si algo lo dije con las palabras justas pero sin entenderlo,");
        sb.AppendLine("   dímelo — que suene bien no es saberlo.");
        sb.AppendLine("2. **Conteo final**: \"X bien / Y a corregir\".");
        sb.AppendLine("3. **Preguntas que yo debería reescribir**, con una versión sugerida más clara.");
        sb.AppendLine("4. **Preguntas nuevas** (3–5) más difíciles, para los temas donde casi todo estuvo bien,");
        sb.AppendLine("   en el formato `pregunta --- respuesta ===` listo para pegar en mi sistema.");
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
