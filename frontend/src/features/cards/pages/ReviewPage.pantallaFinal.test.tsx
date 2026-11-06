// Change flujos-diarios-completos, tarea 5.7 (spec review-session, D7): pantalla final del repaso con la
// estructura común, y pantalla de "nada que repasar" con el próximo vencimiento.
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { DueCard } from '../types'

const card = (i: number): DueCard => ({
  cardId: `c${i}`, question: `Pregunta c${i}`, answer: `Respuesta c${i}`, noteTitle: 'N', topicName: 'T',
  subjectName: 'M', subjectColor: null, competenceIllusion: false, metaphor: null, isNew: false, intervalPreview: null,
})

let queue: DueCard[] = []
let proximo: { date: string; count: number } | null = null
let plan: unknown = null
const reviewMock = vi.fn((_id: string, _g: string) => Promise.resolve({ nextReview: '2026-11-20T12:00:00Z' }))
const forSelection = vi.fn((_ids: string[]) => Promise.resolve({ prompt: 'PROMPT' }))
const copiar = vi.fn((_t: string) => Promise.resolve(true))

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve(queue)),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: (id: string, g: string) => reviewMock(id, g),
    getNext: vi.fn(() => Promise.resolve(proximo)),
    getDueCount: vi.fn(() => Promise.resolve(0)),
  },
}))
vi.mock('../../pomodoro/services/pomodoroService', () => ({ pomodoroService: { getPendiente: vi.fn(() => Promise.resolve(null)) } }))
vi.mock('../../subjects/services/subjectsService', () => ({ subjectsService: { getAll: vi.fn(() => Promise.resolve([])) } }))
vi.mock('../../plans/services/plansService', () => ({ plansService: { getToday: vi.fn(() => Promise.resolve(plan)) } }))
vi.mock('../../import/services/tutorReviewService', () => ({ tutorReviewService: { forSelection: (...a: unknown[]) => forSelection(...(a as [string[]])) } }))
vi.mock('../../../shared/utils/clipboard', () => ({ copiarAlPortapapeles: (t: string) => copiar(t) }))

async function renderPage(url = '/repaso-espaciado') {
  const { ReviewPage } = await import('./ReviewPage')
  render(<MemoryRouter initialEntries={[url]}><ReviewPage /></MemoryRouter>)
}

/** Califica toda la cola: las primeras `otraVez` veces con "Otra vez" (1) y el resto con "Bien" (3). */
async function terminarCola(user: ReturnType<typeof userEvent.setup>, tarjetas: number, otraVez: number) {
  for (let k = 0; k < tarjetas + otraVez; k++) {
    const q = (await screen.findByText(/^Pregunta c\d+$/)).textContent!
    await user.keyboard(' ')
    await user.keyboard(k < otraVez ? '1' : '3')
    await waitFor(() => expect(reviewMock).toHaveBeenCalledTimes(k + 1))
    if (k < tarjetas + otraVez - 1) await waitFor(() => expect(screen.queryByText(q)).toBeNull())
  }
}

beforeEach(() => {
  queue = []
  proximo = null
  plan = null
  reviewMock.mockClear()
  forSelection.mockClear()
  copiar.mockClear()
})

describe('ReviewPage — pantalla final (D7)', () => {
  it('con 3 "Otra vez" dice cuántas repasó y la principal es "Revisar con IA (3)" sobre esas 3', async () => {
    const user = userEvent.setup()
    queue = Array.from({ length: 12 }, (_, i) => card(i + 1))
    await renderPage()
    await screen.findByText('Pregunta c1')

    await terminarCola(user, 12, 3)

    expect(await screen.findByText('Cola completada')).toBeInTheDocument()
    expect(screen.getByText('Repasaste 12 tarjetas · 3 con «Otra vez»')).toBeInTheDocument()
    const principal = screen.getByRole('button', { name: 'Revisar con IA (3)' })
    expect(principal).not.toHaveClass('secundario')

    await user.click(principal)
    expect(forSelection).toHaveBeenCalledTimes(1)
    expect([...forSelection.mock.calls[0][0]].sort()).toEqual(['c1', 'c2', 'c3'])
    expect(copiar).toHaveBeenCalledWith('PROMPT')
  })

  it('sin fallas la principal es la acción del tablero (aquí, estudiar el tema del plan)', async () => {
    const user = userEvent.setup()
    queue = [card(1)]
    plan = { id: 'p', date: '2026-11-06', items: [{ id: 'i', text: 'x', subjectId: 's1', subjectName: 'M', topicId: 't1', topicName: 'Chunking' }] }
    await renderPage()
    await screen.findByText('Pregunta c1')

    await terminarCola(user, 1, 0)

    expect(await screen.findByText('Repasaste 1 tarjeta')).toBeInTheDocument()
    const principal = await screen.findByRole('link', { name: '▶ Estudiar: Chunking' })
    expect(principal).toHaveAttribute('href', '/estudiar?subject=s1&topic=t1')
    expect(screen.queryByRole('button', { name: /Revisar con IA/ })).toBeNull()
  })

  it('"Seguir con las de mañana" es un enlace pequeño con su advertencia, no la acción principal', async () => {
    const user = userEvent.setup()
    queue = [card(1)]
    await renderPage()
    await screen.findByText('Pregunta c1')

    await terminarCola(user, 1, 0)

    const seguir = await screen.findByRole('button', { name: 'Seguir con las de mañana' })
    expect(seguir).toHaveClass('secundario')
    expect(seguir).toHaveClass('pequeno')
    expect(screen.getByText('Adelantar acorta el beneficio del espaciado. Úsalo solo si mañana no podrás repasar.')).toBeInTheDocument()
  })
})

describe('ReviewPage — nada que repasar (D7)', () => {
  it('con agenda futura dice cuándo vence el próximo y ofrece "Ir a Practicar"', async () => {
    proximo = { date: '2026-11-12T18:00:00Z', count: 5 }
    await renderPage()

    expect(await screen.findByText('Nada vence hoy')).toBeInTheDocument()
    expect(await screen.findByText(/Próximo repaso: .*\(5\)/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Ir a Practicar' })).toHaveAttribute('href', '/practicar')
  })

  it('sin ninguna tarjeta agendada lo dice, sin inventar una fecha', async () => {
    proximo = null
    await renderPage()

    expect(await screen.findByText('Nada que repasar')).toBeInTheDocument()
    expect(await screen.findByText('Todavía no hay tarjetas agendadas: se agendan al aprobar un tema.')).toBeInTheDocument()
    expect(screen.queryByText(/Próximo repaso/)).toBeNull()
    expect(screen.getByRole('link', { name: 'Ir a Practicar' })).toBeInTheDocument()
    const final = screen.getByRole('region', { name: 'Nada que repasar' })
    expect(within(final).getByRole('link', { name: 'Volver al tablero' })).toBeInTheDocument()
  })
})
