// change polish-header-and-vocabulary, tarea 6.3 (D8): con ronda más corta el botón dice el número real
// de preguntas y sigue habilitado (pedir 15 teniendo 3 es válido; deshabilitar bloquearía un uso legítimo).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.reject(new Error('sin ronda'))),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() =>
      Promise.resolve([
        { topicId: 't3', topicName: 'Tres', subjectId: 's1', subjectName: 'Mat', difficulty: null, notes: 1, cards: 3, cardsInPractice: 0 },
        { topicId: 't20', topicName: 'Veinte', subjectId: 's1', subjectName: 'Mat', difficulty: null, notes: 1, cards: 20, cardsInPractice: 0 },
      ]),
    ),
  },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

describe('RoundsPage: botón con ronda más corta (D8)', () => {
  it('dice "Empezar ronda (3 preguntas)" y queda habilitado', async () => {
    const user = userEvent.setup()
    const { RoundsPage } = await import('./RoundsPage')
    render(<MemoryRouter><RoundsPage /></MemoryRouter>)
    await user.click(await screen.findByLabelText(/Tres/))
    const boton = screen.getByRole('button', { name: /Empezar ronda \(3 preguntas\)/ })
    expect(boton).toBeEnabled()
  })

  it('sin ronda más corta sigue contando temas', async () => {
    const user = userEvent.setup()
    const { RoundsPage } = await import('./RoundsPage')
    render(<MemoryRouter><RoundsPage /></MemoryRouter>)
    await user.click(await screen.findByLabelText(/Veinte/))
    expect(screen.getByRole('button', { name: /Empezar ronda \(1 tema\)/ })).toBeEnabled()
  })
})
