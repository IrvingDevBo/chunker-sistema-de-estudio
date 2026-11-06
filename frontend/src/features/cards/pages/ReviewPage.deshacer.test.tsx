// Change flujos-diarios-completos, tarea 2.9 (spec review-session, D1): tras calificar aparece
// «Calificada «Bien»» con "Deshacer" durante 5 s. Deshacer devuelve la MISMA tarjeta, sin revelar,
// retrocede el progreso y no deja la tarjeta duplicada en la cola ("Otra vez" la reencola).
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { DueCard } from '../types'

function makeCard(id: string): DueCard {
  return {
    cardId: id, question: `Pregunta ${id}`, answer: `Respuesta ${id}`, noteTitle: 'Nota', topicName: 'Tema',
    subjectName: 'Materia', subjectColor: null, competenceIllusion: false, metaphor: null, isNew: false,
    intervalPreview: null,
  }
}

const previa = { interval: 3, easeFactor: 2.5, repetitions: 2, nextReview: '2026-10-05T00:00:00Z', lastResult: 'bien' }
let queue: DueCard[] = []
const reviewMock = vi.fn((_id: string, _grade: string) =>
  Promise.resolve({ nextReview: '2026-10-25T12:00:00Z', reviewLogId: 'log1', previousSchedule: previa }))
const undoMock = vi.fn((_id: string, _body: unknown) => Promise.resolve({}))

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve(queue)),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: (id: string, grade: string) => reviewMock(id, grade),
    undoReview: (id: string, body: unknown) => undoMock(id, body),
    getNext: vi.fn(() => Promise.resolve(null)),
    getDueCount: vi.fn(() => Promise.resolve(0)),
  },
}))

async function renderPage() {
  const { ReviewPage } = await import('./ReviewPage')
  render(<MemoryRouter><ReviewPage /></MemoryRouter>)
}

function userConTimers() {
  return userEvent.setup({ advanceTimers: vi.advanceTimersByTime })
}

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  reviewMock.mockClear()
  undoMock.mockClear()
})
afterEach(() => vi.useRealTimers())

describe('ReviewPage — deshacer la última calificación (D1)', () => {
  it('tras calificar «Bien» aparece el aviso con Deshacer; al pulsarlo vuelve la misma tarjeta sin revelar', async () => {
    const user = userConTimers()
    queue = [makeCard('a'), makeCard('b')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await user.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    await user.click(screen.getByRole('button', { name: /^Bien/ }))

    expect(await screen.findByText(/Calificada «Bien»/)).toBeInTheDocument()
    expect(screen.getByText('Pregunta b')).toBeInTheDocument()
    expect(screen.getByText('2 de 2')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Deshacer' }))

    expect(undoMock).toHaveBeenCalledWith('a', { reviewLogId: 'log1', previous: previa })
    expect(await screen.findByText('Pregunta a')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Mostrar respuesta' })).toBeInTheDocument()
    expect(screen.queryByText('Respuesta a')).not.toBeInTheDocument()
    expect(screen.getByText('1 de 2')).toBeInTheDocument()
  })

  it('a los 5 segundos el botón Deshacer desaparece', async () => {
    const user = userConTimers()
    queue = [makeCard('a'), makeCard('b')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await user.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    await user.click(screen.getByRole('button', { name: /^Bien/ }))
    expect(await screen.findByRole('button', { name: 'Deshacer' })).toBeInTheDocument()

    await act(async () => { vi.advanceTimersByTime(5100) })

    expect(screen.queryByRole('button', { name: 'Deshacer' })).not.toBeInTheDocument()
  })

  it('con «Otra vez» y deshacer, la cola no queda con la tarjeta duplicada', async () => {
    const user = userConTimers()
    queue = [makeCard('a'), makeCard('b')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await user.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    await user.click(screen.getByRole('button', { name: /^Otra vez/ }))
    expect(await screen.findByText('Pregunta b')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Deshacer' }))
    expect(await screen.findByText('Pregunta a')).toBeInTheDocument()

    // Calificar a y b "Bien": si "a" estuviera duplicada, la cola no terminaría.
    await user.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    await user.click(screen.getByRole('button', { name: /^Bien/ }))
    await screen.findByText('Pregunta b')
    await user.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    await user.click(screen.getByRole('button', { name: /^Bien/ }))

    expect(await screen.findByText(/Repasaste 2 tarjetas/)).toBeInTheDocument()
  })
})
