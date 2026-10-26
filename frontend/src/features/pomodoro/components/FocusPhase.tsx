import { useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import { formatearTiempo, formatearTranscurrido } from '../hooks/usePomodoroTimer'
import { pomodoroService } from '../services/pomodoroService'
import type { Distraction, PomodoroState } from '../types'
import { DistractionIcon, EmergencyIcon, FocusIcon, PauseIcon, StopIcon } from '../../../shared/icons'

interface Props {
  estado: PomodoroState
  msRestantes: number
  /** Fase 7.1: tiempo transcurrido (el que manda en modo cronómetro). */
  msTranscurridos: number
  onCancelar: () => void
  /** Fase 7.2: cerrar el foco a mano (cronómetro). */
  onTerminarFoco: () => void
  /** Tarea 3.9: pausa SUAVE y reanudable (no pierde el ciclo, solo corta el reloj). */
  onPausar: () => void
  /** Tarea 3.9: salida de EMERGENCIA; conserva el foco hecho pero no es reanudable. */
  onTerminarEmergencia: () => void
}

/**
 * Fase 1: FOCO (PRD §5.2). UI mínima a propósito: el timer, qué estudias y
 * nada más — cada elemento extra en pantalla es una invitación a distraerse.
 * La única interacción disponible es la BANDEJA DE DISTRACCIONES: anotar el
 * pensamiento intruso ("responder a Juan", "pagar el recibo") lo saca de la
 * working memory (~4 huecos, técnica 11 del curso) sin romper el foco.
 */
export function FocusPhase({
  estado,
  msRestantes,
  msTranscurridos,
  onCancelar,
  onTerminarFoco,
  onPausar,
  onTerminarEmergencia,
}: Props) {
  const esCronometro = estado.mode === 'Cronometro'
  const [text, setTexto] = useState('')
  const [distracciones, setDistracciones] = useState<Distraction[]>([])
  const [error, setError] = useState<string | null>(null)
  // Confirmación in-app de "Cancelar sesión" (reemplaza window.confirm).
  const [confirmandoCancelar, setConfirmandoCancelar] = useState(false)
  // Tarea 3.9: "Terminar/emergencia" interrumpe el ciclo de forma disruptiva
  // (hay que volver después a resolver el cierre) — amerita el mismo paso de
  // confirmación que cancelar, aunque no borre datos (por eso sin `destructive`).
  const [confirmandoTerminar, setConfirmandoTerminar] = useState(false)

  async function anotarDistraccion(e: FormEvent) {
    e.preventDefault()
    if (!text.trim()) return
    setError(null)
    try {
      const d = await pomodoroService.addDistraction(estado.sessionId, text.trim())
      setDistracciones((prev) => [...prev, d])
      setTexto('') // input limpio al instante: la mente ya lo soltó
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }


  return (
    <div className="fase fase-foco">
      <p className="fase-etiqueta"><FocusIcon className="icon" aria-hidden="true" /> FOCO — {estado.subjectName} · {estado.topicName}</p>

      {/* Fase 7.1: en cronómetro el reloj SUBE y no termina solo. */}
      <p className="timer-grande" role="timer" aria-live="off">
        {esCronometro ? formatearTranscurrido(msTranscurridos) : formatearTiempo(msRestantes)}
      </p>

      <p className="muted">Una sola cosa. Si llega un pensamiento intruso, suéltalo abajo y sigue.</p>

      {/* Fase 7.2: el cronómetro se corta a mano — el foco no muere por reloj. */}
      {esCronometro && (
        <button className="terminar-foco" onClick={onTerminarFoco}>
          <StopIcon className="icon" aria-hidden="true" /> Terminar foco
        </button>
      )}

      <form className="bandeja" onSubmit={anotarDistraccion}>
        <input
          value={text}
          onChange={(e) => setTexto(e.target.value)}
          placeholder="Anota el pensamiento intruso y suéltalo…"
          maxLength={300}
        />
        <button type="submit" className="secundario" disabled={!text.trim()}>
          Soltar
        </button>
      </form>
      {error && <p className="error">{error}</p>}

      {distracciones.length > 0 && (
        <ul className="lista-distracciones">
          {distracciones.map((d) => (
            <li key={d.id} className="muted">
              <DistractionIcon className="icon" aria-hidden="true" /> {d.text}
            </li>
          ))}
        </ul>
      )}

      {/* Tarea 3.9: pausa SUAVE — no destructiva, sin confirmación. */}
      <div className="acciones-nota">
        <button className="secundario" onClick={onPausar}>
          <PauseIcon className="icon" aria-hidden="true" /> Pausar
        </button>
        <button className="ghost danger" onClick={() => setConfirmandoTerminar(true)}>
          <EmergencyIcon className="icon" aria-hidden="true" /> Terminar/emergencia
        </button>
      </div>

      <button className="ghost danger salir" onClick={() => setConfirmandoCancelar(true)}>
        Cancelar sesión
      </button>

      {confirmandoCancelar && (
        <ConfirmDialog
          message="¿Cancelar la sesión? Este pomodoro quedará incompleto."
          destructive
          confirmLabel="Sí, cancelar sesión"
          cancelLabel="Seguir estudiando"
          onConfirm={onCancelar}
          onClose={() => setConfirmandoCancelar(false)}
        />
      )}

      {confirmandoTerminar && (
        <ConfirmDialog
          message="¿Terminar ahora por emergencia? Se conserva el foco ya hecho, pero tendrás que resolver el cierre (crear la nota o cerrarlo sin nota) antes de empezar otro pomodoro."
          confirmLabel="Terminar por emergencia"
          cancelLabel="Seguir enfocado"
          onConfirm={onTerminarEmergencia}
          onClose={() => setConfirmandoTerminar(false)}
        />
      )}
    </div>
  )
}
