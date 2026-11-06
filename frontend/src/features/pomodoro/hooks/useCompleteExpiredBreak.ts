import { useEffect, useState } from 'react'
import { duracionFaseMs, POMODORO_STORAGE_KEY } from './usePomodoroTimer'
import { parseSavedState } from '../savedState'
import { completeCycle } from '../utils/completeCycle'

/**
 * D8 (spec pomodoro, "Un ciclo con el descanso vencido se completa al volver"): al abrir el tablero, si hay un
 * ciclo guardado en el descanso (`sinPantalla`) cuyo descanso ya debió terminar, lo completa en el servidor sin
 * pedir nada y devuelve el aviso. El foco y la nota ya se hicieron: no debe perderse por cerrar la app a mitad
 * del descanso.
 *
 * Devuelve el mensaje a mostrar (null si no pasó nada). Si el servidor responde 409 (ya estaba cerrado), borra
 * el estado guardado sin avisar: no hay nada que el usuario deba hacer.
 */
export function useCompleteExpiredBreak(): string | null {
  const [aviso, setAviso] = useState<string | null>(null)

  useEffect(() => {
    let activo = true
    const estado = parseSavedState(localStorage.getItem(POMODORO_STORAGE_KEY))
    if (!estado || estado.phase !== 'sinPantalla') return
    if (Date.now() - estado.phaseStartMs < duracionFaseMs(estado)) return

    completeCycle(estado)
      .then(() => {
        // Queda `terminado`, como si StudyPage hubiera estado abierta: su efecto de completar solo dispara en
        // foco y sinPantalla, así que no vuelve a llamar a /complete.
        localStorage.setItem(
          POMODORO_STORAGE_KEY,
          JSON.stringify({ ...estado, phase: 'terminado', phaseStartMs: Date.now(), completed: estado.completed + 1 }),
        )
        if (activo) setAviso(`Tu bloque de ${estado.topicName} se guardó como completo.`)
      })
      .catch((err: { response?: { status?: number } }) => {
        if (err?.response?.status === 409) localStorage.removeItem(POMODORO_STORAGE_KEY)
      })
    return () => {
      activo = false
    }
  }, [])

  return aviso
}
