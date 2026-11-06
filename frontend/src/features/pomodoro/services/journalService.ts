import { axiosClient } from '../../../shared/api/axiosClient'
import type { MarkdownExport } from '../../notes/types'

/** Espejo de JournalEntryDto (Fase 12.3). */
export interface JournalEntry {
  sessionId: string
  date: string
  topicName: string
  focusMinutes: number
  content: string
  /** Solo en materias de Trabajo; null en Estudio. */
  goal: string | null
  achieved: boolean | null
  /** D17: estado persistido de la sesión; 'Incompleto' se muestra como "interrumpido". */
  status?: string | null
}

/**
 * Bitácora por MATERIA (Fase 12.3). Las rutas cuelgan de la materia aunque el
 * dato viva en la sesión: se consulta "la bitácora de esta materia".
 *
 * Los nombres de ruta (`/bitacora`) se conservan: son parte de la URL, no del
 * código. La palabra "Bitácora" de la UI también se conserva.
 */
export const journalService = {
  getBySubject: async (subjectId: string): Promise<JournalEntry[]> => {
    const res = await axiosClient.get<JournalEntry[]>(`/subjects/${subjectId}/bitacora`)
    return res.data
  },

  getMarkdown: async (subjectId: string): Promise<MarkdownExport> => {
    const res = await axiosClient.get<MarkdownExport>(`/subjects/${subjectId}/bitacora/markdown`)
    return res.data
  },
}
