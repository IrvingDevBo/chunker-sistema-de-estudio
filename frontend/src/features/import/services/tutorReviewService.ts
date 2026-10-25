import { axiosClient } from '../../../shared/api/axiosClient'

export interface TutorReview {
  prompt: string
}

/**
 * "Revisar con IA" (spec ai-tutor-review): trae el texto que el usuario copia al portapapeles y pega
 * en la IA externa. El de una nota incluye su Recurso y sus tarjetas; el de una selección, solo los
 * recursos de las notas implicadas.
 */
export const tutorReviewService = {
  forNote: async (noteId: string): Promise<TutorReview> => {
    const res = await axiosClient.get<TutorReview>(`/notes/${noteId}/tutor-review`)
    return res.data
  },

  forSelection: async (cardIds: string[]): Promise<TutorReview> => {
    const res = await axiosClient.post<TutorReview>('/tutor-review', { cardIds })
    return res.data
  },

  /**
   * Prompt de conexión (A2f): con temas, conexión entre ellos; sin temas (null), búsqueda profunda de
   * la materia.
   */
  connectionPrompt: async (subjectId: string, topicIds: string[] | null): Promise<TutorReview> => {
    const res = await axiosClient.post<TutorReview>(`/subjects/${subjectId}/connection-prompt`, { topicIds })
    return res.data
  },
}
