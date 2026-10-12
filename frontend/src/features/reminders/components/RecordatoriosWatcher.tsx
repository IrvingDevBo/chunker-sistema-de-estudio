import { useEffect } from 'react'
import { useRecordatoriosWatcher } from '../hooks/useRecordatoriosWatcher'

/**
 * Monta el vigilante de recordatorios (hook) y renderiza el BANNER in-app.
 * Se coloca dentro de las rutas protegidas (ProtectedRoute) para estar activo
 * en toda la app con sesión. El banner es el fallback visible que funciona
 * aunque el permiso de notificaciones esté denegado.
 */
export function RecordatoriosWatcher() {
  const { banner, cerrarBanner, _forzarChequeo, recargar } = useRecordatoriosWatcher()

  // Puente SOLO para verificación automatizada: permite forzar el chequeo y la
  // recarga desde la consola sin esperar el intervalo de 20 s. No afecta al
  // uso normal (nadie llama estas funciones desde la UI).
  useEffect(() => {
    const w = window as unknown as Record<string, unknown>
    w.__chunkerRecordatorios = { forzar: _forzarChequeo, recargar }
    return () => {
      delete w.__chunkerRecordatorios
    }
  }, [_forzarChequeo, recargar])

  if (!banner) return null

  return (
    <div className="recordatorio-banner" role="alert">
      <span>{banner}</span>
      <button type="button" className="chip-x" onClick={cerrarBanner} title="Cerrar">
        ×
      </button>
    </div>
  )
}
