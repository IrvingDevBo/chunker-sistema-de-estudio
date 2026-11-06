import { pomodoroService } from '../services/pomodoroService'
import type { PomodoroState } from '../types'

/**
 * QUÉ: registra en el servidor que el ciclo se completó (foco + notas + descanso), con las duraciones REALES
 * medidas y, en Trabajo, el cierre capturado (logrado + bitácora).
 * POR QUÉ vive aparte (D8, flujos-diarios-completos): lo usan StudyPage al terminar el descanso y el tablero
 * cuando vuelves después de que el descanso ya venció. Un solo cuerpo, una sola verdad.
 */
export function completeCycle(estado: PomodoroState) {
  return pomodoroService.complete(estado.sessionId, {
    actualFocusSec: estado.actualFocusSec,
    actualNotesSec: estado.actualNotesSec,
    // Fase 8.2: el cierre se capturó en la fase 'cierre' y viaja aquí, cuando el ciclo está completo de verdad.
    achieved: estado.achieved,
    journal: estado.journal,
  })
}
