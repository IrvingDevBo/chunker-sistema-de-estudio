import { axiosClient } from '../../../shared/api/axiosClient'
import type { Calificacion, Card, DueCard } from '../types'

export const cardsService = {
  getByNote: async (noteId: string): Promise<Card[]> => {
    const res = await axiosClient.get<Card[]>(`/notes/${noteId}/cards`)
    return res.data
  },

  /** Fase 7.5: `metafora` es opcional (analogía que se revela tras la respuesta). */
  create: async (
    noteId: string,
    pregunta: string,
    respuesta: string,
    metafora?: string | null,
  ): Promise<Card> => {
    const res = await axiosClient.post<Card>(`/notes/${noteId}/cards`, {
      pregunta,
      respuesta,
      metafora: metafora || null,
    })
    return res.data
  },

  /**
   * Edita el contenido de una tarjeta. NO toca su agenda SM-2: el progreso de
   * repaso se conserva (mismo criterio que la reimportación). El backend sella
   * `UpdatedAt`, que es lo que cierra los reportes de la Fase 11.3.
   */
  update: async (
    id: string,
    pregunta: string,
    respuesta: string,
    metafora?: string | null,
  ): Promise<Card> => {
    const res = await axiosClient.put<Card>(`/cards/${id}`, {
      pregunta,
      respuesta,
      metafora: metafora || null,
    })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/cards/${id}`)
  },

  getDue: async (): Promise<DueCard[]> => {
    const res = await axiosClient.get<DueCard[]>('/reviews/due')
    return res.data
  },

  /** Práctica deliberada (5.4a): la cola due priorizada por lo que más se falla. */
  getDeliberate: async (): Promise<DueCard[]> => {
    const res = await axiosClient.get<DueCard[]>('/reviews/deliberate')
    return res.data
  },

  getDueCount: async (): Promise<number> => {
    const res = await axiosClient.get<number>('/reviews/due-count')
    return res.data
  },

  /** Autoevaluación: el backend aplica SM-2 y devuelve la agenda nueva. */
  review: async (cardId: string, calificacion: Calificacion): Promise<Card> => {
    const res = await axiosClient.post<Card>(`/cards/${cardId}/review`, { calificacion })
    return res.data
  },
}
