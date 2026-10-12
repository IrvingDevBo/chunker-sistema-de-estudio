import { axiosClient } from '../../../shared/api/axiosClient'
import type { MarkdownExport } from '../../notes/types'

/** Espejo de BitacoraEntradaDto (Fase 12.3). */
export interface BitacoraEntrada {
  sessionId: string
  fecha: string
  temaNombre: string
  minutosFoco: number
  contenido: string
  /** Solo en materias de Trabajo; null en Estudio. */
  objetivo: string | null
  logrado: boolean | null
}

/**
 * Bitácora por MATERIA (Fase 12.3). Las rutas cuelgan de la materia aunque el
 * dato viva en la sesión: se consulta "la bitácora de esta materia".
 *
 * ⏳ Pendiente futuro anotado: la palabra "bitácora" se revisará en una fase de
 * pulido (afecta a la UI, al campo `Bitacora` y a la fase `cierre`); no se
 * renombra suelta.
 */
export const bitacoraService = {
  getBySubject: async (subjectId: string): Promise<BitacoraEntrada[]> => {
    const res = await axiosClient.get<BitacoraEntrada[]>(`/subjects/${subjectId}/bitacora`)
    return res.data
  },

  getMarkdown: async (subjectId: string): Promise<MarkdownExport> => {
    const res = await axiosClient.get<MarkdownExport>(`/subjects/${subjectId}/bitacora/markdown`)
    return res.data
  },
}
