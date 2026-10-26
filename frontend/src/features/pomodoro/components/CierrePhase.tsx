import { ClosureIcon, DoneIcon, FocusIcon, NotAchievedIcon, OffScreenIcon, PendingIcon } from '../../../shared/icons'
import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { WhyBox } from '../../../shared/components/WhyBox'
import { actionItemsService } from '../../actionItems/services/actionItemsService'
import type { ActionItem } from '../../actionItems/types'
import { formatearTranscurrido } from '../hooks/usePomodoroTimer'
import type { PomodoroState } from '../types'

interface Props {
  estado: PomodoroState
  /** Cierra el bloque: guarda logrado/bitácora y pasa al descanso. */
  onCerrar: (achieved: boolean, journal: string) => void
}

/**
 * CIERRE del bloque de trabajo (Fase 8.2) — el equivalente a la fase de notas
 * del modo estudio, pero para *desempeño* en vez de *adquisición*.
 *
 * Tres cosas, en este orden a propósito:
 *  1. ¿LOGRASTE el objetivo? Obligatorio. Es la señal anti-ilusión de
 *     ejecución: haber ocupado la silla 50 minutos no es haber avanzado, y
 *     responder "no" sin castigo es lo que hace útil la métrica.
 *  2. BITÁCORA (opcional): qué hiciste/encontraste. Al releerla mañana no
 *     tienes que reconstruir el contexto desde cero.
 *  3. PENDIENTES: los cabos sueltos que descubriste. Escritos, dejan de
 *     ocupar memoria de trabajo, y en la apertura del siguiente bloque son
 *     la semilla del próximo objetivo.
 *
 * Como la fase de notas, NO se descarta por reloj: espera al usuario (misma
 * filosofía — el criterio manda sobre el cronómetro).
 */
export function CierrePhase({ estado, onCerrar }: Props) {
  const [achieved, setAchieved] = useState<boolean | null>(null)
  const [journal, setBitacora] = useState('')
  const [actionItems, setActionItems] = useState<ActionItem[]>([])
  const [nuevo, setNuevo] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  useEffect(() => {
    actionItemsService
      .getByTopic(estado.topicId, true)
      .then(setActionItems)
      .catch((e) => setError(getApiErrorMessage(e)))
  }, [estado.topicId])

  async function agregarPendiente() {
    if (!nuevo.trim()) return
    setError(null)
    try {
      // Se ancla a la sesión: queda la traza de en qué bloque nació.
      const p = await actionItemsService.create(estado.topicId, nuevo.trim(), estado.sessionId)
      setActionItems((prev) => [...prev, p])
      setNuevo('')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function resolver(id: string) {
    setError(null)
    try {
      await actionItemsService.resolver(id)
      setActionItems((prev) => prev.filter((p) => p.id !== id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  const focusMin = Math.round((estado.actualFocusSec ?? 0) / 60)
  const estimado = estado.estimatedMin ?? 0
  // Porcentaje sobre lo estimado: >100% = tomó más de lo previsto. No es un
  // regaño, es calibración — con el contraste, la estimación mejora sola.
  const porcentaje = estimado > 0 ? Math.round((focusMin / estimado) * 100) : null

  return (
    <div className="fase fase-cierre">
      <p className="fase-etiqueta"><ClosureIcon className="icon" aria-hidden="true" /> CIERRE — {estado.subjectName} · {estado.topicName}</p>

      {estado.goal && (
        <p className="objetivo-bloque"><FocusIcon className="icon" aria-hidden="true" /> {estado.goal}</p>
      )}

      {/* Estimado vs. real del bloque recién terminado. */}
      <p className="timer-grande" role="timer">{formatearTranscurrido((estado.actualFocusSec ?? 0) * 1000)}</p>
      {porcentaje !== null && (
        <p className={`muted cierre-comparacion ${porcentaje > 100 ? 'excedido' : ''}`}>
          {focusMin} min de {estimado} estimados — {porcentaje}%
        </p>
      )}

      <div className="card cierre-form">
        <p className="microtexto-pedagogico">
          ¿Lograste lo que te propusiste?{' '}
          <WhyBox>
            Responder esto <strong>antes</strong> de ver el reloj de mañana evita la{' '}
            <strong>ilusión de ejecución</strong>: sentir que avanzaste porque estuviste ocupado.
            Un "no" honesto no es un fracaso — es el dato que hace que tus estimaciones
            futuras dejen de ser optimismo.
          </WhyBox>
        </p>

        <div className="cierre-logrado">
          <button
            type="button"
            className={`ghost ${achieved === true ? 'activo' : ''}`}
            aria-pressed={achieved === true}
            onClick={() => setAchieved(true)}
          >
            <DoneIcon className="icon" aria-hidden="true" /> Sí, lo logré
          </button>
          <button
            type="button"
            className={`ghost ${achieved === false ? 'activo' : ''}`}
            aria-pressed={achieved === false}
            onClick={() => setAchieved(false)}
          >
            <NotAchievedIcon className="icon" aria-hidden="true" /> No del todo
          </button>
        </div>

        <label>
          Registro (opcional): qué hiciste o encontraste
          <textarea
            value={journal}
            onChange={(e) => setBitacora(e.target.value)}
            rows={4}
            maxLength={2000}
            placeholder="Ej. Migré el endpoint de pagos; el sandbox devuelve 402 con tarjetas de prueba…"
          />
        </label>

        {/* --- Pendientes de la tarea (Fase 8.3) --- */}
        <p className="muted etiqueta-seccion"><PendingIcon className="icon" aria-hidden="true" /> Pendientes de esta tarea:</p>
        {actionItems.length === 0 && <span className="muted">— sin pendientes abiertos —</span>}
        <ul className="lista-pendientes">
          {actionItems.map((p) => (
            <li key={p.id}>
              <label className="check">
                <input type="checkbox" onChange={() => resolver(p.id)} />
                {p.text}
              </label>
            </li>
          ))}
        </ul>

        <div className="agregar-pendiente">
          <input
            value={nuevo}
            onChange={(e) => setNuevo(e.target.value)}
            placeholder="Algo que descubriste y queda pendiente…"
            maxLength={300}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault()
                agregarPendiente()
              }
            }}
          />
          <button type="button" className="secundario" onClick={agregarPendiente} disabled={!nuevo.trim()}>
            + agregar pendiente
          </button>
        </div>

        {error && <p className="error">{error}</p>}

        <button
          type="button"
          disabled={achieved === null || guardando}
          onClick={() => {
            setGuardando(true)
            onCerrar(achieved!, journal)
          }}
        >
          {achieved === null ? 'Marca si lo lograste para continuar' : <>Cerrar bloque y descansar <OffScreenIcon className="icon" aria-hidden="true" /></>}
        </button>
      </div>
    </div>
  )
}
