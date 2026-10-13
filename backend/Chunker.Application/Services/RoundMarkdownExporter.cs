using System.Text;
using Chunker.Application.DTOs.Rounds;

namespace Chunker.Application.Services;

/// <summary>
/// FUNCIÓN PURA que genera el markdown de una ronda para pedirle a Claude una
/// evaluación externa (Fase 6.3). Misma familia que <see cref="NoteMarkdownExporter"/>:
/// sin I/O, misma entrada → misma salida. El formato se genera en el BACKEND
/// (una sola fuente de verdad del formato, coherente con la exportación de notas).
///
/// FUNDAMENTO PEDAGÓGICO: el sistema NO juzga mis respuestas (eso sería una nota
/// automática subjetiva). Exporta el intento y deja el juicio a Claude, que
/// compara cada respuesta con la oficial. El feedback debe llegar cerca del
/// intento de recuerdo: por eso al cerrar la ronda la UI empuja a copiar YA.
/// </summary>
public static class RoundMarkdownExporter
{
    /// <summary>Instrucción fija para el evaluador, al final del markdown.</summary>
    private const string InstruccionEvaluador =
        "Evalúa CADA respuesta comparándola con la oficial: qué está bien, qué falta, " +
        "qué está mal, y una nota de 1–5. Al final entrega: (a) el conteo total " +
        "'X bien / Y a corregir', (b) la lista de preguntas que debería reescribir con " +
        "una versión sugerida más clara, y (c) para los temas donde casi todo estuvo bien, " +
        "3–5 preguntas NUEVAS más difíciles o con variantes, en el formato " +
        "`pregunta --- respuesta ===` listo para pegar en el sistema.";

    /// <summary>
    /// Genera el markdown de la ronda. Con <paramref name="conPrompt"/> el
    /// contenido viene precedido por el prompt de evaluación (Fase 11.4), de
    /// modo que UN solo pegado lleve instrucciones + ronda.
    /// </summary>
    public static RoundMarkdownDto Generate(RoundDetailDto ronda, bool conPrompt)
    {
        var basico = Generate(ronda);
        if (!conPrompt) return basico;

        var prompt = RoundEvaluationPrompt.Compose(ronda.Topics);
        return basico with { Content = prompt + Environment.NewLine + basico.Content };
    }

    public static RoundMarkdownDto Generate(RoundDetailDto ronda)
    {
        var sb = new StringBuilder();

        // --- Cabecera de la ronda.
        sb.AppendLine($"# Ronda de práctica — {ronda.Date:yyyy-MM-dd}");
        sb.AppendLine();
        sb.AppendLine($"- **Temas:** {string.Join(", ", ronda.Topics)}");
        sb.AppendLine($"- **Modo:** {ronda.Mode}");
        sb.AppendLine($"- **Preguntas:** {ronda.Items.Count}");

        // Auto-marcado, solo si lo hubo (es opcional).
        var conMarca = ronda.Items.Where(i => i.Result is not null).ToList();
        if (conMarca.Count > 0)
        {
            var saque = conMarca.Count(i => i.Result == "Saque");
            sb.AppendLine($"- **Mi auto-marcado:** {saque} la saqué / {conMarca.Count - saque} la fallé");
        }
        sb.AppendLine();

        // --- Una sección por pregunta (solo las respondidas tienen sentido evaluar).
        var numero = 0;
        foreach (var item in ronda.Items.OrderBy(i => i.Order))
        {
            numero++;
            // Fase 11.4: el marker va en la cabecera para que el evaluador pueda
            // decir "corrige ^a3f9c201" en vez de citar la pregunta entera. Con
            // 30 preguntas parecidas de un mismo banco, citar es ambiguo.
            var marker = item.Marker is null ? "" : $" `^{item.Marker}`";
            sb.AppendLine($"## Pregunta {numero} — [{item.TopicName}]{marker}");
            sb.AppendLine(item.Question);
            sb.AppendLine();
            sb.AppendLine("**Respuesta oficial:**");
            sb.AppendLine(item.Answer);
            sb.AppendLine();
            sb.AppendLine("**Mi respuesta:**");
            sb.AppendLine(string.IsNullOrWhiteSpace(item.MyAnswer) ? "_(sin responder)_" : item.MyAnswer);
            sb.AppendLine();

            // Fase 11.2: las marcas SOLO se escriben cuando existen. Una respuesta
            // sin marcar exporta exactamente igual que antes de esta fase.
            if (item.QuestionFlagged)
                sb.AppendLine("⚠️ Pregunta marcada como problemática por el usuario");
            if (item.MetaphorFlagged)
                sb.AppendLine("⚠️ Metáfora marcada como problemática por el usuario");
            if (!string.IsNullOrWhiteSpace(item.Remark))
                sb.AppendLine($"📌 Observación: {item.Remark}");
            if (item.QuestionFlagged || item.MetaphorFlagged || !string.IsNullOrWhiteSpace(item.Remark))
                sb.AppendLine();
        }

        // --- Bloque de instrucción para el evaluador.
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("**Instrucciones para el evaluador:**");
        sb.AppendLine(InstruccionEvaluador);

        var archivo = $"ronda-{ronda.Date:yyyy-MM-dd}-{ronda.Id.ToString("N")[..8]}.md";
        return new RoundMarkdownDto(archivo, sb.ToString());
    }
}
