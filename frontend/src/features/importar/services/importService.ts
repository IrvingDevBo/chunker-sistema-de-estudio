import { axiosClient } from '../../../shared/api/axiosClient'

export interface ImportFile {
  nombre: string
  contenido: string
}

export interface ImportFileResult {
  nombre: string
  estado: 'actualizada' | 'sin-cambios' | 'sin-id' | 'no-encontrada' | 'error'
  detalle: string | null
  tarjetasAgregadas: number
  tarjetasActualizadas: number
}

export interface ImportSummary {
  notasActualizadas: number
  tarjetasAgregadas: number
  tarjetasActualizadas: number
  conflictos: number
  archivos: ImportFileResult[]
}

export const importService = {
  /** Round-trip: sube el CONTENIDO de los .md (pegado o leído de archivos). */
  importMarkdown: async (archivos: ImportFile[]): Promise<ImportSummary> => {
    const res = await axiosClient.post<ImportSummary>('/import/markdown', { archivos })
    return res.data
  },
}
