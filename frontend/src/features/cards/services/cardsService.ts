import { axiosClient } from '../../../shared/api/axiosClient'
import type { Grade, Card, DueCard, NextReview, PracticeCardState, ScheduleSnapshot } from '../types'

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
      question: pregunta,
      answer: respuesta,
      metaphor: metafora || null,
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
      question: pregunta,
      answer: respuesta,
      metaphor: metafora || null,
    })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/cards/${id}`)
  },

  /**
   * Cola de hoy. Sin `subjectIds` es la cola global barajada (vía recomendada,
   * D7 del change archivado). Con `subjectIds` queda acotada a esas materias
   * (D4/D7 de ui-hub-repaso-y-mezclas: lanzar una mezcla o "Repasar esta
   * materia" es el mismo filtro, solo cambia cuántas materias entran).
   */
  getDue: async (subjectIds?: string[], topicIds?: string[], continueReturn?: boolean, limit?: number): Promise<DueCard[]> => {
    const subjects = subjectIds && subjectIds.length > 0 ? subjectIds.join(',') : undefined
    // Cierre guiado de ronda: `topics` acota además por tema (intersección con materias en el backend).
    const topics = topicIds && topicIds.length > 0 ? topicIds.join(',') : undefined
    // B1 (regreso escalonado): continueReturn pide la tanda SIGUIENTE de las materias en regreso.
    const res = await axiosClient.get<DueCard[]>('/reviews/due', {
      params: { subjects, topics, continueReturn: continueReturn || undefined, limit },
    })
    return res.data
  },

  /** Práctica deliberada (5.4a): la cola due priorizada por lo que más se falla. */
  getDeliberate: async (): Promise<DueCard[]> => {
    const res = await axiosClient.get<DueCard[]>('/reviews/deliberate')
    return res.data
  },

  /** D7: próximo vencimiento (fecha y cuántas vencen ese día). null si no hay tarjetas aprobadas con agenda futura. */
  getNext: async (): Promise<NextReview | null> => {
    const res = await axiosClient.get<NextReview>('/reviews/next')
    return res.status === 204 || !res.data ? null : res.data
  },

  getDueCount: async (): Promise<number> => {
    const res = await axiosClient.get<number>('/reviews/due-count')
    return res.data
  },

  /** Autoevaluación: el backend aplica SM-2 y devuelve la agenda nueva. */
  review: async (cardId: string, grade: Grade): Promise<Card> => {
    const res = await axiosClient.post<Card>(`/cards/${cardId}/review`, { grade })
    return res.data
  },

  /**
   * D1: deshace la última calificación (ventana de 60 s en el servidor). Borra el log y restaura la agenda
   * previa que devolvió `review`. 409 si ya no se puede.
   */
  undoReview: async (cardId: string, body: { reviewLogId: string; previous: ScheduleSnapshot }): Promise<Card> => {
    const res = await axiosClient.post<Card>(`/cards/${cardId}/review/undo`, body)
    return res.data
  },

  /**
   * Marca "revisar" (A2e, spec ai-tutor-review): pone o quita la marca. NO toca la agenda ni la
   * calificación; el backend tampoco toca UpdatedAt (marcar no es editar).
   */
  setReviewRequest: async (cardId: string, requested: boolean): Promise<Card> => {
    const res = await axiosClient.put<Card>(`/cards/${cardId}/review-request`, { requested })
    return res.data
  },

  /** D5: estado por tarjeta de TODAS las notas de un tema (vista por tema del mapa, SIN la respuesta). */
  getPracticeStateByTopic: async (topicId: string): Promise<PracticeCardState[]> => {
    const res = await axiosClient.get<PracticeCardState[]>(`/topics/${topicId}/cards/practice-state`)
    return res.data
  },

  /** Estado por tarjeta de una nota para elegirlas en una práctica (SIN la respuesta). */
  getPracticeState: async (noteId: string): Promise<PracticeCardState[]> => {
    const res = await axiosClient.get<PracticeCardState[]>(`/notes/${noteId}/cards/practice-state`)
    return res.data
  },
}
