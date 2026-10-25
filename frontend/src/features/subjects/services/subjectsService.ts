import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateSubject, Subject, SubjectType } from '../types'

/**
 * Servicio de la feature "subjects". Nótese que aquí no hay NADA de auth:
 * el interceptor de axiosClient adjunta el JWT solo. Cada feature se ocupa
 * únicamente de su dominio (misma separación de responsabilidades que las
 * capas del backend).
 */
export const subjectsService = {
  getAll: async (): Promise<Subject[]> => {
    const res = await axiosClient.get<Subject[]>('/subjects')
    return res.data
  },

  /** Tarea 3.1: detalle de UNA materia/proyecto (GET /subjects/{id}). */
  getById: async (id: string): Promise<Subject> => {
    const res = await axiosClient.get<Subject>(`/subjects/${id}`)
    return res.data
  },

  create: async (data: CreateSubject): Promise<Subject> => {
    const res = await axiosClient.post<Subject>('/subjects', data)
    return res.data
  },

  /**
   * Fase 8.1: permite cambiar el TIPO de una materia existente. Es solo
   * presentación + flujo: las sesiones históricas NO se reinterpretan.
   */
  update: async (
    id: string,
    // courseUrl: omitido = no tocar; "" = borrar (el backend lo interpreta así).
    data: {
      name: string
      description?: string | null
      color?: string | null
      type?: SubjectType
      courseUrl?: string | null
    },
  ): Promise<Subject> => {
    const res = await axiosClient.put<Subject>(`/subjects/${id}`, data)
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/subjects/${id}`)
  },

  /** Pausar la materia (B1): motivo y fecha de fin opcionales; no cambia ninguna fecha de repaso. */
  pause: async (id: string, data: { reason?: string | null; until?: string | null }): Promise<Subject> => {
    const res = await axiosClient.post<Subject>(`/subjects/${id}/pause`, data)
    return res.data
  },

  /** Retomar la materia (B1): activa si las vencidas caben en el tope, o en regreso escalonado si no. */
  resume: async (id: string): Promise<Subject> => {
    const res = await axiosClient.post<Subject>(`/subjects/${id}/resume`, {})
    return res.data
  },
}
