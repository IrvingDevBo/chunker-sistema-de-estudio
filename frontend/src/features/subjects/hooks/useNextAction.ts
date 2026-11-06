import { useEffect, useState } from 'react'
import { cardsService } from '../../cards/services/cardsService'
import type { DailyPlan } from '../../plans/types'
import { plansService } from '../../plans/services/plansService'
import { pomodoroService } from '../../pomodoro/services/pomodoroService'
import { pickContinueSubject } from '../lib/continueSubject'
import { subjectsService } from '../services/subjectsService'
import type { Subject } from '../types'

/** Qué acción manda hoy (D6, flujos-diarios-completos). */
export type NextActionKind = 'pending' | 'review' | 'plan' | 'continue' | 'start'

export interface NextAction {
  kind: NextActionKind
  label: string
  to: string
}

/** Tope de tarjetas por tanda de repaso desde el tablero (D6). */
export const REVIEW_BATCH_LIMIT = 20

interface Sources {
  pending: boolean
  dueCount: number
  plan: DailyPlan | null
  subjects: Subject[]
}

/**
 * QUÉ: decide la ÚNICA acción principal, en este orden: bloque pendiente de cierre → repasar → estudiar el tema
 * del plan de hoy → continuar la última materia → elegir una materia. Función pura (sin red) para probarla sola.
 * POR QUÉ: quien abre el tablero no debería tener que decidir qué toca; el sistema propone (menos decisiones al
 * empezar, LHTL).
 */
export function resolveNextAction({ pending, dueCount, plan, subjects }: Sources): NextAction {
  if (pending) return { kind: 'pending', label: 'Cerrar bloque pendiente', to: '/estudiar' }

  if (dueCount > 0) {
    const n = Math.min(dueCount, REVIEW_BATCH_LIMIT)
    // Estimado: ~30 s por tarjeta, mínimo 1 min.
    const min = Math.max(1, Math.ceil(n * 0.5))
    const label = dueCount > REVIEW_BATCH_LIMIT
      ? `Repasar ${REVIEW_BATCH_LIMIT} de ${dueCount} · ~${min} min`
      : `Repasar ${n} · ~${min} min`
    return { kind: 'review', label, to: `/repaso-espaciado?limit=${REVIEW_BATCH_LIMIT}` }
  }

  const itemConTema = plan?.items.find((i) => i.topicId && i.subjectId)
  if (itemConTema) {
    return {
      kind: 'plan',
      label: `▶ Estudiar: ${itemConTema.topicName ?? itemConTema.text}`,
      to: `/estudiar?subject=${itemConTema.subjectId}&topic=${itemConTema.topicId}`,
    }
  }

  const destino = pickContinueSubject(subjects)
  if (destino.kind === 'continue') {
    return { kind: 'continue', label: `▶ Continuar: ${destino.subject.name}`, to: `/estudiar?subject=${destino.subject.id}` }
  }
  return { kind: 'start', label: 'Empieza a estudiar: elige una materia', to: '/estudiar' }
}

/**
 * QUÉ: carga lo que `resolveNextAction` necesita y devuelve la acción (null mientras se consulta el servidor, para
 * que el botón no cambie de texto delante del usuario). Si quien llama ya tiene `subjects` o `plan` (el tablero),
 * los pasa y el hook no los vuelve a pedir.
 */
export function useNextAction(given: { subjects?: Subject[]; plan?: DailyPlan | null } = {}): NextAction | null {
  const [pending, setPending] = useState<boolean | null>(null)
  const [dueCount, setDueCount] = useState<number | null>(null)
  const [ownSubjects, setOwnSubjects] = useState<Subject[] | null>(null)
  const [ownPlan, setOwnPlan] = useState<DailyPlan | null | undefined>(undefined)

  const needSubjects = given.subjects === undefined
  const needPlan = given.plan === undefined

  useEffect(() => {
    pomodoroService.getPendiente()
      .then((s) => setPending(s?.status === 'PendienteDeCierre'))
      .catch(() => setPending(false))
    cardsService.getDueCount()
      .then(setDueCount)
      .catch(() => setDueCount(0))
  }, [])

  useEffect(() => {
    if (!needSubjects) return
    subjectsService.getAll().then(setOwnSubjects).catch(() => setOwnSubjects([]))
  }, [needSubjects])

  useEffect(() => {
    if (!needPlan) return
    plansService.getToday().then(setOwnPlan).catch(() => setOwnPlan(null))
  }, [needPlan])

  const subjects = given.subjects ?? ownSubjects
  const plan = needPlan ? ownPlan : given.plan
  if (pending === null || dueCount === null || subjects === null || plan === undefined) return null

  return resolveNextAction({ pending, dueCount, plan: plan ?? null, subjects })
}
