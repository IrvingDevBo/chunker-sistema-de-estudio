/** Espejos de los DTOs de rondas (PRD Fase 6). */

export type RoundMode = 'PorTema' | 'Intercalada' | 'Turbo' | 'Seleccion'
export type RoundResult = 'Saque' | 'Falle'

/** Una tarjeta dentro de una ronda + mi respuesta (si ya la contesté). */
export interface RoundItem {
  answerId: string
  order: number
  cardId: string | null
  question: string
  answer: string
  topicName: string
  subjectName: string
  subjectColor: string | null
  myAnswer: string | null
  result: RoundResult | null
  /** Fase 7.5: analogía opcional de la tarjeta; se revela colapsada. */
  metaphor: string | null
  /** Fase 11.2: marqué que la pregunta (o su respuesta oficial) está mal. */
  questionFlagged: boolean
  /** Fase 11.2: marqué que la metáfora no ayuda o induce a error. */
  metaphorFlagged: boolean
  remark: string | null
  /** Fase 11.4: los 8 hex del id de la tarjeta, para citarla sin ambigüedad. */
  marker: string | null
}

export interface RoundDetail {
  id: string
  date: string
  mode: RoundMode
  createdAt: string
  closedAt: string | null
  topics: string[]
  /** Cierre guiado: ids de los temas ancla (derivados en el backend), para acotar /repaso-espaciado. Opcional: fixtures viejos no lo traen. */
  topicIds?: string[]
  items: RoundItem[]
}

export interface RoundSummary {
  id: string
  date: string
  mode: RoundMode
  closedAt: string | null
  topics: string[]
  total: number
  answered: number
}

export interface RoundMarkdown {
  file: string
  content: string
}

export interface CreateRound {
  topicIds: string[]
  turbo: boolean
  size: number
  /** A1a (spec practice-card-selection): con tarjetas elegidas, el backend arma una ronda Selection. */
  cardIds?: string[]
  /** Otra ronda sin repetir: tarjetas ya vistas en la cadena; el backend las excluye (409 si no queda ninguna). */
  excludeCardIds?: string[]
}

export interface SaveAnswer {
  cardId: string
  myAnswer: string
  result: RoundResult | null
  /** Fase 11.2: opcionales; una respuesta sin marcas viaja igual que antes. */
  questionFlagged?: boolean
  metaphorFlagged?: boolean
  remark?: string | null
}
