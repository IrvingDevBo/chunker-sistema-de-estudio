namespace Chunker.Application.DTOs.Pomodoros;

/// <summary>
/// Entrada para iniciar un ciclo Pomodoro. Las duraciones son configurables
/// (PRD §5.2) con defaults 25/5/3; se validan en rangos sanos (1–120 min).
///
/// Fase 7.1: <paramref name="Modo"/> es opcional ("Temporizador" | "Cronometro").
/// Si no viene, es Temporizador — así las llamadas anteriores a la Fase 7 siguen
/// funcionando sin cambios. En modo Cronómetro las duraciones planeadas pueden
/// ir en 0 (no hay foco predefinido): lo real se mide y se manda al completar.
///
/// Fase 8.2 (modo Trabajo): <paramref name="Objetivo"/> y
/// <paramref name="EstimadoMin"/> son la "apertura" del bloque — qué me
/// comprometo a terminar y cuánto creo que tomará. Son OBLIGATORIOS si la
/// materia es de tipo Trabajo (se valida en el servicio, que es quien conoce
/// la materia) e ignorados en Estudio.
/// </summary>
public record StartPomodoroDto(
    Guid SubjectId,
    Guid TopicId,
    int FaseFocoMin = 25,
    int FaseNotasMin = 5,
    int FaseSinPantallaMin = 3,
    string? Modo = null,
    string? Objetivo = null,
    int? EstimadoMin = null);

/// <summary>
/// Fase 7.3: al completar el ciclo, el frontend manda las duraciones REALES
/// medidas (en segundos). Fase 8.2: además, el cierre del bloque de trabajo
/// (¿logré el objetivo? + bitácora). Todos opcionales: un cliente que no los
/// mande completa la sesión igual que antes.
/// </summary>
public record CompletePomodoroDto(
    int? FocoRealSeg = null,
    int? NotasRealSeg = null,
    bool? Logrado = null,
    string? Bitacora = null);
