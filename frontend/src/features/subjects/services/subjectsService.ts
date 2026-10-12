import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateSubject, Subject, TipoMateria } from '../types'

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
    data: { nombre: string; descripcion?: string | null; color?: string | null; tipo?: TipoMateria },
  ): Promise<Subject> => {
    const res = await axiosClient.put<Subject>(`/subjects/${id}`, data)
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/subjects/${id}`)
  },
}
