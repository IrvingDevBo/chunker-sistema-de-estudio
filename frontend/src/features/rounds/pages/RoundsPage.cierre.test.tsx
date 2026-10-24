// Cierre de la práctica (change separar-practica-y-repaso-espaciado, decisión 6): al cerrar,
// la secuencia YA NO empuja a "Calificá en repaso" (calificar con memoria fresca inflaría los
// intervalos). En su lugar guía a APROBAR el tema desde su materia. Se conserva "Copiar para
// evaluar" y el resto de la pantalla.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { RoundDetail } from '../types'

const rondaCerrada: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'Intercalada', createdAt: '2026-01-01', closedAt: '2026-01-01T10:00:00Z',
  topics: ['Álgebra', 'Geometría'], topicIds: ['t1', 't2'],
  items: [{
    answerId: 'a1', order: 1, cardId: 'c1', question: '¿Qué es una ronda?', answer: 'Un simulacro',
    topicName: 'Álgebra', subjectName: 'Materia', subjectColor: null, myAnswer: 'algo', result: null,
    metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
  }],
}

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([{
      id: 'r1', date: '2026-01-01', mode: 'Intercalada', closedAt: '2026-01-01T10:00:00Z',
      topics: ['Álgebra', 'Geometría'], total: 1, answered: 1,
    }])),
    getOpen: vi.fn(() => Promise.resolve(null)),
    get: vi.fn(() => Promise.resolve(rondaCerrada)),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

async function abrirDetalleCerrado() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
  await userEvent.click(await screen.findByRole('button', { name: /Intercalada/ }))
  return await screen.findByRole('region', { name: /Cierra la ronda/i })
}

describe('RoundsPage — cierre de la práctica', () => {
  it('YA NO ofrece "Calificá en repaso": ese empujón a calificar con memoria fresca se quitó', async () => {
    const secuencia = await abrirDetalleCerrado()
    expect(within(secuencia).queryByRole('link', { name: /Calificá en repaso/ })).toBeNull()
    expect(within(secuencia).queryByRole('link', { name: /Repasar todo/ })).toBeNull()
  })

  it('guía a APROBAR el tema desde su materia (no a calificar con memoria fresca)', async () => {
    const secuencia = await abrirDetalleCerrado()
    expect(within(secuencia).getAllByText(/aprob/i).length).toBeGreaterThan(0)
    expect(within(secuencia).getByText(/no mueve el calendario/i)).toBeInTheDocument()
  })

  it('conserva "Copiar para evaluar" y no obliga: el resto de la pantalla sigue disponible', async () => {
    await abrirDetalleCerrado()
    expect(screen.getByRole('button', { name: /Copiar para evaluar/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Volver a rondas/ })).toBeInTheDocument()
  })
})
