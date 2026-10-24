import { useState } from 'react'
import type { PomodoroState } from '../types'
import { PauseIcon } from '../../../shared/icons'

interface Props {
  estado: PomodoroState
  /** Reanudar llamó al servidor y decidió qué sigue (ver StudyPage). */
  onReanudar: () => Promise<void>
}

/**
 * Tarea 3.9 (design.md D6): pantalla de la fase `pausado`. UI mínima a
 * propósito: el reloj está DETENIDO (no hay nada que mostrar que avance) y la
 * única acción posible es reanudar — a diferencia de `esperandoNota`/`cierre`,
 * aquí no hay contenido pedagógico que escribir, es solo una pausa.
 *
 * POR QUÉ no calcula nada de tiempo aquí: la decisión de si el límite del
 * servidor ya venció (y por lo tanto no corresponde reanudar el timer sino
 * ir a resolver un pendiente) la toma el servidor en /resume, no el reloj
 * local — ver `evaluarReanudacion` en pendingFlow.ts, usada por StudyPage.
 */
export function PausedPhase({ estado, onReanudar }: Props) {
  const [reanudando, setReanudando] = useState(false)

  async function reanudar() {
    setReanudando(true)
    try {
      await onReanudar()
    } finally {
      setReanudando(false)
    }
  }

  return (
    <div className="fase fase-pausado">
      <p className="fase-etiqueta"><PauseIcon className="icon" aria-hidden="true" /> Pausado — {estado.subjectName} · {estado.topicName}</p>
      <p className="muted">
        El reloj está detenido. Reanuda cuando estés listo para seguir con el foco.
      </p>
      <button onClick={reanudar} disabled={reanudando}>
        {reanudando ? 'Reanudando…' : '▶ Reanudar'}
      </button>
    </div>
  )
}
