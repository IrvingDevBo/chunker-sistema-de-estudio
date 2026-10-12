import { tokenStorage } from '../../../shared/api/axiosClient'

/**
 * Servicio de sistema (Fase 5.6d). /health y /admin viven en la RAÍZ del
 * origen (no bajo /api), así que se llaman con fetch a ruta relativa —
 * funciona en desarrollo (por el proxy de Vite) y en el modo unificado
 * (mismo origen).
 */
export const systemService = {
  /** ¿Está vivo el servidor? /health es anónimo. */
  health: async (): Promise<boolean> => {
    try {
      const res = await fetch('/health', { cache: 'no-store' })
      return res.ok
    } catch {
      return false
    }
  },

  /** Apaga el servidor (requiere sesión). Solo apaga; reencender es fuera de la web. */
  shutdown: async (): Promise<void> => {
    await fetch('/admin/shutdown', {
      method: 'POST',
      headers: { Authorization: `Bearer ${tokenStorage.get() ?? ''}` },
    })
  },
}
