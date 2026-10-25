import type { Subject } from './types'

const MS_POR_DIA = 86_400_000
const DIAS_PAUSA_LARGA = 30

/**
 * Aviso de pausa que muestra el tablero (B1, spec subject-pause). Función pura (recibe "hoy"):
 * - Con fecha de fin ya alcanzada → "¿Retomas {materia}?".
 * - Sin fecha y más de 30 días en pausa → aviso suave de que la pausa se alarga.
 * - En otro caso → null. Ningún aviso bloquea nada; Chunker nunca reanuda solo.
 */
export function avisoPausa(s: Subject, hoy: Date): string | null {
  if (!s.pausedAt) return null

  if (s.pauseUntil && hoy.getTime() >= new Date(s.pauseUntil).getTime())
    return `¿Retomas ${s.name}?`

  if (!s.pauseUntil) {
    const dias = (hoy.getTime() - new Date(s.pausedAt).getTime()) / MS_POR_DIA
    if (dias > DIAS_PAUSA_LARGA) return `La pausa de ${s.name} lleva más de 30 días.`
  }

  return null
}
