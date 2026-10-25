/** Espejo de SubjectDto / CreateSubjectDto del backend. */

/**
 * Fase 8.1: para qué se usa la materia. Decide el VOCABULARIO de la UI
 * (Materia/Tema vs. Proyecto/Tarea) y el FLUJO del ciclo en /estudiar.
 */
export type SubjectType = 'Estudio' | 'Trabajo'

/**
 * Urgencia de repaso colapsada por materia (valor congelado del backend,
 * `SuggestionUrgency.Name()`: NO se traduce — ver GLOSARIO.md sección B).
 * Solo ORDENA, no decora (D2 de ui-hub-repaso-y-mezclas): "vencido" antes que
 * "aTiempo" antes que "opcional"; "opcional" nunca se oculta.
 */
export type ReviewUrgency = 'vencido' | 'aTiempo' | 'opcional'

export interface Subject {
  id: string
  name: string
  description: string | null
  color: string | null
  createdAt: string
  type: SubjectType
  /** Espejo de SubjectDto (change ui-hub-repaso-y-mezclas, D1): repasos vencidos de la materia. */
  reviewsDue: number
  /** Próximo repaso agendado (el más cercano); null si la materia no tiene tarjetas agendadas. */
  nextReview: string | null
  reviewUrgency: ReviewUrgency
  /** Última vez que se empezó a estudiar la materia (max StartedAt de sus pomodoros); null si nunca. */
  lastActivity?: string | null
  /** Último tema estudiado (el del pomodoro de lastActivity); null si no hay pomodoros. */
  lastTopicId?: string | null
  lastTopicName?: string | null
  /**
   * URL del curso de la materia (change add-vault-export): viaja al Second Brain como course_url.
   * Null = la materia no tiene URL (en el .md la línea no aparece, nunca un valor vacío).
   */
  courseUrl?: string | null
  // B1 (spec subject-pause): estado de pausa. pausedAt no nulo = EN PAUSA; con returnPlan = EN REGRESO.
  pausedAt?: string | null
  pauseUntil?: string | null
  pauseReason?: string | null
  returnPlan?: { days: number; perDay: number } | null
}

export interface CreateSubject {
  name: string
  description?: string | null
  color?: string | null
  type?: SubjectType
}

/** Vocabulario según el tipo: mismo modelo de datos, distinto texto. */
export const vocabulario = (type: SubjectType) =>
  type === 'Trabajo'
    ? { subject: 'Proyecto', subjects: 'Proyectos', topic: 'Tarea', topics: 'Tareas', icon: '💼' }
    : { subject: 'Materia', subjects: 'Materias', topic: 'Tema', topics: 'Temas', icon: '📚' }
