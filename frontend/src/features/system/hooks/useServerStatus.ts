import { useEffect, useState } from 'react'
import { systemService } from '../services/systemService'

/**
 * Hace ping a /health cada ~10 s y reporta si el servidor está vivo (Fase 5.6d).
 * Útil sobre todo en desarrollo o justo tras un apagado: en el modo unificado,
 * si el servidor cae la web tampoco carga.
 */
export function useServerStatus() {
  const [online, setOnline] = useState<boolean | null>(null)

  useEffect(() => {
    let activo = true
    const revisar = async () => {
      const ok = await systemService.health()
      if (activo) setOnline(ok)
    }
    void revisar()
    const id = setInterval(revisar, 10_000)
    return () => {
      activo = false
      clearInterval(id)
    }
  }, [])

  return online
}
