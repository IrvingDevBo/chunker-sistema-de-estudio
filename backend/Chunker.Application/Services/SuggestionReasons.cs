namespace Chunker.Application.Services;

/// <summary>
/// Los textos del campo `motivo` del puente (Fase 10.4).
///
/// POR QUÉ VIVEN AQUÍ Y NO REPARTIDOS: son la pieza que hace que una lista de
/// candidatos se pueda decidir en tres segundos en vez de a ciegas. Al estar
/// juntos se pueden auditar y ajustar sin tocar la lógica de selección.
///
/// ⚖️ REGLA DE CONTENIDO (política del proyecto desde la Fase 6): todo esto es
/// redacción PROPIA. Se explican los mecanismos con palabras propias; no se
/// transcribe ninguna frase del curso ni de ninguna fuente.
///
/// Cada motivo dice DOS cosas: el hecho concreto (cuántas tarjetas, cuántos
/// días) y por qué eso importa. Sin el hecho es palabrería; sin el porqué es
/// una orden sin argumento.
/// </summary>
public static class SuggestionReasons
{
    public static string Review(int cards, int daysOverdue, bool illusion)
    {
        var cuantas = cards == 1 ? "1 tarjeta" : $"{cards} tarjetas";

        if (illusion)
            return $"{cuantas} de este tema salen siempre \"fácil\" y nunca fallan. " +
                   "Eso suele significar que la pregunta pide menos de lo que ya sabes: " +
                   "repasarla no mueve nada. Conviene mirarla y reescribirla más exigente.";

        if (daysOverdue <= 0)
            return $"{cuantas} vencen hoy. Repasarlas justo cuando toca es lo que mantiene " +
                   "el espaciado funcionando: el intervalo siguiente se alarga y el tema " +
                   "empieza a sostenerse solo.";

        var dias = daysOverdue == 1 ? "1 día" : $"{daysOverdue} días";
        return $"{cuantas} llevan {dias} de atraso sobre lo que tocaba. El olvido no es un " +
               "salto sino una cuesta: cuanto más tarde llega el repaso, menos queda que " +
               "recuperar y más cuesta cada tarjeta. Recuperarlas ahora todavía es barato.";
    }

    public static string MasteredReview(int cards, string topic) =>
        $"Ya tienes {topic} con varios repasos y casi todos acertados. Estas " +
        $"{(cards == 1 ? "tarjeta" : $"{cards} tarjetas")} pueden esperar sin costo: " +
        "el espaciado se encarga solo y tu tiempo rinde más en lo que aún se te resiste. " +
        "Si quieres avanzar aquí, mejor pide preguntas más difíciles que repetir estas.";

    public static string HardTopic(string topic, int? difficulty)
    {
        var marca = difficulty is int d ? $" (lo marcaste con dificultad {d}/5)" : "";
        return $"{topic} es de lo que más te cuesta{marca}. Atacarlo al principio del día " +
               "aprovecha dos cosas: llegas con la cabeza despejada, y al soltarlo después " +
               "el problema sigue asentándose en segundo plano mientras haces otra cosa. " +
               "Dejarlo para el final suele acabar en no llegar a él.";
    }

    public static string ActionItem(int count, string topic, string example)
    {
        var frase = count == 1
            ? $"Queda 1 cabo suelto en {topic}"
            : $"Quedan {count} cabos sueltos en {topic}";
        return $"{frase}, por ejemplo: \"{example}\". Los anotaste al cerrar un bloque " +
               "precisamente para no cargarlos en la cabeza; retomarlos aquí es lo que " +
               "evita que el próximo bloque empiece reconstruyendo dónde te quedaste.";
    }

    public static string UnusedEstimate(string topic, int remainingMin, int estimatedMin, int actualMin)
    {
        var restante = remainingMin >= 60 ? $"{remainingMin / 60} h {remainingMin % 60} min" : $"{remainingMin} min";
        return $"Estimaste {estimatedMin} min para {topic} y llevas {actualMin}. Quedan ~{restante} " +
               "según tu propia estimación. Contrastar lo previsto con lo real es lo que va " +
               "afinando el criterio: si al terminar te pasaste mucho, el dato sirve para la " +
               "próxima estimación en vez de repetir el mismo optimismo.";
    }
}
