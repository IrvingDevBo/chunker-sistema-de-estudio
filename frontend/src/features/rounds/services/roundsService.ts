import { axiosClient } from '../../../shared/api/axiosClient'
import type {
  CreateRound,
  SaveAnswer,
  RoundDetail,
  RoundMarkdown,
  RoundSummary,
} from '../types'

/** Servicio de rondas de práctica (Fase 6.2/6.3/6.5). */
export const roundsService = {
  /** Crea una ronda y devuelve sus tarjetas ya ordenadas. */
  create: async (dto: CreateRound): Promise<RoundDetail> => {
    const res = await axiosClient.post<RoundDetail>('/rondas', dto)
    return res.data
  },

  /** Historial de rondas. */
  list: async (): Promise<RoundSummary[]> => {
    const res = await axiosClient.get<RoundSummary[]>('/rondas')
    return res.data
  },

  /** Detalle de una ronda. */
  get: async (id: string): Promise<RoundDetail> => {
    const res = await axiosClient.get<RoundDetail>(`/rondas/${id}`)
    return res.data
  },

  /** La última ronda abierta para retomar; null si no hay (204). */
  getOpen: async (): Promise<RoundDetail | null> => {
    const res = await axiosClient.get<RoundDetail>('/rondas/abierta')
    // 204 No Content → axios entrega data vacía; se normaliza a null.
    return res.status === 204 || !res.data ? null : res.data
  },

  /** Guarda mi respuesta (y auto-marcado opcional) a una tarjeta. */
  saveAnswer: async (id: string, dto: SaveAnswer): Promise<void> => {
    await axiosClient.post(`/rondas/${id}/respuestas`, dto)
  },

  /** Cierra la ronda (queda lista para evaluar). */
  close: async (id: string): Promise<RoundDetail> => {
    const res = await axiosClient.post<RoundDetail>(`/rondas/${id}/cerrar`, {})
    return res.data
  },

  /** "Practicar de nuevo" (A2g): nueva ronda Selection barajada con las tarjetas vivas de esta. */
  repeat: async (id: string): Promise<RoundDetail> => {
    const res = await axiosClient.post<RoundDetail>(`/rondas/${id}/repetir`, {})
    return res.data
  },

  /**
   * Markdown de la ronda para pegar a Claude. Con withPrompt (Fase 11.4) el
   * texto viene precedido por el prompt de evaluación: un solo pegado lleva
   * instrucciones + ronda.
   */
  getMarkdown: async (id: string, withPrompt = false): Promise<RoundMarkdown> => {
    const res = await axiosClient.get<RoundMarkdown>(`/rondas/${id}/markdown`, {
      params: withPrompt ? { withPrompt: true } : undefined,
    })
    return res.data
  },
}
