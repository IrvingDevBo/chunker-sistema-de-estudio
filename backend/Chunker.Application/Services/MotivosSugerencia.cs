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
public static class MotivosSugerencia
{
    public static string Repaso(int tarjetas, int diasAtraso, bool ilusion)
    {
        var cuantas = tarjetas == 1 ? "1 tarjeta" : $"{tarjetas} tarjetas";

        if (ilusion)
            return $"{cuantas} de este tema salen siempre \"fácil\" y nunca fallan. " +
                   "Eso suele significar que la pregunta pide menos de lo que ya sabes: " +
                   "repasarla no mueve nada. Conviene mirarla y reescribirla más exigente.";

        if (diasAtraso <= 0)
            return $"{cuantas} vencen hoy. Repasarlas justo cuando toca es lo que mantiene " +
                   "el espaciado funcionando: el intervalo siguiente se alarga y el tema " +
                   "empieza a sostenerse solo.";

        var dias = diasAtraso == 1 ? "1 día" : $"{diasAtraso} días";
        return $"{cuantas} llevan {dias} de atraso sobre lo que tocaba. El olvido no es un " +
               "salto sino una cuesta: cuanto más tarde llega el repaso, menos queda que " +
               "recuperar y más cuesta cada tarjeta. Recuperarlas ahora todavía es barato.";
    }

    public static string RepasoDominado(int tarjetas, string tema) =>
        $"Ya tienes {tema} con varios repasos y casi todos acertados. Estas " +
        $"{(tarjetas == 1 ? "tarjeta" : $"{tarjetas} tarjetas")} pueden esperar sin costo: " +
        "el espaciado se encarga solo y tu tiempo rinde más en lo que aún se te resiste. " +
        "Si quieres avanzar aquí, mejor pide preguntas más difíciles que repetir estas.";

    public static string TemaDificil(string tema, int? dificultad)
    {
        var marca = dificultad is int d ? $" (lo marcaste con dificultad {d}/5)" : "";
        return $"{tema} es de lo que más te cuesta{marca}. Atacarlo al principio del día " +
               "aprovecha dos cosas: llegas con la cabeza despejada, y al soltarlo después " +
               "el problema sigue asentándose en segundo plano mientras haces otra cosa. " +
               "Dejarlo para el final suele acabar en no llegar a él.";
    }

    public static string Pendiente(int cuantos, string tema, string ejemplo)
    {
        var frase = cuantos == 1
            ? $"Queda 1 cabo suelto en {tema}"
            : $"Quedan {cuantos} cabos sueltos en {tema}";
        return $"{frase}, por ejemplo: \"{ejemplo}\". Los anotaste al cerrar un bloque " +
               "precisamente para no cargarlos en la cabeza; retomarlos aquí es lo que " +
               "evita que el próximo bloque empiece reconstruyendo dónde te quedaste.";
    }

    public static string EstimadoSinConsumir(string tema, int restanMin, int estimadoMin, int realMin)
    {
        var restante = restanMin >= 60 ? $"{restanMin / 60} h {restanMin % 60} min" : $"{restanMin} min";
        return $"Estimaste {estimadoMin} min para {tema} y llevas {realMin}. Quedan ~{restante} " +
               "según tu propia estimación. Contrastar lo previsto con lo real es lo que va " +
               "afinando el criterio: si al terminar te pasaste mucho, el dato sirve para la " +
               "próxima estimación en vez de repetir el mismo optimismo.";
    }
}
