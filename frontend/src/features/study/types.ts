import type { DueCard } from '../cards/types'

/** Espejo de HardStartTopicDto (5.4b). */
export interface HardStartTopic {
  topicId: string
  topicName: string
  subjectId: string
  subjectName: string
  difficulty: number | null
  notes: number
  /** polish-ui-and-ux D14: total de tarjetas del tema (opcional: fixtures viejos no lo traen). */
  cards?: number
  /** Tarjetas del tema aún EN PRÁCTICA (sin aprobar); 0 con cards > 0 = tema aprobado. */
  cardsInPractice?: number
}

/** Espejo de InterleavedSessionDto (5.4c): temas mezclados + tarjetas ya alternadas. */
export interface InterleavedSession {
  topics: string[]
  cards: DueCard[]
}

// ------------------------------- Fase 11 -------------------------------

/** Espejo de NotaSinTarjetasDto (11.1): una nota que nunca llegó a ser tarjeta. */
export interface NotaSinTarjetas {
  id: string
  title: string
  subjectName: string
  topicName: string
  topicId: string
  subjectId: string
  daysSinceCreation: number
}

export interface NotasSinTarjetas {
  total: number
  notes: NotaSinTarjetas[]
}

/** Espejo de TarjetaReportadaDto (11.3): marcada en una ronda y aún sin editar. */
export interface TarjetaReportada {
  cardId: string
  question: string
  noteId: string
  topicName: string
  subjectName: string
  subjectId: string
  topicId: string
  questionProblem: boolean
  metaphorProblem: boolean
  remarks: string[]
  lastFlaggedAt: string
  /** A2h (spec ai-tutor-review): la tarjeta falló 3+ veces desde su última edición ("falló 3 veces"). */
  failedThreeTimes?: boolean
  /** D3: de dónde viene el reporte, en este orden: 'Round' | 'ReviewFlag' | 'Fails'. */
  origins?: string[]
}
