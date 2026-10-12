/** Espejo de PendienteDto (Fase 8.3): un cabo suelto anclado a una tarea/tema. */
export interface Pendiente {
  id: string
  topicId: string
  texto: string
  creadoEnSesionId: string | null
  createdAt: string
  /** null = abierto. Los abiertos son la semilla del objetivo del siguiente bloque. */
  resueltoAt: string | null
}
