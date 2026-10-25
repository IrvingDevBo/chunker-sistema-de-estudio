import { axiosClient } from '../../../shared/api/axiosClient'

/**
 * Desde dónde se importa (spec card-update-import, design D4). Decide qué pasa con una tarjeta SIN
 * marcador: desde una nota se crea en esa nota; desde una selección es error; connection crea una
 * nota nueva en el tema de conexiones.
 */
export interface CardUpdateContext {
  kind: 'note' | 'selection' | 'connection'
  noteId?: string
  subjectId?: string
  deep?: boolean
}

export interface CardUpdatePreview {
  updates: number
  creates: number
  unchanged: number
  errors: string[]
}

/** Importador "Actualizar preguntas": vista previa (no escribe) y guardado todo-o-nada. */
export const cardUpdatesService = {
  preview: async (text: string, context: CardUpdateContext): Promise<CardUpdatePreview> => {
    const res = await axiosClient.post<CardUpdatePreview>('/card-updates/preview', { text, context })
    return res.data
  },

  apply: async (text: string, context: CardUpdateContext): Promise<CardUpdatePreview> => {
    const res = await axiosClient.post<CardUpdatePreview>('/card-updates/apply', { text, context })
    return res.data
  },
}
