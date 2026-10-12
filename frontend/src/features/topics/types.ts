/** Espejo de TopicDto / CreateTopicDto del backend. */
export interface Topic {
  id: string
  subjectId: string
  nombre: string
  dificultad: number | null
  createdAt: string
  /** Fase 8.4: cuánto crees que tomará (minutos). El real se deriva, no se captura. */
  tiempoEstimadoMin: number | null
}

export interface CreateTopic {
  nombre: string
  dificultad?: number | null
  tiempoEstimadoMin?: number | null
}
