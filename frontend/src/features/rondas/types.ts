/** Espejos de los DTOs de rondas (PRD Fase 6). */

export type ModoRonda = 'PorTema' | 'Intercalada' | 'Turbo'
export type ResultadoRonda = 'Saque' | 'Falle'

/** Una tarjeta dentro de una ronda + mi respuesta (si ya la contesté). */
export interface RondaItem {
  respuestaId: string
  orden: number
  cardId: string | null
  pregunta: string
  respuesta: string
  temaNombre: string
  materiaNombre: string
  materiaColor: string | null
  miRespuesta: string | null
  resultado: ResultadoRonda | null
  /** Fase 7.5: analogía opcional de la tarjeta; se revela colapsada. */
  metafora: string | null
  /** Fase 11.2: marqué que la pregunta (o su respuesta oficial) está mal. */
  preguntaConProblema: boolean
  /** Fase 11.2: marqué que la metáfora no ayuda o induce a error. */
  metaforaConProblema: boolean
  observacion: string | null
  /** Fase 11.4: los 8 hex del id de la tarjeta, para citarla sin ambigüedad. */
  marker: string | null
}

export interface RondaDetalle {
  id: string
  fecha: string
  modo: ModoRonda
  createdAt: string
  cerradaAt: string | null
  temas: string[]
  items: RondaItem[]
}

export interface RondaResumen {
  id: string
  fecha: string
  modo: ModoRonda
  cerradaAt: string | null
  temas: string[]
  total: number
  respondidas: number
}

export interface RondaMarkdown {
  archivo: string
  contenido: string
}

export interface CrearRonda {
  temaIds: string[]
  turbo: boolean
  tamano: number
}

export interface GuardarRespuesta {
  cardId: string
  miRespuesta: string
  resultado: ResultadoRonda | null
  /** Fase 11.2: opcionales; una respuesta sin marcas viaja igual que antes. */
  preguntaConProblema?: boolean
  metaforaConProblema?: boolean
  observacion?: string | null
}
