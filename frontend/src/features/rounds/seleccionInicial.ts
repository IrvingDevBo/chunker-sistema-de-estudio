import type { RoundItem } from './types'

/**
 * Tarjetas que "Revisar con IA" propone al empezar: las falladas y las marcadas en la ronda (marcar en la ronda =
 * marca de problema de la tarjeta). Se exporta para que la pantalla final cuente cuántas son (D7).
 */
export function seleccionInicial(items: RoundItem[]): Set<string> {
  return new Set(
    items
      .filter((i) => i.cardId)
      .filter((i) => i.result === 'Falle' || i.questionFlagged || i.metaphorFlagged)
      .map((i) => i.cardId!),
  )
}
