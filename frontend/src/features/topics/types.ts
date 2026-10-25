/** Espejo de TopicDto / CreateTopicDto del backend. */
export interface Topic {
  id: string
  subjectId: string
  name: string
  difficulty: number | null
  createdAt: string
  /** Fase 8.4: cuánto crees que tomará (minutos). El real se deriva, no se captura. */
  estimatedTimeMin: number | null
  /**
   * change separar-practica-y-repaso-espaciado: cuántas tarjetas del tema están
   * EN PRÁCTICA (sin aprobar). Hace visible que hay material esperando aprobación.
   */
  cardsInPractice: number
  /** A2f (spec connection-questions): el tema "Conexiones y escenarios"; la UI muestra un texto al abrirlo. */
  isConnections?: boolean
}

export interface CreateTopic {
  name: string
  difficulty?: number | null
  estimatedTimeMin?: number | null
}
