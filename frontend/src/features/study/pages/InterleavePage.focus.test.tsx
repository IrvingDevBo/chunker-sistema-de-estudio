// Señal de enfoque en intercalado: visible con la pregunta, ausente al mostrar la respuesta.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() => Promise.resolve([])),
    getInterleaved: vi.fn(() => Promise.resolve({
      topics: ['Tema'],
      cards: [{
        cardId: 'c1', question: '¿Qué es intercalar?', answer: 'Mezclar temas', noteTitle: 'N',
        topicName: 'Tema', subjectName: 'Materia', subjectColor: null, competenceIllusion: false, metaphor: null,
      }],
    })),
  },
}))

describe('InterleavePage — señal de enfoque', () => {
  it('muestra la señal con la pregunta y la oculta al mostrar la respuesta', async () => {
    const { InterleavePage } = await import('./InterleavePage')
    render(<MemoryRouter><InterleavePage /></MemoryRouter>)

    await userEvent.click(screen.getByRole('button', { name: /Sugerir automáticamente/ }))
    await screen.findByText('¿Qué es intercalar?')
    expect(screen.getByText(/Recupera de memoria/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))

    expect(screen.queryByText(/Recupera de memoria/)).not.toBeInTheDocument()
  })
})
