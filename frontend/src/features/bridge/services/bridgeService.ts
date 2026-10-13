import { axiosClient } from '../../../shared/api/axiosClient'
import type { Bridge } from '../types'

/**
 * Puente hacia el planificador externo (Fase 10). Solo lectura: aquí no hay
 * ningún método de escritura porque el contrato es de una sola vía.
 */
export const bridgeService = {
  get: async (params?: {
    evidenciaDe?: string
    sugerenciasPara?: string
    incluirEvidencia?: boolean
    incluirSugerencias?: boolean
  }): Promise<Bridge> => {
    const res = await axiosClient.get<Bridge>('/puente', { params })
    return res.data
  },
}
