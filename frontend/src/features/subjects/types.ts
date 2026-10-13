/** Espejo de SubjectDto / CreateSubjectDto del backend. */

/**
 * Fase 8.1: para qué se usa la materia. Decide el VOCABULARIO de la UI
 * (Materia/Tema vs. Proyecto/Tarea) y el FLUJO del ciclo en /estudiar.
 */
export type SubjectType = 'Estudio' | 'Trabajo'

export interface Subject {
  id: string
  name: string
  description: string | null
  color: string | null
  createdAt: string
  type: SubjectType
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
