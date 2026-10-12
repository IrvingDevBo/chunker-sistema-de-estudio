import { axiosClient } from '../../../shared/api/axiosClient'
import type { EstadoGoogle, ResumenSincronizacion } from '../types'

/** Puente con Google Calendar (Fase 9). Una sola vía: Chunker escribe, no lee. */
export const googleService = {
  getEstado: async (): Promise<EstadoGoogle> => {
    const res = await axiosClient.get<EstadoGoogle>('/google/estado')
    return res.data
  },

  /**
   * Devuelve la URL de consentimiento. El navegador debe NAVEGAR ahí
   * (location.href), no pedirla por XHR: es una pantalla de Google, no una API.
   */
  getUrlConexion: async (): Promise<string> => {
    const res = await axiosClient.get<{ url: string }>('/google/conectar')
    return res.data.url
  },

  desconectar: async (): Promise<void> => {
    await axiosClient.post('/google/desconectar', {})
  },

  sincronizar: async (): Promise<ResumenSincronizacion> => {
    const res = await axiosClient.post<ResumenSincronizacion>('/google/sincronizar', {})
    return res.data
  },

  setEnvioNocturno: async (activo: boolean): Promise<EstadoGoogle> => {
    const res = await axiosClient.post<EstadoGoogle>('/google/envio-nocturno', { activo })
    return res.data
  },
}
