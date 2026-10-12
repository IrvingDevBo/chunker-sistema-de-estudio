import type { DueCard } from '../cards/types'

/** Espejo de HardStartTopicDto (5.4b). */
export interface HardStartTopic {
  topicId: string
  topicNombre: string
  subjectId: string
  subjectNombre: string
  dificultad: number | null
  notas: number
}

/** Espejo de InterleavedSessionDto (5.4c): temas mezclados + tarjetas ya alternadas. */
export interface InterleavedSession {
  temas: string[]
  tarjetas: DueCard[]
}

// ------------------------------- Fase 11 -------------------------------

/** Espejo de NotaSinTarjetasDto (11.1): una nota que nunca llegó a ser tarjeta. */
export interface NotaSinTarjetas {
  id: string
  titulo: string
  materiaNombre: string
  temaNombre: string
  temaId: string
  subjectId: string
  diasDesdeCreacion: number
}

export interface NotasSinTarjetas {
  total: number
  notas: NotaSinTarjetas[]
}

/** Espejo de TarjetaReportadaDto (11.3): marcada en una ronda y aún sin editar. */
export interface TarjetaReportada {
  cardId: string
  pregunta: string
  noteId: string
  temaNombre: string
  materiaNombre: string
  subjectId: string
  temaId: string
  problemaPregunta: boolean
  problemaMetafora: boolean
  observaciones: string[]
  ultimaMarcaEn: string
}
