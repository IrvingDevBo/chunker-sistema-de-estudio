import { useEffect, useState } from 'react'
import { AiGuideBody } from '../../../shared/components/CopyForAiGuide'
import { useCopyForAi } from '../../../shared/components/useCopyForAi'
import { FinalScreen } from '../../../shared/components/FinalScreen'
import { formatDateLong } from '../../../shared/dates/dates'
import { CompletedIcon, NothingPendingIcon } from '../../../shared/icons'
import { CardUpdateImport } from '../../import/components/CardUpdateImport'
import { tutorReviewService } from '../../import/services/tutorReviewService'
import { useNextAction } from '../../subjects/hooks/useNextAction'
import { cardsService } from '../services/cardsService'
import type { NextReview } from '../types'

interface FinalProps {
  /** Tarjetas repasadas en la sesión. */
  hechas: number
  /** Cuántas recibieron "Otra vez" al menos una vez. */
  conOtraVez: number
  /** Tarjetas con "Otra vez" o marca "revisar": lo que "Revisar con IA" revisa. */
  aRevisar: string[]
  /** Sesión global (sin filtros): permite adelantar las de mañana. */
  puedeAdelantar: boolean
  onAdelantar: () => void
}

/**
 * Pantalla final del repaso (D7, flujos-diarios-completos). Vive en su propio componente a propósito: la acción
 * principal que propone el tablero (`useNextAction`) se consulta al MONTARSE, es decir justo al terminar la cola, así
 * no queda desfasada respecto de lo que acabas de repasar.
 */
export function ReviewFinalScreen({ hechas, conOtraVez, aRevisar, puedeAdelantar, onAdelantar }: FinalProps) {
  const accionTablero = useNextAction()
  // D12: copiar el prompt de revisión y mostrar la guía de lo que sigue en esta misma pantalla.
  const guia = useCopyForAi(async () => (await tutorReviewService.forSelection(aRevisar)).prompt)

  const hayQueRevisar = aRevisar.length > 0
  const primary = hayQueRevisar
    ? { label: guia.copiado !== null ? 'Copiado ✓' : `Revisar con IA (${aRevisar.length})`, onClick: guia.copiar }
    : accionTablero
      ? { label: accionTablero.label, to: accionTablero.to }
      : { label: 'Ir a Practicar', to: '/practicar' }

  return (
    <FinalScreen
      icon={<CompletedIcon className="icon" aria-hidden="true" />}
      title="Cola completada"
      summary={`Repasaste ${hechas} ${hechas === 1 ? 'tarjeta' : 'tarjetas'}${conOtraVez > 0 ? ` · ${conOtraVez} con «Otra vez»` : ''}`}
      primary={primary}
      secondary={[
        // B1: adelantar es una excepción advertida (enlace pequeño, nunca la acción principal).
        ...(puedeAdelantar ? [{ label: 'Seguir con las de mañana', onClick: onAdelantar, small: true }] : []),
        { label: 'Biblioteca', to: '/biblioteca' },
      ]}
    >
      {puedeAdelantar && (
        <p className="muted small">Adelantar acorta el beneficio del espaciado. Úsalo solo si mañana no podrás repasar.</p>
      )}
      {hayQueRevisar && (
        <AiGuideBody copiado={guia.copiado} error={guia.error}>
          {guia.copiado !== null && <CardUpdateImport context={{ kind: 'selection' }} />}
        </AiGuideBody>
      )}
    </FinalScreen>
  )
}

/** Pantalla cuando no hay nada vencido: dice cuándo vence lo próximo (o que no hay agenda) y lleva a Practicar. */
export function ReviewEmptyScreen() {
  const [cargado, setCargado] = useState(false)
  const [proximo, setProximo] = useState<NextReview | null>(null)

  useEffect(() => {
    cardsService.getNext().then(setProximo).catch(() => setProximo(null)).finally(() => setCargado(true))
  }, [])

  if (!cargado) return null

  return (
    <FinalScreen
      icon={<NothingPendingIcon className="icon" aria-hidden="true" />}
      title={proximo ? 'Nada vence hoy' : 'Nada que repasar'}
      summary={
        proximo
          ? `Próximo repaso: ${formatDateLong(proximo.date)} (${proximo.count})`
          : 'Todavía no hay tarjetas agendadas: se agendan al aprobar un tema.'
      }
      primary={{ label: 'Ir a Practicar', to: '/practicar' }}
      secondary={[{ label: 'Biblioteca', to: '/biblioteca' }]}
    />
  )
}
