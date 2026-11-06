import { useCallback, useEffect, useRef, useState } from 'react'
import { plansService } from '../../plans/services/plansService'
import { remindersService } from '../services/remindersService'
import type { Reminder } from '../types'

/** Mensaje de cada tipo de señal (el "por qué" del curso va incluido). */
function messageOf(reminder: Reminder): string {
  return reminder.type === 'RepasoNocturno'
    ? '🌙 Hora de tu repaso antes de dormir. Repasar ahora ayuda a consolidar mientras duermes.'
    : '🍅 Es tu hora de estudiar. No pienses en la meta: pon el timer y empieza.'
}

/**
 * D16 (flujos-diarios-completos): a dónde lleva cada recordatorio al pulsarlo. El de repaso nocturno, al repaso; el de
 * sesión diaria, al setup de estudio con el primer tema del plan de hoy elegido (o sin elegir si no hay plan).
 */
async function destinoDe(reminder: Reminder): Promise<string> {
  if (reminder.type === 'RepasoNocturno') return '/mezclas'
  try {
    const plan = await plansService.getToday()
    const item = plan?.items.find((i) => i.subjectId && i.topicId)
    if (item) return `/estudiar?subject=${item.subjectId}&topic=${item.topicId}`
  } catch {
    // Sin plan consultable, se cae al setup sin elegir: el aviso no debe fallar por esto.
  }
  return '/estudiar'
}

function localTimeHHmm(): string {
  const d = new Date()
  return `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`
}

function todayKey(): string {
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
 * OJO, LIMITACIÓN (documentada, no oculta): esto solo dispara con la pestaña
 * abierta — el JS corre en el cliente. Para recordatorios con la app cerrada
 * hace falta el disparo SERVER-SIDE de la sub-fase 5.6c (BackgroundService).
 */
export function useRemindersWatcher(navigate: (to: string) => void = (to) => window.location.assign(to)) {
  const [banner, setBanner] = useState<{ message: string; to: string } | null>(null)
  // `navigate` cambia en cada render del llamador; un ref evita reiniciar el intervalo por eso.
  const navigateRef = useRef(navigate)
  navigateRef.current = navigate
  const [permission, setPermission] = useState<NotificationPermission>(
    typeof Notification !== 'undefined' ? Notification.permission : 'denied',
  )

  const remindersRef = useRef<Reminder[]>([])
  const firedRef = useRef<Set<string>>(new Set())

  const reload = useCallback(async () => {
    try {
      remindersRef.current = await remindersService.getAll()
    } catch {
      // Sin sesión o backend caído: el vigilante simplemente no dispara.
      remindersRef.current = []
    }
  }, [])

  const requestPermission = useCallback(async () => {
    if (typeof Notification === 'undefined') return
    const p = await Notification.requestPermission()
    setPermission(p)
  }, [])

  const fireIfDue = useCallback(() => {
    const now = localTimeHHmm()
    for (const r of remindersRef.current) {
      if (!r.isActive) continue
      if (r.time !== now) continue
      // Una vez por día por recordatorio.
      const key = `${r.id}:${todayKey()}:${now}`
      if (firedRef.current.has(key)) continue
      firedRef.current.add(key)

      const msg = messageOf(r)
      // El destino puede requerir consultar el plan de hoy: se resuelve y recién entonces se avisa.
      void destinoDe(r).then((to) => {
        // Notificación del sistema si hay permiso; el banner in-app va siempre.
        if (typeof Notification !== 'undefined' && Notification.permission === 'granted') {
          try {
            const n = new Notification('Chunker', { body: msg })
            n.onclick = () => {
              window.focus()
              navigateRef.current(to)
            }
          } catch {
            /* algunos navegadores exigen service worker; el banner cubre el caso */
          }
        }
        setBanner({ message: msg, to })
      })
    }
  }, [])

  useEffect(() => {
    void reload()
    // Cada 20 s: revisar la hora. Además se recargan los recordatorios cada
    // ~5 min para tomar cambios hechos en /ajustes sin recargar la página.
    const idCheck = setInterval(fireIfDue, 20_000)
    const idReload = setInterval(reload, 300_000)
    return () => {
      clearInterval(idCheck)
      clearInterval(idReload)
    }
  }, [reload, fireIfDue])

  return {
    banner,
    closeBanner: () => setBanner(null),
    permission,
    requestPermission,
    reload,
    /** Solo para pruebas: fuerza el chequeo ahora (evita esperar 20 s). */
    _forceCheck: fireIfDue,
  }
}
