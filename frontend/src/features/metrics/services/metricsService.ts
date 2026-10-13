import { axiosClient } from '../../../shared/api/axiosClient'
import type { Metrics } from '../types'

/** Métricas estimado-vs-real de una materia/proyecto (Fase 8.4). Solo lectura. */
export const metricsService = {
  get: async (subjectId: string): Promise<Metrics> => {
    const res = await axiosClient.get<Metrics>(`/metricas/${subjectId}`)
    return res.data
  },
}
