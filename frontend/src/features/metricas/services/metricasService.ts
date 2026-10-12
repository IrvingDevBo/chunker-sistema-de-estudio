import { axiosClient } from '../../../shared/api/axiosClient'
import type { Metricas } from '../types'

/** Métricas estimado-vs-real de una materia/proyecto (Fase 8.4). Solo lectura. */
export const metricasService = {
  get: async (subjectId: string): Promise<Metricas> => {
    const res = await axiosClient.get<Metricas>(`/metricas/${subjectId}`)
    return res.data
  },
}
