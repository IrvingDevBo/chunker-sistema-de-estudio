namespace Chunker.Application.Services;

/// <summary>
/// Textos que Chunker arma para la IA externa (change study-core-ai-tutor-loop-and-pause, D5).
///
/// POR QUÉ viven en el backend: son funciones puras y se prueban como tales, igual que
/// <see cref="RoundEvaluationPrompt"/>. Así el marcador y el formato salen de una sola fuente y el
/// frontend solo copia el texto.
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
}
