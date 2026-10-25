/** Un tema dentro de una mezcla de temas, con su materia (A1b, spec scoped-review). */
export interface ReviewMixTopic {
  topicId: string
  topicName: string
  subjectName: string
}

/** Espejo de ReviewMixDto: una mezcla guardada, de materias XOR de temas. */
export interface ReviewMix {
  id: string
  name: string
  subjectIds: string[]
  /** A1b: si es una mezcla de temas, cada tema con su materia. Vacío en las mezclas de materias. */
  topics?: ReviewMixTopic[]
}

/** Espejo de CreateReviewMixDto: materias XOR temas (exactamente una lista con ids). */
export interface CreateReviewMix {
  name: string
  subjectIds?: string[]
  topicIds?: string[]
}
