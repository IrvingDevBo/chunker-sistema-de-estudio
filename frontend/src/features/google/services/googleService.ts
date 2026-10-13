import { axiosClient } from '../../../shared/api/axiosClient'
import type { GoogleStatus, SyncSummary } from '../types'

/** Puente con Google Calendar (Fase 9). Una sola vía: Chunker escribe, no lee. */
export const googleService = {
  getStatus: async (): Promise<GoogleStatus> => {
    const res = await axiosClient.get<GoogleStatus>('/google/estado')
    return res.data
  },

  /**
   * Devuelve la URL de consentimiento. El navegador debe NAVEGAR ahí
   * (location.href), no pedirla por XHR: es una pantalla de Google, no una API.
   */
  getConnectUrl: async (): Promise<string> => {
    const res = await axiosClient.get<{ url: string }>('/google/conectar')
    return res.data.url
  },

  disconnect: async (): Promise<void> => {
    await axiosClient.post('/google/desconectar', {})
  },

  sync: async (): Promise<SyncSummary> => {
    const res = await axiosClient.post<SyncSummary>('/google/sincronizar', {})
    return res.data
  },

  setNightlyDispatch: async (isActive: boolean): Promise<GoogleStatus> => {
    const res = await axiosClient.post<GoogleStatus>('/google/envio-nocturno', { isActive })
    return res.data
  },
}
