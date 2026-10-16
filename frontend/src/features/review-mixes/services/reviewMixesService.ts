import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateReviewMix, ReviewMix } from '../types'

/**
 * Servicio de mezclas guardadas (`/api/review-mixes`, change
 * datos-por-materia-y-mezcla-de-repaso). Atajo SECUNDARIO sobre la cola
 * global: una mezcla es solo "qué materias entran" (D4/D5 de
 * ui-hub-repaso-y-mezclas).
 */
export const reviewMixesService = {
  getAll: async (): Promise<ReviewMix[]> => {
    const res = await axiosClient.get<ReviewMix[]>('/review-mixes')
    return res.data
  },

  create: async (data: CreateReviewMix): Promise<ReviewMix> => {
    const res = await axiosClient.post<ReviewMix>('/review-mixes', data)
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/review-mixes/${id}`)
  },
}
