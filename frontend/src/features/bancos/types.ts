/** Espejos de los DTOs de bancos / señal de dominio (PRD Fase 6.1 / 6.4). */

export interface CardLoteItem {
  pregunta: string
  respuesta: string
  /** Fase 7.5: tercer segmento opcional del formato pegado. */
  metafora?: string | null
}

export interface CreateCardLote {
  tituloNota: string | null
  tarjetas: CardLoteItem[]
}

export interface CardLoteResult {
  noteId: string
  notaTitulo: string
  creadas: number
}

/** Tema dominado (6.4): pídele a Claude un set más difícil. */
export interface TemaDominado {
  topicId: string
  topicNombre: string
  subjectNombre: string
  tarjetas: number
  tasaAciertos: number
}

/** Tarjeta atascada (6.4): reescríbela (Feynman). */
export interface TarjetaAtascada {
  cardId: string
  pregunta: string
  topicNombre: string
  subjectNombre: string
}

export interface SenalesDominio {
  dominados: TemaDominado[]
  atascadas: TarjetaAtascada[]
}
