/** Espejo de ReviewMixDto/CreateReviewMixDto: una mezcla guardada de materias. */
export interface ReviewMix {
  id: string
  name: string
  subjectIds: string[]
}

export interface CreateReviewMix {
  name: string
  subjectIds: string[]
}
