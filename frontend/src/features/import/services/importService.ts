import { axiosClient } from '../../../shared/api/axiosClient'

export interface ImportFile {
  name: string
  content: string
}

export interface ImportFileResult {
  name: string
  status: 'actualizada' | 'sin-cambios' | 'sin-id' | 'id-invalido' | 'no-encontrada' | 'error'
  detail: string | null
  cardsAdded: number
  cardsUpdated: number
}

export interface ImportSummary {
  notesUpdated: number
  cardsAdded: number
  cardsUpdated: number
  conflicts: number
  files: ImportFileResult[]
}

/**
 * QUÉ: resumen de la carga en bloque de un curso (Materia → Tema → Nota → Tarjeta).
 * POR QUÉ: es la vía nueva, separada del round-trip; el backend SIEMPRE responde 200
 * y la UI distingue éxito/rechazo por `accepted`/`rejectionReason`, NO por el status
 * code (un curso mal formado se rechaza como dato, no como error HTTP).
 */
export interface CourseImportSummary {
  subjectName: string
  subjectReused: boolean
  topicsCreated: number
  notesCreated: number
  cardsCreated: number
  rejectionReason: string | null
  accepted: boolean
}

export const importService = {
  /** Round-trip: sube el CONTENIDO de los .md (pegado o leído de archivos). */
  importMarkdown: async (files: ImportFile[]): Promise<ImportSummary> => {
    const res = await axiosClient.post<ImportSummary>('/import/markdown', { files })
    return res.data
  },

  /**
   * QUÉ: carga en bloque de un curso estudiado offline (backdating del primer repaso).
   * POR QUÉ: crea la jerarquía completa a partir de UN .md jerárquico; es distinto del
   * round-trip (que reconcilia notas existentes por GUID). Manda solo el contenido,
   * mismo patrón copiar/pegar que importMarkdown (sin acceso al vault).
   */
  importCourse: async (content: string, subjectId?: string): Promise<CourseImportSummary> => {
    const res = await axiosClient.post<CourseImportSummary>('/import/course', { content, subjectId })
    return res.data
  },
}
