/** Espejo de CardDto: tarjeta + su estado de repaso SM-2. */
export interface Card {
  id: string
  noteId: string
  pregunta: string
  respuesta: string
  marker: string
  intervalo: number
  easeFactor: number
  repeticiones: number
  proximoRepaso: string
  ultimoResultado: string | null
  /** Fase 7.5: analogía opcional; se revela colapsada tras la respuesta. */
  metafora: string | null
}

/** Espejo de DueCardDto: tarjeta de la cola con su contexto (chunk de origen). */
export interface DueCard {
  cardId: string
  pregunta: string
  respuesta: string
  notaTitulo: string
  temaNombre: string
  materiaNombre: string
  materiaColor: string | null
  /** Señal anti-ilusión (5.4d): racha de "fácil" sin fallos → posible pregunta demasiado sencilla. */
  ilusionCompetencia: boolean
  /** Fase 7.5: analogía opcional; se revela colapsada tras la respuesta. */
  metafora: string | null
}

/** Las 4 respuestas de autoevaluación (PRD §5.4). */
export type Calificacion = 'otraVez' | 'dificil' | 'bien' | 'facil'
