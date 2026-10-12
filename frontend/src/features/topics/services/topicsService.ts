import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateTopic, Topic } from '../types'

/** Servicio de temas: rutas anidadas bajo la materia (jerarquía del chunking). */
export const topicsService = {
  getBySubject: async (subjectId: string): Promise<Topic[]> => {
    const res = await axiosClient.get<Topic[]>(`/subjects/${subjectId}/topics`)
    return res.data
  },

  create: async (subjectId: string, data: CreateTopic): Promise<Topic> => {
    const res = await axiosClient.post<Topic>(`/subjects/${subjectId}/topics`, data)
    return res.data
  },

  /**
   * Edita un tema. La DIFICULTAD es la que alimenta el "hard-start" de la
   * Fase 5.4 (empezar por lo difícil): sin esta pantalla el campo existía en
   * la BD y la API pero nada lo escribía — hueco corregido en v0.5.4.
   */
  update: async (
    id: string,
    nombre: string,
    dificultad: number | null,
    tiempoEstimadoMin: number | null = null,
  ): Promise<Topic> => {
    const res = await axiosClient.put<Topic>(`/topics/${id}`, { nombre, dificultad, tiempoEstimadoMin })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/topics/${id}`)
  },
}
