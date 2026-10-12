import { axiosClient } from '../../../shared/api/axiosClient'
import type { Puente } from '../types'

/**
 * Puente hacia el planificador externo (Fase 10). Solo lectura: aquí no hay
 * ningún método de escritura porque el contrato es de una sola vía.
 */
export const puenteService = {
  get: async (params?: {
    evidenciaDe?: string
    sugerenciasPara?: string
    incluirEvidencia?: boolean
    incluirSugerencias?: boolean
  }): Promise<Puente> => {
    const res = await axiosClient.get<Puente>('/puente', { params })
    return res.data
  },
}
