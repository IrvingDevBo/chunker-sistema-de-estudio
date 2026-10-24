// Sesión de repaso (change polish-ui-and-ux, spec review-session): atajos integrados,
// progreso dentro de la tarjeta e intervalo previsto solo en tarjetas nuevas.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { DueCard } from '../types'

function makeCard(id: string, overrides: Partial<DueCard> = {}): DueCard {
  return {
    cardId: id,
    question: `Pregunta ${id}`,
    answer: `Respuesta ${id}`,
    noteTitle: 'Nota',
    topicName: 'Tema',
    subjectName: 'Materia',
    subjectColor: null,
    competenceIllusion: false,
    metaphor: null,
    isNew: false,
    intervalPreview: null,
    ...overrides,
  }
}

let queue: DueCard[] = []
const reviewMock = vi.fn((_id: string, _grade: string) => Promise.resolve({ nextReview: '2026-10-25T12:00:00Z' }))

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve(queue)),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: (id: string, grade: string) => reviewMock(id, grade),
  },
}))

async function renderPage() {
  const { ReviewPage } = await import('./ReviewPage')
  render(<MemoryRouter><ReviewPage /></MemoryRouter>)
}

beforeEach(() => {
  reviewMock.mockClear()
})

describe('ReviewPage — atajos de teclado', () => {
  it('Espacio revela la respuesta', async () => {
    queue = [makeCard('a')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard(' ')
    expect(screen.getByText('Respuesta a')).toBeInTheDocument()
  })

  it('con la respuesta revelada, la tecla 3 califica Bien; antes de revelar no califica', async () => {
    queue = [makeCard('a'), makeCard('b')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard('3')
    expect(reviewMock).not.toHaveBeenCalled()

    await userEvent.keyboard('{Enter}3')
    expect(reviewMock).toHaveBeenCalledWith('a', 'bien')
  })

  it('muestra la tecla de cada botón de calificación al revelar', async () => {
    queue = [makeCard('a')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard(' ')
    for (const [name, key] of [['Otra vez', '1'], ['Difícil', '2'], ['Bien', '3'], ['Fácil', '4']]) {
      const button = screen.getByRole('button', { name: new RegExp(name) })
      expect(button.querySelector('kbd')?.textContent).toBe(key)
    }
  })
})

describe('ReviewPage — progreso dentro de la tarjeta', () => {
  it('muestra "1 de 4" y, tras calificar la primera, "2 de 4"', async () => {
    queue = [makeCard('a'), makeCard('b'), makeCard('c'), makeCard('d')]
    await renderPage()
    await screen.findByText('Pregunta a')
    expect(screen.getByText('1 de 4')).toBeInTheDocument()

    await userEvent.keyboard(' 3')
    await screen.findByText('2 de 4')
  })
})

describe('ReviewPage — intervalo previsto', () => {
  it('en tarjeta nueva, cada botón muestra cuándo volvería', async () => {
    queue = [makeCard('a', { isNew: true, intervalPreview: { again: 0, hard: 1, good: 1, easy: 2 } })]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard(' ')
    expect(screen.getByRole('button', { name: /Otra vez/ })).toHaveTextContent('hoy')
    expect(screen.getByRole('button', { name: /Difícil/ })).toHaveTextContent('1 día')
    expect(screen.getByRole('button', { name: /Bien/ })).toHaveTextContent('1 día')
    expect(screen.getByRole('button', { name: /Fácil/ })).toHaveTextContent('2 días')
  })

  it('en tarjeta madura, los botones no muestran intervalo', async () => {
    queue = [makeCard('a', { isNew: false, intervalPreview: null })]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard(' ')
    for (const name of [/Otra vez/, /Difícil/, /Bien/, /Fácil/]) {
      expect(screen.getByRole('button', { name })).not.toHaveTextContent(/hoy|día/)
    }
  })
})
