// Cierre guiado de ronda (GRUPO 7): al cerrar, secuencia de pasos con "Calificá en repaso"
// como paso final destacado, acotado a los temas de la ronda, más el mensaje de metodología.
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
  return await screen.findByRole('region', { name: /Cerrá la ronda/i })
}

describe('RoundsPage — cierre guiado de ronda', () => {
  it('muestra la secuencia con "Calificá en repaso" como paso final destacado hacia los temas de la ronda', async () => {
    const secuencia = await abrirDetalleCerrado()
    const link = within(secuencia).getByRole('link', { name: /Calificá en repaso/ })
    expect(link).toHaveAttribute('href', '/repaso?topics=t1,t2')
    expect(link.className).toMatch(/boton-link/)
    expect(within(secuencia).getByText(/sola no entra a la agenda de repaso/i)).toBeInTheDocument()
  })

  it('conserva "Copiar para evaluar" y no obliga: el resto de la pantalla sigue disponible', async () => {
    await abrirDetalleCerrado()
    expect(screen.getByRole('button', { name: /Copiar para evaluar/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Volver a rondas/ })).toBeInTheDocument()
  })

  it('explica la metodología y ofrece "Repasar todo" sin filtro de tema', async () => {
    const secuencia = await abrirDetalleCerrado()
    expect(within(secuencia).getByText(/repaso espaciado e intercalado/i)).toBeInTheDocument()
    const todo = within(secuencia).getByRole('link', { name: /Repasar todo/ })
    expect(todo).toHaveAttribute('href', '/repaso')
  })
})
