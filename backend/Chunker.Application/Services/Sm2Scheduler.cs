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
///  - DIFÍCIL: acierto costoso. Interval ×1.2 (crece poco), ease −0.15.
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
    public static ReviewSchedule CreateInitial(Guid cardId) => new()
    {
        Id = Guid.NewGuid(),
        CardId = cardId,
        Interval = 0,
        EaseFactor = EaseInicial,
        Repetitions = 0,
        NextReview = DateTime.UtcNow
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
                s.Interval = Math.Max(1, (int)Math.Round(Math.Max(1, s.Interval) * 1.2));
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

    public static Grade? Parse(string text) => text switch
    {
        "otraVez" => Grade.Again,
        "dificil" => Grade.Hard,
        "bien" => Grade.Good,
        "facil" => Grade.Easy,
        _ => null
    };
}
