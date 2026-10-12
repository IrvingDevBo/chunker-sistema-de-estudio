import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { pendientesService } from '../services/pendientesService'
import type { Pendiente } from '../types'

interface Props {
  topicId: string
  /**
   * Sujeto ya con su artículo, para que la frase concuerde en género:
   * "este tema" (estudio) o "esta tarea" (trabajo).
   */
  sujeto?: string
}

/**
 * Pendientes de un tema/tarea, para la Biblioteca (Fase 8.3).
 *
 * A diferencia del cierre de un bloque —donde se anotan en caliente— aquí se
 * ven TODOS (abiertos y resueltos): la lista de resueltos es la prueba de que
 * el trabajo avanzó, que es justo lo que no se ve cuando una tarea larga sigue
 * "sin terminar" semana tras semana.
 */
export function PendientesTarea({ topicId, sujeto = 'este tema' }: Props) {
  const [pendientes, setPendientes] = useState<Pendiente[]>([])
  const [nuevo, setNuevo] = useState('')
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    pendientesService
      .getByTopic(topicId, false)
      .then(setPendientes)
      .catch((e) => setError(getApiErrorMessage(e)))
  }, [topicId])

  async function agregar() {
    if (!nuevo.trim()) return
    setError(null)
    try {
      // Sin sesión: se anota fuera de un bloque (por eso no lleva traza).
      const p = await pendientesService.create(topicId, nuevo.trim())
      setPendientes((prev) => [...prev, p])
      setNuevo('')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function resolver(id: string) {
    setError(null)
    try {
      const actualizado = await pendientesService.resolver(id)
      setPendientes((prev) => prev.map((p) => (p.id === actualizado.id ? actualizado : p)))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function borrar(id: string) {
    setError(null)
    try {
      await pendientesService.remove(id)
      setPendientes((prev) => prev.filter((p) => p.id !== id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  const abiertos = pendientes.filter((p) => !p.resueltoAt)
  const resueltos = pendientes.filter((p) => p.resueltoAt)

  return (
    <div className="pendientes-tarea">
      <p className="muted etiqueta-seccion">📌 Pendientes de {sujeto}:</p>

      {abiertos.length === 0 && <span className="muted">— sin cabos sueltos abiertos —</span>}
      <ul className="lista-pendientes">
        {abiertos.map((p) => (
          <li key={p.id}>
            <label className="check">
              <input type="checkbox" checked={false} onChange={() => resolver(p.id)} />
              {p.texto}
            </label>
            <button type="button" className="chip-x" onClick={() => borrar(p.id)} title="Eliminar">
              ×
            </button>
          </li>
        ))}
      </ul>

      <div className="agregar-pendiente">
        <input
          value={nuevo}
          onChange={(e) => setNuevo(e.target.value)}
          placeholder="Anota un pendiente…"
          maxLength={300}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.preventDefault()
              agregar()
            }
          }}
        />
        <button type="button" className="ghost" onClick={agregar} disabled={!nuevo.trim()}>
          + pendiente
        </button>
      </div>

      {resueltos.length > 0 && (
        <details className="pendientes-resueltos">
          <summary className="muted">✅ {resueltos.length} resueltos</summary>
          <ul className="lista-pendientes">
            {resueltos.map((p) => (
              <li key={p.id} className="resuelto">
                <span>{p.texto}</span>
                <span className="muted"> · {new Date(p.resueltoAt!).toLocaleDateString()}</span>
              </li>
            ))}
          </ul>
        </details>
      )}

      {error && <p className="error">{error}</p>}
    </div>
  )
}
