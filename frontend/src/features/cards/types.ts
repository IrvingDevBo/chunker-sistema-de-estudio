/** Espejo de CardDto: tarjeta + su estado de repaso SM-2. */
export interface Card {
  id: string
  noteId: string
  question: string
  answer: string
  marker: string
  interval: number
  easeFactor: number
  repetitions: number
  nextReview: string
  lastResult: string | null
  /** Fase 7.5: analogía opcional; se revela colapsada tras la respuesta. */
  metaphor: string | null
  /**
   * change separar-practica-y-repaso-espaciado: fecha de aprobación; null = EN
   * PRÁCTICA (no entra al repaso espaciado). La lista de tarjetas de una nota lo
   * usa para mostrar el próximo repaso solo en las aprobadas e indicar las que
   * están en práctica.
   */
  approvedAt: string | null
  /** A2e (spec ai-tutor-review): la marca "revisar" está abierta (derivada: pedida y no editada después). */
  reviewRequested?: boolean
  reviewRequestedAt?: string | null
  /** D1: solo lo trae la respuesta de calificar; se devuelve tal cual al deshacer. */
  reviewLogId?: string | null
  /** D1: la agenda previa a la calificación (para restaurarla al deshacer). */
  previousSchedule?: ScheduleSnapshot | null
}

/** Espejo de ScheduleSnapshotDto: los 5 campos de la agenda SM-2 antes de calificar. */
export interface ScheduleSnapshot {
  interval: number
  easeFactor: number
  repetitions: number
  nextReview: string
  lastResult: string | null
}

/** Espejo de DueCardDto: tarjeta de la cola con su contexto (chunk de origen). */
export interface DueCard {
  cardId: string
  question: string
  answer: string
  noteTitle: string
  topicName: string
  subjectName: string
  subjectColor: string | null
  /** Señal anti-ilusión (5.4d): racha de "fácil" sin fallos → posible pregunta demasiado sencilla. */
  competenceIllusion: boolean
  /** Fase 7.5: analogía opcional; se revela colapsada tras la respuesta. */
  metaphor: string | null
  /**
   * polish-ui-and-ux (D4): tarjeta con menos de 3 repeticiones de repaso. Solo en
   * ellas el servidor trae `intervalPreview`; en las maduras sería ruido.
   */
  isNew: boolean
  /** Días hasta el próximo repaso con cada calificación (SM-2 real, calculado en el servidor). */
  intervalPreview: IntervalPreview | null
}

/** Espejo de IntervalPreviewDto. */
export interface IntervalPreview {
  again: number
  hard: number
  good: number
  easy: number
}

/** Las 4 respuestas de autoevaluación (PRD §5.4). */
export type Grade = 'otraVez' | 'dificil' | 'bien' | 'facil'

/** Espejo de PracticeCardStateDto (spec practice-card-selection): estado para ELEGIR, sin la respuesta. */
export interface PracticeCardState {
  cardId: string
  question: string
  approved: boolean
  failsSinceEdit: number
  reviewRequested: boolean
  reported: boolean
  /** D5: nivel del mapa (nombre de CardLevel) y los datos que lo explican. */
  level?: string | null
  hitsSinceEdit?: number
  distinctHitDays?: number
  lastHitAt?: string | null
  nextReview?: string | null
}

/** Espejo de NextReviewDto (D7): cuándo vence el próximo repaso y cuántas tarjetas vencen ese día local. */
export interface NextReview {
  date: string
  count: number
}
