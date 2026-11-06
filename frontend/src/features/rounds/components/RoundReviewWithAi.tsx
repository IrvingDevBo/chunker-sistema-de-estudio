import { useState } from 'react'
import { CopyForAiGuide } from '../../../shared/components/CopyForAiGuide'
import { CardUpdateImport } from '../../import/components/CardUpdateImport'
import { tutorReviewService } from '../../import/services/tutorReviewService'
import type { RoundItem } from '../types'
import { seleccionInicial } from '../seleccionInicial'

interface Props {
  items: RoundItem[]
}

/**
 * "Revisar con IA" al cerrar una práctica (spec ai-tutor-review). La selección EMPIEZA con las
 * tarjetas falladas y las marcadas en la ronda, y el usuario puede sumar o quitar. Copia esas tarjetas
 * con su marcador y solo los recursos de sus notas (lo arma el backend), y monta el importador con
 * contexto "selection" para pegar el resultado.
 */
export function RoundReviewWithAi({ items }: Props) {
  const conTarjeta = items.filter((i) => i.cardId)
  // Semilla: falladas + marcadas.
  const [seleccion, setSeleccion] = useState<Set<string>>(() => seleccionInicial(items))
  function alternar(cardId: string) {
    setSeleccion((prev) => {
      const sig = new Set(prev)
      if (sig.has(cardId)) sig.delete(cardId)
      else sig.add(cardId)
      return sig
    })
  }

  if (conTarjeta.length === 0) return null

  return (
    <section id="revisar-con-ia" className="card revisar-con-ia" aria-label="Revisar con IA">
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
      {/* D12: copiar + guía de lo que sigue. El área de pegado (contexto "selection": sin nota de destino, las
          tarjetas sin marcador son error; las de marcador se actualizan en su nota) va dentro de la guía. */}
      <CopyForAiGuide
        buttonLabel="Copiar para Revisar con IA"
        disabled={seleccion.size === 0}
        buildText={async () => (await tutorReviewService.forSelection([...seleccion])).prompt}
      >
        <CardUpdateImport context={{ kind: 'selection' }} />
      </CopyForAiGuide>
    </section>
  )
}
