// Señal de enfoque en rondas: presente mientras se escribe la respuesta, ausente al revelar.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { RoundDetail } from '../types'

const ronda: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'PorTema', createdAt: '2026-01-01', closedAt: null,
  topics: ['Tema'],
  items: [{
    answerId: 'a1', order: 1, cardId: 'c1', question: '¿Qué es una ronda?', answer: 'Un simulacro',
    topicName: 'Tema', subjectName: 'Materia', subjectColor: null, myAnswer: null, result: null,
    metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
  }],
}

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.resolve(ronda)),
    saveAnswer: vi.fn(() => Promise.resolve()),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

describe('RoundsPage — señal de enfoque', () => {
  it('muestra la señal al escribir la respuesta y la oculta al revelar', async () => {
    const { RoundsPage } = await import('./RoundsPage')
    render(<MemoryRouter><RoundsPage /></MemoryRouter>)

    await userEvent.click(await screen.findByRole('button', { name: /Retomar ronda/ }))
    await screen.findByText('¿Qué es una ronda?')
    expect(screen.getByText(/Recuperá de memoria/)).toBeInTheDocument()

    await userEvent.type(screen.getByPlaceholderText(/Escribe lo que recuerdes/), 'mi respuesta')
    await userEvent.click(screen.getByRole('button', { name: 'Revelar respuesta oficial' }))

    await screen.findByText('Un simulacro')
    expect(screen.queryByText(/Recuperá de memoria/)).not.toBeInTheDocument()
  })
})
