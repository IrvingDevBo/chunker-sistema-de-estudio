/** Espejos de los DTOs de métricas estimado-vs-real (Fase 8.4). */

export interface MetricaTema {
  temaId: string
  nombre: string
  /** null = sin estimar (se lista aparte). */
  estimadoMin: number | null
  /** Derivado: suma del FOCO de las sesiones completadas. */
  realMin: number
  bloques: number
  /** Bloques cerrados con "sí lo logré" (solo modo Trabajo). */
  logrados: number
}

export interface Metricas {
  subjectId: string
  subjectNombre: string
  tipo: 'Estudio' | 'Trabajo'
  totalEstimadoMin: number
  totalRealMin: number
  totalBloques: number
  totalLogrados: number
  temas: MetricaTema[]
}
