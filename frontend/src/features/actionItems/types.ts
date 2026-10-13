/** Espejo de PendienteDto (Fase 8.3): un cabo suelto anclado a una tarea/tema. */
export interface ActionItem {
  id: string
  topicId: string
  text: string
  createdInSessionId: string | null
  createdAt: string
  /** null = abierto. Los abiertos son la semilla del objetivo del siguiente bloque. */
  resolvedAt: string | null
}
