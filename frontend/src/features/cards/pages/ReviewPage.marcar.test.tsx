// Tarea 6.5 (spec ai-tutor-review): en el repaso, "Marcar para revisar" aparece TRAS revelar la
// respuesta y NO cambia la calificación ni la agenda (solo deja la marca).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { DueCard } from '../types'

const setReviewRequest = vi.fn((..._a: unknown[]) => Promise.resolve({}))
const review = vi.fn((..._a: unknown[]) => Promise.resolve({}))

const carta: DueCard = {
  cardId: 'c1', question: '¿P?', answer: 'R', noteTitle: 'Nota', topicName: 'Tema',
  subjectName: 'Materia', subjectColor: null, competenceIllusion: false, metaphor: null,
  isNew: false, intervalPreview: null,
}

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve([carta])),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: (...a: unknown[]) => review(...a),
    setReviewRequest: (...a: unknown[]) => setReviewRequest(...a),
  },
}))

beforeEach(() => {
  setReviewRequest.mockClear()
  review.mockClear()
})

async function render_() {
  const { ReviewPage } = await import('./ReviewPage')
  render(<MemoryRouter initialEntries={['/repaso-espaciado']}><ReviewPage /></MemoryRouter>)
}

describe('ReviewPage — Marcar para revisar (6.5)', () => {
  it('la opción aparece solo tras revelar y marca sin calificar', async () => {
    const user = userEvent.setup()
    await render_()

    await screen.findByText('¿P?')
    // Antes de revelar no está.
    expect(screen.queryByRole('button', { name: 'Marcar para revisar' })).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    await user.click(screen.getByRole('button', { name: 'Marcar para revisar' }))

    expect(setReviewRequest).toHaveBeenCalledWith('c1', true)
    expect(review).not.toHaveBeenCalled() // marcar no califica
    expect(await screen.findByText('Marcada para revisar')).toBeInTheDocument()
  })
})
