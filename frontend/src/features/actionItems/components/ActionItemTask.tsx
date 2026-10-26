import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { formatDate } from '../../../shared/dates/dates'
import { actionItemsService } from '../services/actionItemsService'
import type { ActionItem } from '../types'
import { DoneIcon, PendingIcon } from '../../../shared/icons'

interface Props {
  topicId: string
  /**
   * Sujeto ya con su artículo, para que la frase concuerde en género:
   * "este tema" (estudio) o "esta tarea" (trabajo).
   */
  subject?: string
}

/**
 * Pendientes de un tema/tarea, para la Biblioteca (Fase 8.3).
 *
 * A diferencia del cierre de un bloque —donde se anotan en caliente— aquí se
 * ven TODOS (abiertos y resueltos): la lista de resueltos es la prueba de que
 * el trabajo avanzó, que es justo lo que no se ve cuando una tarea larga sigue
 * "sin terminar" semana tras semana.
 */
export function ActionItemTask({ topicId, subject = 'este tema' }: Props) {
  const [actionItems, setActionItems] = useState<ActionItem[]>([])
  const [nuevo, setNuevo] = useState('')
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    actionItemsService
      .getByTopic(topicId, false)
      .then(setActionItems)
      .catch((e) => setError(getApiErrorMessage(e)))
  }, [topicId])

  async function agregar() {
    if (!nuevo.trim()) return
    setError(null)
    try {
      // Sin sesión: se anota fuera de un bloque (por eso no lleva traza).
      const p = await actionItemsService.create(topicId, nuevo.trim())
      setActionItems((prev) => [...prev, p])
      setNuevo('')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function resolver(id: string) {
    setError(null)
    try {
      const actualizado = await actionItemsService.resolver(id)
      setActionItems((prev) => prev.map((p) => (p.id === actualizado.id ? actualizado : p)))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function borrar(id: string) {
    setError(null)
    try {
      await actionItemsService.remove(id)
      setActionItems((prev) => prev.filter((p) => p.id !== id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  const abiertos = actionItems.filter((p) => !p.resolvedAt)
  const resueltos = actionItems.filter((p) => p.resolvedAt)

  return (
    <div className="pendientes-tarea">
      <p className="muted etiqueta-seccion"><PendingIcon className="icon" aria-hidden="true" /> Pendientes de {subject}:</p>

      {abiertos.length === 0 && <span className="muted">— sin pendientes abiertos —</span>}
      <ul className="lista-pendientes">
        {abiertos.map((p) => (
          <li key={p.id}>
            <label className="check">
              <input type="checkbox" checked={false} onChange={() => resolver(p.id)} />
              {p.text}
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
        <button type="button" className="secundario" onClick={agregar} disabled={!nuevo.trim()}>
          + pendiente
        </button>
      </div>

      {resueltos.length > 0 && (
        <details className="pendientes-resueltos">
          <summary className="muted"><DoneIcon className="icon" aria-hidden="true" /> {resueltos.length} resueltos</summary>
          <ul className="lista-pendientes">
            {resueltos.map((p) => (
              <li key={p.id} className="resuelto">
                <span>{p.text}</span>
                <span className="muted"> · {formatDate(p.resolvedAt!)}</span>
              </li>
            ))}
          </ul>
        </details>
      )}

      {error && <p className="error">{error}</p>}
    </div>
  )
}
