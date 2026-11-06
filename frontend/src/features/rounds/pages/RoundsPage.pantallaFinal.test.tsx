// Change flujos-diarios-completos, tarea 5.3 (spec guided-closure, D7): la pantalla final de la ronda usa la
// estructura común. Con fallas o marcas, la principal es "Revisar con IA (n)"; sin ellas, la acción del tablero.
// "Practicar de nuevo" y "Repasar todo" son secundarias; NO hay "calificar en repaso" (decisión 6 de
// separar-practica-y-repaso-espaciado); ningún texto visible llama "cierre" a esta pantalla.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RoundDetail, RoundItem } from '../types'

let detalle: RoundDetail

const item = (n: number, over: Partial<RoundItem> = {}): RoundItem => ({
  answerId: `a${n}`, order: n, cardId: `c${n}`, question: `¿Pregunta ${n}?`, answer: `Respuesta ${n}`,
  topicName: 'Álgebra', subjectName: 'Materia', subjectColor: null, myAnswer: 'algo', result: 'Saque',
  metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null, ...over,
} as RoundItem)

const rondaCon = (items: RoundItem[]): RoundDetail => ({
  id: 'r1', date: '2026-01-01', mode: 'Intercalada', createdAt: '2026-01-01', closedAt: '2026-01-01T10:00:00Z',
  topics: ['Álgebra'], topicIds: ['t1'], items,
})

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([{
      id: 'r1', date: '2026-01-01', mode: 'Intercalada', closedAt: '2026-01-01T10:00:00Z', topics: ['Álgebra'], total: 4, answered: 4,
    }])),
    getOpen: vi.fn(() => Promise.resolve(null)),
    get: vi.fn(() => Promise.resolve(detalle)),
  },
}))
vi.mock('../../study/services/studyService', () => ({ studyService: { getHardStart: vi.fn(() => Promise.resolve([])) } }))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))
// La acción del tablero (useNextAction): sin pendiente, 12 vencidas, sin plan y sin materias.
vi.mock('../../pomodoro/services/pomodoroService', () => ({ pomodoroService: { getPendiente: vi.fn(() => Promise.resolve(null)) } }))
vi.mock('../../cards/services/cardsService', () => ({ cardsService: { getDueCount: vi.fn(() => Promise.resolve(12)) } }))
vi.mock('../../subjects/services/subjectsService', () => ({ subjectsService: { getAll: vi.fn(() => Promise.resolve([])) } }))
vi.mock('../../plans/services/plansService', () => ({ plansService: { getToday: vi.fn(() => Promise.resolve(null)) } }))

async function abrirFinal() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
  await userEvent.click(await screen.findByRole('button', { name: /Intercalada/ }))
  return await screen.findByRole('region', { name: /Pantalla final de la ronda/i })
}

beforeEach(() => {
  detalle = rondaCon([item(1), item(2), item(3), item(4)])
})

describe('RoundsPage — pantalla final de la ronda (D7)', () => {
  it('con 4 falladas la acción principal es "Revisar con IA (4)"', async () => {
    detalle = rondaCon([1, 2, 3, 4].map((n) => item(n, { result: 'Falle' })))
    const final = await abrirFinal()

    const acciones = Array.from(final.querySelectorAll('.final-acciones > *')).map((e) => e.textContent)
    expect(acciones[0]).toBe('Revisar con IA (4)')
    expect(within(final).getByRole('button', { name: 'Revisar con IA (4)' })).not.toHaveClass('secundario')
  })

  it('una tarjeta marcada también cuenta para "Revisar con IA"', async () => {
    detalle = rondaCon([item(1, { questionFlagged: true }), item(2), item(3, { result: 'Falle' }), item(4)])
    const final = await abrirFinal()

    expect(within(final).getByRole('button', { name: 'Revisar con IA (2)' })).toBeInTheDocument()
  })

  it('sin fallas ni marcas y con 12 vencidas la principal es "Repasar 12 · ~6 min"', async () => {
    const final = await abrirFinal()

    const principal = await within(final).findByRole('link', { name: 'Repasar 12 · ~6 min' })
    expect(principal).toHaveAttribute('href', '/repaso-espaciado?limit=20')
    expect(principal).not.toHaveClass('secundario')
    expect(within(final).queryByRole('button', { name: /Revisar con IA/ })).toBeNull()
  })

  it('"Practicar de nuevo" y "Repasar todo" son secundarias y no hay "calificar en repaso"', async () => {
    const final = await abrirFinal()

    expect(within(final).getByRole('button', { name: 'Practicar de nuevo' })).toHaveClass('secundario')
    const todo = within(final).getByRole('link', { name: 'Repasar todo' })
    expect(todo).toHaveClass('secundario')
    expect(todo).toHaveAttribute('href', '/repaso-espaciado')
    expect(document.body.textContent).not.toMatch(/calific[aá] en repaso/i)
    expect(within(final).getByRole('link', { name: 'Volver al tablero' })).toBeInTheDocument()
  })

  it('ningún texto visible llama "cierre" a la pantalla', async () => {
    await abrirFinal()
    expect(document.body.textContent).not.toMatch(/cierre/i)
  })
})
