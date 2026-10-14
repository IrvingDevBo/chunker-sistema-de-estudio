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

export const importService = {
  /** Round-trip: sube el CONTENIDO de los .md (pegado o leído de archivos). */
  importMarkdown: async (files: ImportFile[]): Promise<ImportSummary> => {
    const res = await axiosClient.post<ImportSummary>('/import/markdown', { files })
    return res.data
  },
}
