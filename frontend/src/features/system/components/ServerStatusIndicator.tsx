import { useServerStatus } from '../hooks/useServerStatus'

/**
 * Indicador flotante del estado del servidor (Fase 5.6d): un punto verde
 * (vivo) / rojo (caído) fijo en una esquina. Se monta en ProtectedRoute para
 * estar presente en toda la app con sesión.
 */
export function ServerStatusIndicator() {
  const online = useServerStatus()
  if (online === null) return null // aún sin primer ping: no mostrar nada

  return (
    <div className={`server-status ${online ? 'online' : 'offline'}`} title={online ? 'Servidor activo' : 'Servidor caído'}>
      <span className="server-dot" />
      {online ? 'servidor activo' : 'servidor caído'}
    </div>
  )
}
