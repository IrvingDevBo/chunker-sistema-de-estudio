import { useEffect } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useRemindersWatcher } from '../hooks/useRemindersWatcher'

/**
 * Monta el vigilante de recordatorios (hook) y renderiza el BANNER in-app.
 * Se coloca dentro de las rutas protegidas (ProtectedRoute) para estar activo
 * en toda la app con sesión. El banner es el fallback visible que funciona
 * aunque el permiso de notificaciones esté denegado.
 */
export function RemindersWatcher() {
  const navigate = useNavigate()
  const { banner, closeBanner, _forceCheck, reload } = useRemindersWatcher((to) => navigate(to))

  // Puente SOLO para verificación automatizada: permite forzar el chequeo y la
  // recarga desde la consola sin esperar el intervalo de 20 s. No afecta al
  // uso normal (nadie llama estas funciones desde la UI).
  useEffect(() => {
    const w = window as unknown as Record<string, unknown>
    w.__chunkerReminders = { forzar: _forceCheck, reload }
    return () => {
      delete w.__chunkerReminders
    }
  }, [_forceCheck, reload])

  if (!banner) return null

  return (
    <div className="recordatorio-banner" role="alert">
      <Link to={banner.to} onClick={closeBanner}>{banner.message}</Link>
      <button type="button" className="chip-x" onClick={closeBanner} title="Cerrar">
        ×
      </button>
    </div>
  )
}
