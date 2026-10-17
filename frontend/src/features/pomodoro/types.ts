/** Espejo de los DTOs de pomodoro del backend. */
export interface PomodoroSession {
  id: string
  subjectId: string
  topicId: string
  focusPhaseMin: number
  notesPhaseMin: number
  offScreenPhaseMin: number
  startedAt: string
  completedAt: string | null
  /** Fase 7.1 */
  mode: SessionMode
  /** Fase 7.3: duraciones reales medidas (segundos). */
  actualFocusSec: number | null
  actualNotesSec: number | null
  /** Fase 7.4: descanso Flowtime calculado (solo cronómetro, tras completar). */
  suggestedBreakMin: number | null
  /**
   * Tarea 3.9 (design.md D5/D6): estado explícito del ciclo, espejo de
   * `Status` en el backend. El frontend lo usa para decidir, al entrar a
   * `/estudiar`, si hay que reanudar un timer, forzar un cierre pendiente o
   * dejar arrancar uno nuevo — el servidor manda, el `localStorage` es caché.
   */
  status: PomodoroStatus
  /** Instante en que se pausó (null si nunca se pausó o ya se reanudó). */
  pausedAt: string | null
  /** Fase 8.2 (modo Trabajo): apertura del bloque. Null en Estudio. */
  goal?: string | null
  estimatedMin?: number | null
}

/** Espejo del enum `Status` del backend (EnumPersistence), tarea 3.1/3.9. */
export type PomodoroStatus =
  | 'EnCurso'
  | 'Pausado'
  | 'PendienteDeCierre'
  | 'Completo'
  | 'Incompleto'
  | 'Cancelado'

export interface StartPomodoro {
  subjectId: string
  topicId: string
  focusPhaseMin: number
  notesPhaseMin: number
  offScreenPhaseMin: number
  /** Fase 7.1: opcional; si falta, el backend asume Temporizador. */
  mode?: SessionMode
  /** Fase 8.2: apertura del bloque de trabajo (obligatorios si la materia es Trabajo). */
  goal?: string
  estimatedMin?: number
}

/** Fase 7.4: respuesta de GET /pomodoros/descanso. */
export interface BreakSuggestion {
  workedMin: number
  breakMin: number
}

export interface Distraction {
  id: string
  text: string
  createdAt: string
}

/**
 * Fase 7.1 — los dos modos conviven A PROPÓSITO:
 * - Temporizador: ciclo fijo 25/5/3. La mejor herramienta ANTI-PROCRASTINACIÓN
 *   (los 25 min existen para *arrancar*).
 * - Cronometro (Flowtime): foco de duración libre, se corta a mano. Para cuando
 *   YA hay tracción: cortar el flow a los 25 exactos sería contraproducente.
 */
export type SessionMode = 'Temporizador' | 'Cronometro'

/**
 * Fases del ciclo. Fase 7.2 añade `esperandoNota`: al terminar el foco el reloj
 * de notas NO corre hasta que pulsas "Crear nota" — antes, el tiempo de notas
 * se consumía aunque no te hubieras dado cuenta de que el foco acabó.
 * Tarea 3.9 añade `pausado`: foco interrumpido a propósito (no por error), sin
 * reloj corriendo, a la espera de "Reanudar" o de que venza el límite del
 * servidor (en cuyo caso /resume devuelve PendienteDeCierre en vez de reanudar).
 */
export type Phase = 'foco' | 'pausado' | 'esperandoNota' | 'notas' | 'cierre' | 'sinPantalla' | 'terminado'

/** Estado del ciclo activo que se persiste en localStorage (sobrevive a F5). */
export interface PomodoroState {
  sessionId: string
  subjectId: string
  subjectName: string
  topicId: string
  topicName: string
  /** Duraciones PLANEADAS (en cronómetro, foco/notas no aplican). */
  focusMin: number
  notesMin: number
  offScreenMin: number
  sound: boolean
  mode: SessionMode
  phase: Phase
  /** Timestamp (epoch ms) en que empezó la fase actual: la fuente de verdad del timer. */
  phaseStartMs: number
  /** Pomodoros completados en esta sesión de estudio (racha local). */
  completed: number
  /** Notas guardadas durante esta sesión de estudio. */
  notesSaved: number
  /** Cierre guiado: id de la última nota escrita en este pomodoro (para ir a crear sus tarjetas). */
  lastNoteId?: string
  /** Fase 7.3: duraciones REALES medidas, en segundos (se mandan al completar). */
  actualFocusSec?: number
  actualNotesSec?: number
  /** Fase 7.4: descanso calculado por el backend (tabla Flowtime), en minutos. */
  breakMin?: number
  /**
   * Tarea 3.9: foco real acumulado (segundos) hasta el instante de pausar.
   * Al reanudar, se usa para retroceder `phaseStartMs` esa misma cantidad, de
   * forma que el timer siga contando desde donde se había quedado (sin
   * duplicar ni perder el tiempo ya transcurrido antes de la pausa).
   */
  focoAcumuladoSec?: number

  // ---- Fase 8: modo TRABAJO ----
  /** true = la materia es un proyecto: el ciclo cierra con bitácora, no con nota. */
  isWork: boolean
  /** Apertura: a qué me comprometí en este bloque y cuánto estimé (minutos). */
  goal?: string
  estimatedMin?: number
  /** Cierre: se capturan en la fase 'cierre' y se mandan al completar el ciclo. */
  achieved?: boolean
  journal?: string
}
