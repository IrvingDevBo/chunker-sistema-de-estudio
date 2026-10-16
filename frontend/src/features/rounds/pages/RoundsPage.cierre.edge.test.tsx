// Pasada independiente (modo B): bordes del cierre guiado de ronda.
// Sin topicIds (ronda vieja / backend sin el campo) el paso final cae a /repaso sin filtro.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RoundDetail } from '../types'

let detalle: RoundDetail
let cerrada = true

const item = {
  answerId: 'a1', order: 1, cardId: 'c1', question: '¿Qué es una ronda?', answer: 'Un simulacro',
  topicName: 'Álgebra', subjectName: 'Materia', subjectColor: null, myAnswer: 'algo', result: null,
  metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
}
const base: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'Intercalada', createdAt: '2026-01-01', closedAt: '2026-01-01T10:00:00Z',
  topics: ['Álgebra'], items: [item],
}

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([{
      id: 'r1', date: '2026-01-01', mode: 'Intercalada', closedAt: cerrada ? '2026-01-01T10:00:00Z' : null,
      topics: ['Álgebra'], total: 1, answered: 1,
    }])),
    getOpen: vi.fn(() => Promise.resolve(null)),
    get: vi.fn(() => Promise.resolve(detalle)),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

async function abrir() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
  await userEvent.click(await screen.findByRole('button', { name: /Intercalada/ }))
}

describe('RoundsPage — cierre guiado, bordes', () => {
  beforeEach(() => {
    cerrada = true
  })

  it('sin topicIds el paso "Calificá en repaso" cae a /repaso sin filtro', async () => {
    detalle = { ...base }
    await abrir()
    const seq = await screen.findByRole('region', { name: /Cerrá la ronda/i })
    expect(within(seq).getByRole('link', { name: /Calificá en repaso/ })).toHaveAttribute('href', '/repaso')
  })

  it('con topicIds vacío también cae a /repaso (nunca "?topics=")', async () => {
    detalle = { ...base, topicIds: [] }
    await abrir()
    const seq = await screen.findByRole('region', { name: /Cerrá la ronda/i })
    expect(within(seq).getByRole('link', { name: /Calificá en repaso/ })).toHaveAttribute('href', '/repaso')
  })

  it('con un solo tema el href lleva ese único id', async () => {
    detalle = { ...base, topicIds: ['solo'] }
    await abrir()
    const seq = await screen.findByRole('region', { name: /Cerrá la ronda/i })
    expect(within(seq).getByRole('link', { name: /Calificá en repaso/ })).toHaveAttribute('href', '/repaso?topics=solo')
  })

  it('una ronda NO cerrada no muestra la secuencia de cierre', async () => {
    cerrada = false
    detalle = { ...base, closedAt: null, topicIds: ['t1'] }
    await abrir()
    await screen.findByText(/¿Qué es una ronda\?/)
    expect(screen.queryByRole('region', { name: /Cerrá la ronda/i })).toBeNull()
    expect(screen.queryByText(/Calificá en repaso/)).toBeNull()
  })
})
