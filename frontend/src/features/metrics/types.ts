/** Espejos de los DTOs de métricas estimado-vs-real (Fase 8.4). */

export interface TopicMetric {
  topicId: string
  name: string
  /** null = sin estimar (se lista aparte). */
  estimatedMin: number | null
  /** Derivado: suma del FOCO de las sesiones completadas. */
  actualMin: number
  blocks: number
  /** Bloques cerrados con "sí lo logré" (solo modo Trabajo). */
  achieved: number
}

export interface Metrics {
  subjectId: string
  subjectName: string
  type: 'Estudio' | 'Trabajo'
  totalEstimatedMin: number
  totalActualMin: number
  totalBlocks: number
  totalAchieved: number
  topics: TopicMetric[]
}
