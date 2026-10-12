import { axiosClient } from '../../../shared/api/axiosClient'
import type {
  CrearRonda,
  GuardarRespuesta,
  RondaDetalle,
  RondaMarkdown,
  RondaResumen,
} from '../types'

/** Servicio de rondas de práctica (Fase 6.2/6.3/6.5). */
export const rondasService = {
  /** Crea una ronda y devuelve sus tarjetas ya ordenadas. */
  crear: async (dto: CrearRonda): Promise<RondaDetalle> => {
    const res = await axiosClient.post<RondaDetalle>('/rondas', dto)
    return res.data
  },

  /** Historial de rondas. */
  list: async (): Promise<RondaResumen[]> => {
    const res = await axiosClient.get<RondaResumen[]>('/rondas')
    return res.data
  },

  /** Detalle de una ronda. */
  get: async (id: string): Promise<RondaDetalle> => {
    const res = await axiosClient.get<RondaDetalle>(`/rondas/${id}`)
    return res.data
  },

  /** La última ronda abierta para retomar; null si no hay (204). */
  getAbierta: async (): Promise<RondaDetalle | null> => {
    const res = await axiosClient.get<RondaDetalle>('/rondas/abierta')
    // 204 No Content → axios entrega data vacía; se normaliza a null.
    return res.status === 204 || !res.data ? null : res.data
  },

  /** Guarda mi respuesta (y auto-marcado opcional) a una tarjeta. */
  guardarRespuesta: async (id: string, dto: GuardarRespuesta): Promise<void> => {
    await axiosClient.post(`/rondas/${id}/respuestas`, dto)
  },

  /** Cierra la ronda (queda lista para evaluar). */
  cerrar: async (id: string): Promise<RondaDetalle> => {
    const res = await axiosClient.post<RondaDetalle>(`/rondas/${id}/cerrar`, {})
    return res.data
  },

  /**
   * Markdown de la ronda para pegar a Claude. Con conPrompt (Fase 11.4) el
   * texto viene precedido por el prompt de evaluación: un solo pegado lleva
   * instrucciones + ronda.
   */
  getMarkdown: async (id: string, conPrompt = false): Promise<RondaMarkdown> => {
    const res = await axiosClient.get<RondaMarkdown>(`/rondas/${id}/markdown`, {
      params: conPrompt ? { conPrompt: true } : undefined,
    })
    return res.data
  },
}
