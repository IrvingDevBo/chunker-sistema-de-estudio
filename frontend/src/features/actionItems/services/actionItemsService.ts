import { axiosClient } from '../../../shared/api/axiosClient'
import type { ActionItem } from '../types'

/** Servicio de actionItems por tarea/tema (Fase 8.3). */
export const actionItemsService = {
  /** `openOnly` filtra los ya resueltos (lo que se muestra en la apertura). */
  getByTopic: async (topicId: string, openOnly = false): Promise<ActionItem[]> => {
    const res = await axiosClient.get<ActionItem[]>(`/topics/${topicId}/pendientes`, {
      params: { openOnly },
    })
    return res.data
  },

  create: async (topicId: string, text: string, createdInSessionId?: string): Promise<ActionItem> => {
    const res = await axiosClient.post<ActionItem>(`/topics/${topicId}/pendientes`, {
      text,
      createdInSessionId: createdInSessionId ?? null,
    })
    return res.data
  },

  resolver: async (id: string): Promise<ActionItem> => {
    const res = await axiosClient.post<ActionItem>(`/pendientes/${id}/resolver`, {})
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/pendientes/${id}`)
  },
}
