import { useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { CardUpdateImport } from '../../import/components/CardUpdateImport'
import { tutorReviewService } from '../../import/services/tutorReviewService'
import { roundsService } from '../services/roundsService'
import type { RoundDetail, RoundItem } from '../types'
import { CopyIcon, DoneIcon } from '../../../shared/icons'

interface Props {
  /** Id de la ronda recién cerrada (para "Practicar de nuevo"). */
  roundId: string
  items: RoundItem[]
  /** Se llama con la ronda nueva al pulsar "Practicar de nuevo" (tarea 7.5). */
  onPracticarDeNuevo?: (nueva: RoundDetail) => void
}

/**
 * "Revisar con IA" al cerrar una práctica (spec ai-tutor-review). La selección EMPIEZA con las
 * tarjetas falladas y las marcadas en la ronda, y el usuario puede sumar o quitar. Copia esas tarjetas
 * con su marcador y solo los recursos de sus notas (lo arma el backend), y monta el importador con
 * contexto "selection" para pegar el resultado.
 */
export function RoundReviewWithAi({ roundId, items, onPracticarDeNuevo }: Props) {
  const conTarjeta = items.filter((i) => i.cardId)
  // Semilla: falladas + marcadas (marcar en la ronda = marca de problema de la tarjeta).
  const semilla = new Set(
    conTarjeta
      .filter((i) => i.result === 'Falle' || i.questionFlagged || i.metaphorFlagged)
      .map((i) => i.cardId!),
  )
  const [seleccion, setSeleccion] = useState<Set<string>>(semilla)
  const [copiado, setCopiado] = useState(false)
  const [error, setError] = useState<string | null>(null)
  // A2g (tarea 7.5): tras importar mejoras se ofrece "Practicar de nuevo".
  const [importado, setImportado] = useState(false)
  const [repitiendo, setRepitiendo] = useState(false)

  async function practicarDeNuevo() {
    setError(null)
    setRepitiendo(true)
    try {
      const nueva = await roundsService.repeat(roundId)
      onPracticarDeNuevo?.(nueva)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setRepitiendo(false)
    }
  }

  function alternar(cardId: string) {
    setSeleccion((prev) => {
      const sig = new Set(prev)
      if (sig.has(cardId)) sig.delete(cardId)
      else sig.add(cardId)
      return sig
    })
  }

  async function copiar() {
    setError(null)
    try {
      const { prompt } = await tutorReviewService.forSelection([...seleccion])
      const ok = await copiarAlPortapapeles(prompt)
      if (!ok) {
        setError('No se pudo copiar al portapapeles.')
        return
      }
      setCopiado(true)
      setTimeout(() => setCopiado(false), 2000)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  if (conTarjeta.length === 0) return null

  return (
    <section className="card revisar-con-ia" aria-label="Revisar con IA">
      <strong>Revisar con IA</strong>
      <p className="muted">Empieza con las falladas y las marcadas; suma o quita lo que quieras.</p>
      <ul className="revisar-seleccion">
        {conTarjeta.map((i) => (
          <li key={i.cardId}>
            <label>
              <input
                type="checkbox"
                checked={seleccion.has(i.cardId!)}
                onChange={() => alternar(i.cardId!)}
              />{' '}
              {i.question}
            </label>
          </li>
        ))}
      </ul>
      <div className="acciones-nota">
        <button type="button" onClick={copiar} disabled={seleccion.size === 0}>
          {copiado ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiado!</> : <><CopyIcon className="icon" aria-hidden="true" /> Copiar para Revisar con IA</>}
        </button>
      </div>
      {error && <p className="error">{error}</p>}

      {/* Pega aquí el resultado de la IA. Contexto "selection": sin nota de destino, las tarjetas sin
          marcador son error; las de marcador se actualizan en su nota. */}
      <CardUpdateImport context={{ kind: 'selection' }} onApplied={() => setImportado(true)} />

      {/* A2g (tarea 7.5): tras importar mejoras, practicar de nuevo con TODAS las tarjetas barajadas.
          El aviso es una sugerencia, no bloquea el botón. */}
      {importado && (
        <div className="practicar-de-nuevo">
          <p className="muted">Mejor tras un descanso o mañana: practicar con la memoria fresca engaña.</p>
          <button type="button" onClick={practicarDeNuevo} disabled={repitiendo}>
            Practicar de nuevo
          </button>
        </div>
      )}
    </section>
  )
}
