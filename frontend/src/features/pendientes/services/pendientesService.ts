import { axiosClient } from '../../../shared/api/axiosClient'
import type { Pendiente } from '../types'

/** Servicio de pendientes por tarea/tema (Fase 8.3). */
export const pendientesService = {
  /** `soloAbiertos` filtra los ya resueltos (lo que se muestra en la apertura). */
  getByTopic: async (topicId: string, soloAbiertos = false): Promise<Pendiente[]> => {
    const res = await axiosClient.get<Pendiente[]>(`/topics/${topicId}/pendientes`, {
      params: { abiertos: soloAbiertos },
    })
    return res.data
  },

  create: async (topicId: string, texto: string, creadoEnSesionId?: string): Promise<Pendiente> => {
    const res = await axiosClient.post<Pendiente>(`/topics/${topicId}/pendientes`, {
      texto,
      creadoEnSesionId: creadoEnSesionId ?? null,
    })
    return res.data
  },

  resolver: async (id: string): Promise<Pendiente> => {
    const res = await axiosClient.post<Pendiente>(`/pendientes/${id}/resolver`, {})
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/pendientes/${id}`)
  },
}
