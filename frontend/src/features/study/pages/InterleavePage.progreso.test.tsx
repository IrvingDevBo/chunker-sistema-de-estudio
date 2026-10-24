// Progreso de la sesión intercalada: al quitar la cabecera propia (navegación global),
// "n de N" vive dentro de la tarjeta, igual que el repaso.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

const carta = (n: number) => ({
  cardId: `c${n}`, question: `Pregunta ${n}`, answer: `Respuesta ${n}`, noteTitle: 'N',
  topicName: 'Tema', subjectName: 'Materia', subjectColor: null, competenceIllusion: false, metaphor: null,
})
vi.mock('../services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() => Promise.resolve([])),
    getInterleaved: vi.fn(() => Promise.resolve({ topics: ['Tema'], cards: [carta(1), carta(2)] })),
  },
}))

describe('InterleavePage — progreso dentro de la tarjeta', () => {
  it('muestra "1 de 2" en la tarjeta', async () => {
    const { InterleavePage } = await import('./InterleavePage')
    render(<MemoryRouter><InterleavePage /></MemoryRouter>)
    await userEvent.click(screen.getByRole('button', { name: /Sugerir automáticamente/ }))
    await screen.findByText('Pregunta 1')
    expect(screen.getByText(/1 de 2/)).toBeInTheDocument()
  })
})
