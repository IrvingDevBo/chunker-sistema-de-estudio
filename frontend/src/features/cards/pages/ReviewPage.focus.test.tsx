// Señal de enfoque (change tema-claro-oscuro-y-paleta, spec visual-theme):
// visible mientras se ve la pregunta (recuperación), ausente al revelar.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { DueCard } from '../types'

const card: DueCard = {
  cardId: 'c1',
  question: '¿Qué es un chunk?',
  answer: 'Una pieza de conocimiento',
  noteTitle: 'Nota',
  topicName: 'Tema',
  subjectName: 'Materia',
  subjectColor: null,
  competenceIllusion: false,
  metaphor: null,
  isNew: false,
  intervalPreview: null,
}

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve([card])),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: vi.fn(),
  },
}))

describe('ReviewPage — señal de enfoque', () => {
  it('muestra la señal con la pregunta y la oculta tras "Mostrar respuesta"', async () => {
    const { ReviewPage } = await import('./ReviewPage')
    render(<MemoryRouter><ReviewPage /></MemoryRouter>)

    await screen.findByText('¿Qué es un chunk?')
    expect(screen.getByText(/Recupera de memoria/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))

    expect(screen.queryByText(/Recupera de memoria/)).not.toBeInTheDocument()
  })
})
