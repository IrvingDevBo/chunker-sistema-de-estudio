import { useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { formatearTiempo, formatearTranscurrido } from '../hooks/usePomodoroTimer'
import { pomodoroService } from '../services/pomodoroService'
import type { Distraction, EstadoPomodoro } from '../types'

interface Props {
  estado: EstadoPomodoro
  msRestantes: number
  /** Fase 7.1: tiempo transcurrido (el que manda en modo cronómetro). */
  msTranscurridos: number
  onCancelar: () => void
  /** Fase 7.2: cerrar el foco a mano (cronómetro). */
  onTerminarFoco: () => void
}

/**
 * Fase 1: FOCO (PRD §5.2). UI mínima a propósito: el timer, qué estudias y
 * nada más — cada elemento extra en pantalla es una invitación a distraerse.
 * La única interacción disponible es la BANDEJA DE DISTRACCIONES: anotar el
 * pensamiento intruso ("responder a Juan", "pagar el recibo") lo saca de la
 * working memory (~4 huecos, técnica 11 del curso) sin romper el foco.
 */
export function FocusPhase({ estado, msRestantes, msTranscurridos, onCancelar, onTerminarFoco }: Props) {
  const esCronometro = estado.modo === 'Cronometro'
  const [texto, setTexto] = useState('')
  const [distracciones, setDistracciones] = useState<Distraction[]>([])
  const [error, setError] = useState<string | null>(null)

  async function anotarDistraccion(e: FormEvent) {
    e.preventDefault()
    if (!texto.trim()) return
    setError(null)
    try {
      const d = await pomodoroService.addDistraction(estado.sessionId, texto.trim())
      setDistracciones((prev) => [...prev, d])
      setTexto('') // input limpio al instante: la mente ya lo soltó
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  function cancelar() {
    if (window.confirm('¿Cancelar la sesión? Este pomodoro quedará incompleto.')) {
      onCancelar()
    }
  }

  return (
    <div className="fase fase-foco">
      <p className="fase-etiqueta">🎯 FOCO — {estado.subjectNombre} · {estado.topicNombre}</p>

      {/* Fase 7.1: en cronómetro el reloj SUBE y no termina solo. */}
      <p className="timer-grande" role="timer" aria-live="off">
        {esCronometro ? formatearTranscurrido(msTranscurridos) : formatearTiempo(msRestantes)}
      </p>

      <p className="muted">Una sola cosa. Si llega un pensamiento intruso, suéltalo abajo y sigue.</p>

      {/* Fase 7.2: el cronómetro se corta a mano — el foco no muere por reloj. */}
      {esCronometro && (
        <button className="terminar-foco" onClick={onTerminarFoco}>
          ⏹ Terminar foco
        </button>
      )}

      <form className="bandeja" onSubmit={anotarDistraccion}>
        <input
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
          placeholder="Anota el pensamiento intruso y suéltalo…"
          maxLength={300}
        />
        <button type="submit" className="ghost" disabled={!texto.trim()}>
          Soltar
        </button>
      </form>
      {error && <p className="error">{error}</p>}

      {distracciones.length > 0 && (
        <ul className="lista-distracciones">
          {distracciones.map((d) => (
            <li key={d.id} className="muted">
              💭 {d.texto}
            </li>
          ))}
        </ul>
      )}

      <button className="ghost danger salir" onClick={cancelar}>
        Cancelar sesión
      </button>
    </div>
  )
}
