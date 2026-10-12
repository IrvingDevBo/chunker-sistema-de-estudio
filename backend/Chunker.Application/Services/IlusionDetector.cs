namespace Chunker.Application.Services;

/// <summary>
/// Detecta la "ilusión de competencia" (Learning How to Learn, ficha 6) a
/// partir del historial de calificaciones de una tarjeta. Regla: si las
/// últimas N calificaciones (por defecto 3) son TODAS "facil" sin ningún
/// fallo, es señal de que la pregunta quizá es demasiado sencilla o que te
/// estás calificando a la ligera — practicar solo lo fácil es justo lo que el
/// curso advierte evitar. Función pura, reutilizable por varios servicios.
/// </summary>
public static class IlusionDetector
{
    public const int Umbral = 3;

    /// <param name="calificacionesRecientes">Más reciente primero.</param>
    public static bool EsIlusion(IReadOnlyList<string> calificacionesRecientes)
    {
        if (calificacionesRecientes.Count < Umbral) return false;
        return calificacionesRecientes.Take(Umbral).All(c => c == "facil");
    }
}
