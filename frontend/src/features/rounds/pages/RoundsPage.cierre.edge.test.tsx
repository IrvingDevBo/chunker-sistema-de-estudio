// Bordes del cierre de la práctica (change separar-practica-y-repaso-espaciado):
// el paso "Calificá en repaso" se quitó, así que ya no hay deep-link a /repaso con topics;
// lo que queda por cubrir es que el empujón a calificar NO aparece, y que una ronda
// no cerrada no muestra la sección de cierre.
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

describe('RoundsPage — cierre de la práctica, bordes', () => {
  beforeEach(() => {
    cerrada = true
  })

  it('la sección de cierre NO contiene ningún empujón a "Calificá en repaso" (con o sin topicIds)', async () => {
    detalle = { ...base, topicIds: ['solo'] }
    await abrir()
    const seq = await screen.findByRole('region', { name: /Pantalla final de la ronda/i })
    expect(within(seq).queryByRole('link', { name: /Calificá en repaso/ })).toBeNull()
    // Sí guía a aprobar el tema desde su materia.
    expect(within(seq).getAllByText(/aprob/i).length).toBeGreaterThan(0)
  })

  it('una ronda NO cerrada no muestra la secuencia de cierre', async () => {
    cerrada = false
    detalle = { ...base, closedAt: null, topicIds: ['t1'] }
    await abrir()
    await screen.findByText(/¿Qué es una ronda\?/)
    expect(screen.queryByRole('region', { name: /Pantalla final de la ronda/i })).toBeNull()
    expect(screen.queryByText(/Calificá en repaso/)).toBeNull()
  })
})
