using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Las 4 respuestas de autoevaluación del PRD §5.4.</summary>
public enum Grade
{
    Again,  // fallé: no lo recordé
    Hard,   // lo recordé, pero con mucho esfuerzo
    Good,   // lo recordé correctamente
    Easy    // trivial: el intervalo puede crecer más rápido
}

/// <summary>
/// CONCEPTO: Algoritmo SM-2 de repaso espaciado (SuperMemo 2, 1987 — la base
/// de Anki), como FUNCIÓN PURA sobre el estado de la agenda.
///
/// La idea neurocientífica (curso, pilar 3): recordar justo antes de olvidar
/// fortalece la memoria más que releer. SM-2 estima ese "justo antes" con
/// dos variables por tarjeta:
///  - EaseFactor (≥1.3): qué tan "fácil" te resulta — multiplica el intervalo.
///  - Interval: días hasta el próximo repaso; crece geométricamente al acertar.
///
/// Mapeo de los 4 botones (variante estilo Anki sobre SM-2 clásico):
///  - OTRA VEZ: fallo. Repetitions a 0, la tarjeta vuelve HOY, ease −0.20
///    (fallarla la marca como difícil de fondo, no solo hoy).
///  - DIFÍCIL: acierto costoso. Interval ×1.2, pero al menos +1 día (A3), ease −0.15.
///  - BIEN: acierto normal. 1.ª vez → 1 día; 2.ª → 6 días; después → ×ease.
///    (los saltos 1/6 son los valores empíricos originales de SM-2).
///  - FÁCIL: acierto trivial. Como BIEN pero ×1.3 extra y ease +0.15.
///
/// FSRS (v2 del PRD) reemplazaría esta clase entrenándose con ReviewLog;
/// por eso el historial se guarda completo desde hoy.
/// </summary>
public static class Sm2Scheduler
{
    private const double EaseMinimo = 1.3;
    private const double EaseInicial = 2.5;

    /// <summary>Agenda de una tarjeta recién creada: entra a la cola HOY.</summary>
    public static ReviewSchedule CreateInitial(Guid cardId) =>
        // CONCEPTO: delegación a la sobrecarga con fecha explícita.
        // POR QUÉ: el alta normal es el caso particular "primer repaso = ahora".
        // Reusar una única ruta de siembra evita que el alta nueva y la carga
        // retrodatada diverjan; el comportamiento histórico (NextReview ≈ ahora)
        // queda idéntico porque pasamos DateTime.UtcNow.
        CreateInitial(cardId, DateTime.UtcNow);

    /// <summary>
    /// CONCEPTO: siembra de agenda con el primer repaso ANCLADO a una fecha dada
    /// (backdating, decisión D2 de la carga en bloque de curso).
    ///
    /// Deja la agenda igual que un alta nueva —Intervalo=0, Ease=2.5,
    /// Repeticiones=0, sin LastResult— y SOLO corre NextReview a la fecha recibida.
    ///
    /// POR QUÉ solo la fecha (LHTL / anti-ilusión): con Repeticiones=0 el primer
    /// repaso real sigue siendo el primero para SM-2 (progresión normal 1→6→×ease)
    /// y el detector de ilusión de competencia funciona, porque NO se fabrica
    /// ninguna calificación previa. Lo único retrodatado es CUÁNDO asoma la tarjeta.
    ///
    /// POR QUÉ el scheduler recibe la fecha ya resuelta: el cálculo
    /// "fecha-estudio + primer intervalo" lo hace el servicio de carga, no acá; así
    /// el scheduler sigue siendo determinista y testeable (no fabrica fechas).
    /// </summary>
    public static ReviewSchedule CreateInitial(Guid cardId, DateTime firstReview) => new()
    {
        Id = Guid.NewGuid(),
        CardId = cardId,
        Interval = 0,
        EaseFactor = EaseInicial,
        Repetitions = 0,
        NextReview = firstReview
    };

    /// <summary>
    /// Aplica una calificación MUTANDO la agenda (los cambios los persiste el
    /// llamador con Unit of Work). "ahora" se recibe como parámetro para que
    /// el algoritmo sea determinista y testeable (nada de DateTime.Now oculto).
    /// </summary>
    public static void Apply(ReviewSchedule s, Grade grade, DateTime now)
    {
        switch (grade)
        {
            case Grade.Again:
                s.Repetitions = 0;
                s.Interval = 0;
                s.EaseFactor = Math.Max(EaseMinimo, s.EaseFactor - 0.20);
                s.NextReview = now; // vuelve a la cola de HOY
                break;

            case Grade.Hard:
                s.Repetitions += 1;
                // A3 (spec spaced-repetition-scheduling): crece ×1.2 pero SIEMPRE al menos +1 día.
                // Sin el "+1", intervalos chicos (1 y 2) no se movían al redondear.
                s.Interval = Math.Max(1, Math.Max(s.Interval + 1, (int)Math.Round(s.Interval * 1.2)));
                s.EaseFactor = Math.Max(EaseMinimo, s.EaseFactor - 0.15);
                s.NextReview = now.AddDays(s.Interval);
                break;

            case Grade.Good:
                s.Repetitions += 1;
                s.Interval = s.Repetitions switch
                {
                    1 => 1,
                    2 => 6,
                    _ => (int)Math.Round(s.Interval * s.EaseFactor)
                };
                s.NextReview = now.AddDays(s.Interval);
                break;

            case Grade.Easy:
                s.Repetitions += 1;
                s.Interval = s.Repetitions switch
                {
                    1 => 2,
                    2 => 8,
                    _ => (int)Math.Round(s.Interval * s.EaseFactor * 1.3)
                };
                s.EaseFactor += 0.15;
                s.NextReview = now.AddDays(s.Interval);
                break;
        }

        s.LastResult = Serialize(grade);
    }

    public static string Serialize(Grade g) => g switch
    {
        Grade.Again => "otraVez",
        Grade.Hard => "dificil",
        Grade.Good => "bien",
        _ => "facil"
    };

    // A4: se normaliza con Trim y sin mayúsculas, así "Bien" o " OTRAVEZ " también se reconocen.
    // Las etiquetas van en minúsculas porque el texto llega normalizado; Serialize sigue
    // escribiendo la forma guardada ("otraVez"), que no cambia.
    public static Grade? Parse(string text) => text.Trim().ToLowerInvariant() switch
    {
        "otravez" => Grade.Again,
        "dificil" => Grade.Hard,
        "bien" => Grade.Good,
        "facil" => Grade.Easy,
        _ => null
    };
}
