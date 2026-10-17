// Validación del estado de pomodoro guardado en localStorage (tarea 1.2, D2b de design.md).
import type { Phase, PomodoroState, SessionMode } from './types'

/**
 * CONCEPTO: validación en la frontera (boundary validation). Lo que sale de
 * localStorage es entrada NO confiable: pudo escribirlo una versión anterior de la
 * app, un JSON corrupto o una edición a mano. Se trata como `unknown` y se verifica
 * con type guards antes de confiar en su forma.
 * POR QUÉ es función pura: no toca React ni localStorage, así se prueba sin navegador.
 */

// CONCEPTO: tipo como contrato de compilación. Los tipos de TypeScript se borran al
// compilar, así que la lista de fases necesita existir en runtime. Tipar la lista como
// Record<Phase, true> hace que, si se agrega o quita una fase en types.ts, falle el build.
const PHASES: Record<Phase, true> = {
  foco: true,
  pausado: true,
  esperandoNota: true,
  notas: true,
  cierre: true,
  sinPantalla: true,
  terminado: true,
}

// Mismo criterio para los modos: el mismo contrato de compilación que las fases.
const MODES: Record<SessionMode, true> = {
  Temporizador: true,
  Cronometro: true,
}

/** Type guard: ¿es un objeto no nulo con claves string? Es el paso previo a leer campos. */
function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

/**
 * ¿Es `phase` una de las fases conocidas? Si no, el reloj no sabe qué mostrar.
 * POR QUÉ Object.keys y no `in`: `in` también encuentra claves heredadas del prototipo
 * (como "toString"), y eso aceptaría un valor que no es una fase.
 */
export function isKnownPhase(value: unknown): boolean {
  return typeof value === 'string' && Object.keys(PHASES).includes(value)
}

/**
 * ¿Es `mode` una modalidad conocida (Temporizador o Cronometro)?
 * CONCEPTO: type predicate (`value is SessionMode`). Además de devolver true/false,
 * le enseña a TypeScript que dentro del `if` el valor ya es SessionMode, sin `as`.
 */
function isKnownMode(value: unknown): value is SessionMode {
  return typeof value === 'string' && Object.keys(MODES).includes(value)
}

/**
 * Type guard: ¿el valor tiene la forma ACTUAL de PomodoroState?
 * CONCEPTO: validación estructural. No alcanza con que sea "un objeto": chequeamos
 * `phase` y los campos que la app usa siempre. Los opcionales (actualFocusSec, goal...)
 * no se validan porque la app los maneja con `undefined` sin romperse.
 * POR QUÉ excluye la versión anterior: esa forma no tiene `phase` ni los campos actuales,
 * así que cae por el primer chequeo.
 */
export function isValidSavedState(value: unknown): value is PomodoroState {
  if (!isRecord(value)) return false
  return (
    isKnownPhase(value.phase) &&
    typeof value.sessionId === 'string' &&
    typeof value.subjectId === 'string' &&
    typeof value.topicId === 'string' &&
    typeof value.subjectName === 'string' &&
    typeof value.topicName === 'string' &&
    typeof value.focusMin === 'number' &&
    typeof value.notesMin === 'number' &&
    typeof value.offScreenMin === 'number' &&
    typeof value.sound === 'boolean' &&
    isKnownMode(value.mode) &&
    typeof value.phaseStartMs === 'number' &&
    typeof value.completed === 'number' &&
    typeof value.notesSaved === 'number' &&
    typeof value.isWork === 'boolean'
  )
}

/**
 * Normaliza la modalidad guardada en localStorage (tarea 2.2, D4 de design.md).
 * Devuelve el valor si es una modalidad conocida; si no (null, vacío, basura), 'Temporizador'.
 * CONCEPTO: narrowing con type guard. Tras `isKnownMode(raw)` TypeScript sabe que `raw`
 * es SessionMode, sin cast.
 * POR QUÉ no un cast en el llamador: el cast en SetupForm aceptaba cualquier string
 * (p. ej. "basura") como modo válido; con esta función la validación queda en un solo lugar.
 */
export function normalizeMode(raw: string | null): SessionMode {
  return raw !== null && isKnownMode(raw) ? raw : 'Temporizador'
}

/**
 * Lee el string crudo de localStorage y devuelve el ciclo solo si tiene la forma actual.
 * Devuelve null en tres casos: sin valor, JSON no parseable, o forma no reconocida.
 * POR QUÉ no lanza: un dato corrupto no debe romper la pantalla; se trata como "sin estado".
 */
export function parseSavedState(raw: string | null): PomodoroState | null {
  if (raw === null) return null

  // CONCEPTO: JSON.parse devuelve `any`. Se guarda en `unknown` para obligar a validar
  // antes de usarlo; así no entra ningún dato sin verificar al resto de la app.
  let parsed: unknown
  try {
    parsed = JSON.parse(raw)
  } catch {
    return null
  }

  return isValidSavedState(parsed) ? parsed : null
}
