/** Espejo de TopicDto / CreateTopicDto del backend. */
export interface Topic {
  id: string
  subjectId: string
  name: string
  difficulty: number | null
  createdAt: string
  /** Fase 8.4: cuánto crees que tomará (minutos). El real se deriva, no se captura. */
  estimatedTimeMin: number | null
}

export interface CreateTopic {
  name: string
  difficulty?: number | null
  estimatedTimeMin?: number | null
}
