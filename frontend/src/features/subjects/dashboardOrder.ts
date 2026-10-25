import type { Subject } from './types'

/** Rango de orden por urgencia (D2): vencido primero, luego aTiempo, luego opcional. */
const RANGO_URGENCIA: Record<string, number> = { vencido: 0, aTiempo: 1, opcional: 2 }

// Las materias en pausa van DESPUÉS de todas las activas (B3, spec subject-study-ui).
const RANGO_PAUSADA = 99

/**
 * Rango de orden de UNA materia en el hub (B3). Función pura, extraída de DashboardPage para poder
 * testearla sola.
 *
 * - En pausa (pausedAt no nulo) → al final, sin importar su urgencia.
 * - "opcional" que tiene tarjetas para repasar hoy (reviewsDue > 0) → se ordena como "aTiempo", no al
 *   final: está dominada pero igual hay algo que hacer hoy.
 * - Si no, el rango sale de reviewUrgency. Una urgencia ausente se trata como "aTiempo" (mismo default
 *   que el backend, SuggestionUrgency.OnTime): no empuja la materia al final.
 */
export function rangoDeOrden(s: Subject): number {
  if (s.pausedAt) return RANGO_PAUSADA
  if (s.reviewUrgency === 'opcional' && s.reviewsDue > 0) return RANGO_URGENCIA.aTiempo
  return RANGO_URGENCIA[s.reviewUrgency] ?? RANGO_URGENCIA.aTiempo
}

/**
 * Ordena las materias por urgencia (B3). `Array.sort` es estable, así que materias del mismo rango
 * conservan su orden de llegada. Solo ORDENA: no oculta ni decora ninguna materia.
 */
export function ordenarPorUrgencia(items: Subject[]): Subject[] {
  return [...items].sort((a, b) => rangoDeOrden(a) - rangoDeOrden(b))
}
