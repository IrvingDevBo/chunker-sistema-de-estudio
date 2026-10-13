/** Espejos de los DTOs de bancos / señal de dominio (PRD Fase 6.1 / 6.4). */

export interface CardBatchItem {
  question: string
  answer: string
  /** Fase 7.5: tercer segmento opcional del formato pegado. */
  metaphor?: string | null
}

export interface CreateCardBatch {
  noteTitle: string | null
  cards: CardBatchItem[]
}

export interface CardBatchResult {
  noteId: string
  noteTitle: string
  created: number
}

/** Tema dominado (6.4): pídele a Claude un set más difícil. */
export interface MasteredTopic {
  topicId: string
  topicName: string
  subjectName: string
  cards: number
  hitRate: number
}

/** Tarjeta atascada (6.4): reescríbela (Feynman). */
export interface StuckCard {
  cardId: string
  question: string
  topicName: string
  subjectName: string
}

export interface MasterySignals {
  mastered: MasteredTopic[]
  stuck: StuckCard[]
}
