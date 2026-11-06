// Change flujos-diarios-completos, tarea 4.3 (spec subject-study-ui, D6): una sola acción principal según lo que
// toca. Prioridad: bloque pendiente → repasar (tope de 20) → estudiar el tema del plan → continuar → empezar.
import { renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { DailyPlan } from '../../plans/types'
import type { Subject } from '../types'

const getPendiente = vi.fn()
const getDueCount = vi.fn()

vi.mock('../../pomodoro/services/pomodoroService', () => ({
  pomodoroService: { getPendiente: (...a: unknown[]) => getPendiente(...a) },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: { getDueCount: (...a: unknown[]) => getDueCount(...a) },
}))

const materia = { id: 's1', name: '[TEST] Psicología', lastActivity: '2026-11-05T10:00:00Z' } as Subject
const sinActividad = { id: 's2', name: '[TEST] Otra', lastActivity: null } as Subject
const planConTema = {
  id: 'p1', date: '2026-11-06',
  items: [
    { id: 'i0', text: 'Llamar', subjectId: null, subjectName: null, topicId: null, topicName: null },
    { id: 'i1', text: 'Estudiar', subjectId: 's1', subjectName: '[TEST] Psicología', topicId: 't1', topicName: 'Chunking' },
  ],
} as DailyPlan

async function accion(opts: { subjects?: Subject[]; plan?: DailyPlan | null } = {}) {
  const { useNextAction } = await import('./useNextAction')
  const { result } = renderHook(() => useNextAction({ subjects: opts.subjects ?? [materia], plan: opts.plan ?? null }))
  await waitFor(() => expect(result.current).not.toBeNull())
  return result.current!
}

beforeEach(() => {
  getPendiente.mockReset().mockResolvedValue(null)
  getDueCount.mockReset().mockResolvedValue(0)
})

describe('useNextAction (D6)', () => {
  it('con un bloque pendiente de cierre manda "Cerrar bloque pendiente", aunque haya 12 vencidas', async () => {
    getPendiente.mockResolvedValue({ id: 'x', status: 'PendienteDeCierre' })
    getDueCount.mockResolvedValue(12)
    expect(await accion()).toMatchObject({ kind: 'pending', label: 'Cerrar bloque pendiente', to: '/estudiar' })
  })

  it('un ciclo en curso o pausado (no pendiente de cierre) no cuenta como pendiente', async () => {
    getPendiente.mockResolvedValue({ id: 'x', status: 'Pausado' })
    getDueCount.mockResolvedValue(12)
    expect((await accion()).kind).toBe('review')
  })

  it('con 12 vencidas: "Repasar 12 · ~6 min" hacia /repaso-espaciado?limit=20', async () => {
    getDueCount.mockResolvedValue(12)
    expect(await accion()).toMatchObject({ kind: 'review', label: 'Repasar 12 · ~6 min', to: '/repaso-espaciado?limit=20' })
  })

  it('con 45 vencidas: "Repasar 20 de 45 · ~10 min"', async () => {
    getDueCount.mockResolvedValue(45)
    expect(await accion()).toMatchObject({ kind: 'review', label: 'Repasar 20 de 45 · ~10 min', to: '/repaso-espaciado?limit=20' })
  })

  it('con 1 vencida el estimado es de 1 min como mínimo', async () => {
    getDueCount.mockResolvedValue(1)
    expect((await accion()).label).toBe('Repasar 1 · ~1 min')
  })

  it('sin vencidas y con plan: "▶ Estudiar: Chunking" hacia el tema del primer ítem con tema', async () => {
    expect(await accion({ plan: planConTema })).toMatchObject({
      kind: 'plan', label: '▶ Estudiar: Chunking', to: '/estudiar?subject=s1&topic=t1',
    })
  })

  it('sin nada de lo anterior continúa la última materia', async () => {
    expect(await accion()).toMatchObject({ kind: 'continue', label: '▶ Continuar: [TEST] Psicología', to: '/estudiar?subject=s1' })
  })

  it('sin actividad previa invita a elegir una materia', async () => {
    expect(await accion({ subjects: [sinActividad] })).toMatchObject({
      kind: 'start', label: 'Empieza a estudiar: elige una materia', to: '/estudiar',
    })
  })
})
