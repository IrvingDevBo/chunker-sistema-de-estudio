import { Navigate, Outlet } from 'react-router-dom'
import { RecordatoriosWatcher } from '../../reminders/components/RecordatoriosWatcher'
import { ServerStatusIndicator } from '../../system/components/ServerStatusIndicator'
import { useAuth } from '../hooks/useAuth'

/**
 * CONCEPTO: Ruta protegida (el [Authorize] del frontend).
 * Componente "guardia" de react-router: si no hay sesión, redirige a /login
 * ANTES de renderizar la pantalla privada. <Outlet /> renderiza la ruta
 * hija cuando la guardia pasa. Nota: esto es UX, no seguridad — la seguridad
 * real la impone el backend rechazando requests sin JWT válido.
 *
 * Fase 5.2: aquí se monta el <RecordatoriosWatcher> — así el vigilante de
 * recordatorios está activo en TODA la app con sesión (sea cual sea la ruta),
 * y su banner puede aparecer sobre cualquier pantalla.
 */
export function ProtectedRoute() {
  const { isAuthenticated } = useAuth()
  if (!isAuthenticated) return <Navigate to="/login" replace />
  return (
    <>
      <RecordatoriosWatcher />
      <ServerStatusIndicator />
      <Outlet />
    </>
  )
}
