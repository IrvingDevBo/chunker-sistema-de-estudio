import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { WhyBox } from '../../../shared/components/WhyBox'
import { pendientesService } from '../../pendientes/services/pendientesService'
import type { Pendiente } from '../../pendientes/types'
import { formatearTranscurrido } from '../hooks/usePomodoroTimer'
import type { EstadoPomodoro } from '../types'

interface Props {
  estado: EstadoPomodoro
  /** Cierra el bloque: guarda logrado/bitácora y pasa al descanso. */
  onCerrar: (logrado: boolean, bitacora: string) => void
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
  const [logrado, setLogrado] = useState<boolean | null>(null)
  const [bitacora, setBitacora] = useState('')
  const [pendientes, setPendientes] = useState<Pendiente[]>([])
  const [nuevo, setNuevo] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  useEffect(() => {
    pendientesService
      .getByTopic(estado.topicId, true)
      .then(setPendientes)
      .catch((e) => setError(getApiErrorMessage(e)))
  }, [estado.topicId])

  async function agregarPendiente() {
    if (!nuevo.trim()) return
    setError(null)
    try {
      // Se ancla a la sesión: queda la traza de en qué bloque nació.
      const p = await pendientesService.create(estado.topicId, nuevo.trim(), estado.sessionId)
      setPendientes((prev) => [...prev, p])
      setNuevo('')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function resolver(id: string) {
    setError(null)
    try {
      await pendientesService.resolver(id)
      setPendientes((prev) => prev.filter((p) => p.id !== id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  const focoMin = Math.round((estado.focoRealSeg ?? 0) / 60)
  const estimado = estado.estimadoMin ?? 0
  // Porcentaje sobre lo estimado: >100% = tomó más de lo previsto. No es un
  // regaño, es calibración — con el contraste, la estimación mejora sola.
  const porcentaje = estimado > 0 ? Math.round((focoMin / estimado) * 100) : null

  return (
    <div className="fase fase-cierre">
      <p className="fase-etiqueta">🏁 CIERRE — {estado.subjectNombre} · {estado.topicNombre}</p>

      {estado.objetivo && (
        <p className="objetivo-bloque">🎯 {estado.objetivo}</p>
      )}

      {/* Estimado vs. real del bloque recién terminado. */}
      <p className="timer-grande" role="timer">{formatearTranscurrido((estado.focoRealSeg ?? 0) * 1000)}</p>
      {porcentaje !== null && (
        <p className={`muted cierre-comparacion ${porcentaje > 100 ? 'excedido' : ''}`}>
          {focoMin} min de {estimado} estimados — {porcentaje}%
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
            className={`ghost ${logrado === true ? 'activo' : ''}`}
            aria-pressed={logrado === true}
            onClick={() => setLogrado(true)}
          >
            ✅ Sí, lo logré
          </button>
          <button
            type="button"
            className={`ghost ${logrado === false ? 'activo' : ''}`}
            aria-pressed={logrado === false}
            onClick={() => setLogrado(false)}
          >
            ⭕ No del todo
          </button>
        </div>

        <label>
          Bitácora (opcional): qué hiciste o encontraste
          <textarea
            value={bitacora}
            onChange={(e) => setBitacora(e.target.value)}
            rows={4}
            maxLength={2000}
            placeholder="Ej. Migré el endpoint de pagos; el sandbox devuelve 402 con tarjetas de prueba…"
          />
        </label>

        {/* --- Pendientes de la tarea (Fase 8.3) --- */}
        <p className="muted etiqueta-seccion">📌 Pendientes de esta tarea:</p>
        {pendientes.length === 0 && <span className="muted">— sin cabos sueltos abiertos —</span>}
        <ul className="lista-pendientes">
          {pendientes.map((p) => (
            <li key={p.id}>
              <label className="check">
                <input type="checkbox" onChange={() => resolver(p.id)} />
                {p.texto}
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
          <button type="button" className="ghost" onClick={agregarPendiente} disabled={!nuevo.trim()}>
            + agregar pendiente
          </button>
        </div>

        {error && <p className="error">{error}</p>}

        <button
          type="button"
          disabled={logrado === null || guardando}
          onClick={() => {
            setGuardando(true)
            onCerrar(logrado!, bitacora)
          }}
        >
          {logrado === null ? 'Marca si lo lograste para continuar' : 'Cerrar bloque y descansar 🌙'}
        </button>
      </div>
    </div>
  )
}
