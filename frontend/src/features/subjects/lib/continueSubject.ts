import type { Subject } from '../types'

/** Resultado: continuar una materia concreta, o invitar a elegir una. */
export type ContinueTarget = { kind: 'continue'; subject: Subject } | { kind: 'choose' }

/**
 * QUÉ: elige la "materia a continuar" = la de lastActivity más reciente (función pura).
 * POR QUÉ: la puerta canónica del hub ("▶ Continuar: X") retoma el hilo sin que el
 * usuario piense qué tocaba (menos decisiones al empezar = hábito, LHTL). Sin ninguna
 * actividad no hay qué continuar: se cae al estado "elegir materia".
 */
export function pickContinueSubject(subjects: Subject[]): ContinueTarget {
  let best: Subject | null = null
  for (const s of subjects) {
    if (!s.lastActivity) continue
    if (!best || new Date(s.lastActivity).getTime() > new Date(best.lastActivity!).getTime()) best = s
  }
  return best ? { kind: 'continue', subject: best } : { kind: 'choose' }
}
