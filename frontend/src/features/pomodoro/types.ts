/** Espejo de los DTOs de pomodoro del backend. */
export interface PomodoroSession {
  id: string
  subjectId: string
  topicId: string
  faseFocoMin: number
  faseNotasMin: number
  faseSinPantallaMin: number
  startedAt: string
  completedAt: string | null
  /** Fase 7.1 */
  modo: ModoSesion
  /** Fase 7.3: duraciones reales medidas (segundos). */
  focoRealSeg: number | null
  notasRealSeg: number | null
  /** Fase 7.4: descanso Flowtime calculado (solo cronómetro, tras completar). */
  descansoSugeridoMin: number | null
}

export interface StartPomodoro {
  subjectId: string
  topicId: string
  faseFocoMin: number
  faseNotasMin: number
  faseSinPantallaMin: number
  /** Fase 7.1: opcional; si falta, el backend asume Temporizador. */
  modo?: ModoSesion
  /** Fase 8.2: apertura del bloque de trabajo (obligatorios si la materia es Trabajo). */
  objetivo?: string
  estimadoMin?: number
}

/** Fase 7.4: respuesta de GET /pomodoros/descanso. */
export interface DescansoSugerido {
  trabajadoMin: number
  descansoMin: number
}

export interface Distraction {
  id: string
  texto: string
  createdAt: string
}

/**
 * Fase 7.1 — los dos modos conviven A PROPÓSITO:
 * - Temporizador: ciclo fijo 25/5/3. La mejor herramienta ANTI-PROCRASTINACIÓN
 *   (los 25 min existen para *arrancar*).
 * - Cronometro (Flowtime): foco de duración libre, se corta a mano. Para cuando
 *   YA hay tracción: cortar el flow a los 25 exactos sería contraproducente.
 */
export type ModoSesion = 'Temporizador' | 'Cronometro'

/**
 * Fases del ciclo. Fase 7.2 añade `esperandoNota`: al terminar el foco el reloj
 * de notas NO corre hasta que pulsas "Crear nota" — antes, el tiempo de notas
 * se consumía aunque no te hubieras dado cuenta de que el foco acabó.
 */
export type Fase = 'foco' | 'esperandoNota' | 'notas' | 'cierre' | 'sinPantalla' | 'terminado'

/** Estado del ciclo activo que se persiste en localStorage (sobrevive a F5). */
export interface EstadoPomodoro {
  sessionId: string
  subjectId: string
  subjectNombre: string
  topicId: string
  topicNombre: string
  /** Duraciones PLANEADAS (en cronómetro, foco/notas no aplican). */
  focoMin: number
  notasMin: number
  sinPantallaMin: number
  sonido: boolean
  modo: ModoSesion
  fase: Fase
  /** Timestamp (epoch ms) en que empezó la fase actual: la fuente de verdad del timer. */
  faseInicioMs: number
  /** Pomodoros completados en esta sesión de estudio (racha local). */
  completados: number
  /** Notas guardadas durante esta sesión de estudio. */
  notasGuardadas: number
  /** Fase 7.3: duraciones REALES medidas, en segundos (se mandan al completar). */
  focoRealSeg?: number
  notasRealSeg?: number
  /** Fase 7.4: descanso calculado por el backend (tabla Flowtime), en minutos. */
  descansoMin?: number

  // ---- Fase 8: modo TRABAJO ----
  /** true = la materia es un proyecto: el ciclo cierra con bitácora, no con nota. */
  esTrabajo: boolean
  /** Apertura: a qué me comprometí en este bloque y cuánto estimé (minutos). */
  objetivo?: string
  estimadoMin?: number
  /** Cierre: se capturan en la fase 'cierre' y se mandan al completar el ciclo. */
  logrado?: boolean
  bitacora?: string
}
