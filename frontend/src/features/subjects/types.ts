/** Espejo de SubjectDto / CreateSubjectDto del backend. */

/**
 * Fase 8.1: para qué se usa la materia. Decide el VOCABULARIO de la UI
 * (Materia/Tema vs. Proyecto/Tarea) y el FLUJO del ciclo en /estudiar.
 */
export type TipoMateria = 'Estudio' | 'Trabajo'

export interface Subject {
  id: string
  nombre: string
  descripcion: string | null
  color: string | null
  createdAt: string
  tipo: TipoMateria
}

export interface CreateSubject {
  nombre: string
  descripcion?: string | null
  color?: string | null
  tipo?: TipoMateria
}

/** Vocabulario según el tipo: mismo modelo de datos, distinto texto. */
export const vocabulario = (tipo: TipoMateria) =>
  tipo === 'Trabajo'
    ? { materia: 'Proyecto', materias: 'Proyectos', tema: 'Tarea', temas: 'Tareas', icono: '💼' }
    : { materia: 'Materia', materias: 'Materias', tema: 'Tema', temas: 'Temas', icono: '📚' }
