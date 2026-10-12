import { useCallback, useEffect, useRef, useState } from 'react'
import { remindersService } from '../services/remindersService'
import type { Reminder } from '../types'

/** Mensaje de cada tipo de señal (el "por qué" del curso va incluido). */
function mensajeDe(reminder: Reminder): string {
  return reminder.tipo === 'RepasoNocturno'
    ? '🌙 Hora de tu repaso antes de dormir. Repasar ahora ayuda a consolidar mientras duermes.'
    : '🍅 Es tu hora de estudiar. No pienses en la meta: pon el timer y empieza.'
}

function horaLocalHHmm(): string {
  const d = new Date()
  return `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`
}

function claveHoy(): string {
  const d = new Date()
  return `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`
}

/**
 * CONCEPTO (Fase 5.2b): vigilante de recordatorios en el CLIENTE.
 *
 * FUNDAMENTO PEDAGÓGICO: implementa la "señal (cue)" del modelo de hábitos del
 * curso (ficha 13): a la hora fija, avisa. El tiempo se vuelve el disparador
 * del hábito de estudiar/repasar.
 *
 * CONCEPTO TÉCNICO: usa la Web Notifications API NATIVA (igual que la Web
 * Speech API del dictado — cero librerías). Cada ~20 s compara la hora actual
 * con las horas configuradas; al coincidir dispara UNA vez por día (un ref
 * recuerda qué ya se disparó) la notificación del sistema (si hay permiso) y
 * SIEMPRE un banner in-app (fallback visible aunque el permiso esté denegado).
 *
 * ⚠️ LIMITACIÓN (documentada, no oculta): esto solo dispara con la pestaña
 * abierta — el JS corre en el cliente. Para recordatorios con la app cerrada
 * hace falta el disparo SERVER-SIDE de la sub-fase 5.6c (BackgroundService).
 */
export function useRecordatoriosWatcher() {
  const [banner, setBanner] = useState<string | null>(null)
  const [permiso, setPermiso] = useState<NotificationPermission>(
    typeof Notification !== 'undefined' ? Notification.permission : 'denied',
  )

  const remindersRef = useRef<Reminder[]>([])
  const disparadosRef = useRef<Set<string>>(new Set())

  const recargar = useCallback(async () => {
    try {
      remindersRef.current = await remindersService.getAll()
    } catch {
      // Sin sesión o backend caído: el vigilante simplemente no dispara.
      remindersRef.current = []
    }
  }, [])

  const pedirPermiso = useCallback(async () => {
    if (typeof Notification === 'undefined') return
    const p = await Notification.requestPermission()
    setPermiso(p)
  }, [])

  const dispararSiToca = useCallback(() => {
    const ahora = horaLocalHHmm()
    for (const r of remindersRef.current) {
      if (!r.activo) continue
      if (r.hora !== ahora) continue
      // Una vez por día por recordatorio.
      const clave = `${r.id}:${claveHoy()}:${ahora}`
      if (disparadosRef.current.has(clave)) continue
      disparadosRef.current.add(clave)

      const msg = mensajeDe(r)
      // Notificación del sistema si hay permiso; el banner in-app va siempre.
      if (typeof Notification !== 'undefined' && Notification.permission === 'granted') {
        try {
          new Notification('Chunker', { body: msg })
        } catch {
          /* algunos navegadores exigen service worker; el banner cubre el caso */
        }
      }
      setBanner(msg)
    }
  }, [])

  useEffect(() => {
    void recargar()
    // Cada 20 s: revisar la hora. Además se recargan los recordatorios cada
    // ~5 min para tomar cambios hechos en /ajustes sin recargar la página.
    const idCheck = setInterval(dispararSiToca, 20_000)
    const idReload = setInterval(recargar, 300_000)
    return () => {
      clearInterval(idCheck)
      clearInterval(idReload)
    }
  }, [recargar, dispararSiToca])

  return {
    banner,
    cerrarBanner: () => setBanner(null),
    permiso,
    pedirPermiso,
    recargar,
    /** Solo para pruebas: fuerza el chequeo ahora (evita esperar 20 s). */
    _forzarChequeo: dispararSiToca,
  }
}
