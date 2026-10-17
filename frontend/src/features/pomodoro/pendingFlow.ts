// Tarea 3.9 (design.md D5/D6): decisiones puras de "qué pantalla mostrar" al
// cruzar lo que dice el servidor (/pendiente, /resume) con el estado local.
// CONCEPTO: el `localStorage` es una CACHÉ subordinada al servidor (D5): el
// servidor es la fuente de verdad sobre si hay un ciclo activo, y el frontend
// solo decide qué UI mostrar a partir de esa respuesta. Separar esta decisión
// en funciones puras (sin React, sin red) permite probarla directamente, en
// vez de simularla con un componente montado — y evita duplicar las mismas
// ramas en StudyPage y en FocusPhase/PausedPhase.
import type { PomodoroSession } from './types'

export type ResultadoPendiente =
  | { tipo: 'nada' }
  | { tipo: 'pendienteDeCierre'; sesion: PomodoroSession }
  | { tipo: 'coincide' }
  | { tipo: 'conflicto'; sesion: PomodoroSession }

/**
 * Qué hacer al entrar a /estudiar, según GET /pomodoros/pendiente:
 *  - Sin ciclo activo en el servidor: nada que resolver.
 *  - PendienteDeCierre: SIEMPRE hay que forzar su resolución (D5), sin
 *    importar qué diga el `localStorage` — por eso se chequea ANTES que la
 *    coincidencia de `sessionId`.
 *  - EnCurso/Pausado con el MISMO sessionId local: el servidor ya confirmó
 *    que el ciclo local es válido, se sigue usando como fuente de la UI.
 *  - EnCurso/Pausado con sessionId distinto (u otro dispositivo, o
 *    localStorage perdido): no hay información local suficiente (fase,
 *    timestamps) para reconstruir el timer con precisión — es un conflicto
 *    que hay que resolver terminando ese ciclo antes de empezar otro.
 */
export function evaluarPendienteServidor(
  servidor: PomodoroSession | null,
  sessionIdLocal: string | undefined,
): ResultadoPendiente {
  if (!servidor) return { tipo: 'nada' }
  if (servidor.status === 'PendienteDeCierre') {
    return { tipo: 'pendienteDeCierre', sesion: servidor }
  }
  if (sessionIdLocal !== undefined && sessionIdLocal === servidor.id) {
    return { tipo: 'coincide' }
  }
  return { tipo: 'conflicto', sesion: servidor }
}

/**
 * Qué hacer tras POST /pomodoros/{id}/resume: si no venció el límite de
 * pausa (10 min), el backend devuelve `EnCurso` y el timer local puede
 * retomar la cuenta; si venció, devuelve `PendienteDeCierre` directamente, y
 * hay que llevar al usuario a resolverlo en vez de seguir el timer.
 */
export function evaluarReanudacion(servidor: PomodoroSession): 'reanudado' | 'pendienteDeCierre' {
  return servidor.status === 'EnCurso' ? 'reanudado' : 'pendienteDeCierre'
}
