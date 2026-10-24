// Progreso de la ronda: al quitar la cabecera propia (navegación global), "n de N" y la
// modalidad viven dentro de la tarjeta, igual que el repaso.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { RoundDetail } from '../types'

const item = (n: number) => ({
  answerId: `a${n}`, order: n, cardId: `c${n}`, question: `Pregunta ${n}`, answer: `Respuesta ${n}`,
  topicName: 'Tema', subjectName: 'Materia', subjectColor: null, myAnswer: null, result: null,
  metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
})
const ronda: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'Turbo', createdAt: '2026-01-01', closedAt: null,
  topics: ['Tema'], items: [item(1), item(2)],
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

describe('RoundsPage — progreso dentro de la tarjeta', () => {
  it('muestra "1 de 2" y la modalidad en la tarjeta de la pregunta', async () => {
    const { RoundsPage } = await import('./RoundsPage')
    render(<MemoryRouter><RoundsPage /></MemoryRouter>)
    await userEvent.click(await screen.findByRole('button', { name: /Retomar ronda/ }))
    await screen.findByText('Pregunta 1')
    expect(screen.getByText(/1 de 2/)).toBeInTheDocument()
    expect(screen.getByText(/Turbo/)).toBeInTheDocument()
  })
})
