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
}

/** Las 4 respuestas de autoevaluación (PRD §5.4). */
export type Grade = 'otraVez' | 'dificil' | 'bien' | 'facil'
