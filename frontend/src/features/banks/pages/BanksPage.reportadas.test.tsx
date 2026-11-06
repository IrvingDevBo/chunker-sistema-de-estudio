// Tarea 6.5 (spec ai-tutor-review, "El panel de reportadas ofrece revisar con IA"): el panel ofrece
// "Revisar con IA" sobre las tarjetas reportadas (prompt de selección) y muestra "falló 3 veces".
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { TarjetaReportada } from '../../study/types'

const forSelection = vi.fn()
const copiar = vi.fn((_t: string) => Promise.resolve(true))

const reportada: TarjetaReportada = {
  cardId: 'c1', question: 'Pregunta reportada', noteId: 'n1', topicName: 'Tema', subjectName: 'Materia',
  subjectId: 's1', topicId: 't1', questionProblem: false, metaphorProblem: false, remarks: [],
  lastFlaggedAt: '2026-10-01T00:00:00Z', failedThreeTimes: true,
  origins: ['ReviewFlag', 'Fails'],
}

vi.mock('../../../shared/utils/clipboard', () => ({ copiarAlPortapapeles: (t: string) => copiar(t) }))
vi.mock('../../import/services/tutorReviewService', () => ({ tutorReviewService: { forSelection: (...a: unknown[]) => forSelection(...a) } }))
vi.mock('../../subjects/services/subjectsService', () => ({ subjectsService: { getAll: () => Promise.resolve([]) } }))
vi.mock('../../topics/services/topicsService', () => ({ topicsService: { getBySubject: () => Promise.resolve([]) } }))
vi.mock('../services/banksService', async (orig) => {
  const real = await orig<typeof import('../services/banksService')>()
  return { ...real, banksService: { getMastery: () => Promise.resolve({ mastered: [], stuck: [] }), createBatch: vi.fn() } }
})
vi.mock('../../study/services/studyService', () => ({
  studyService: { getTarjetasReportadas: () => Promise.resolve([reportada]) },
}))

beforeEach(() => {
  forSelection.mockReset()
  forSelection.mockResolvedValue({ prompt: 'PROMPT SELECCION' })
  copiar.mockClear()
})

describe('BanksPage — panel de reportadas (6.5)', () => {
  it('ofrece Revisar con IA y copia el prompt de selección de las reportadas', async () => {
    const user = userEvent.setup()
    const { BanksPage } = await import('./BanksPage')
    render(<MemoryRouter><BanksPage /></MemoryRouter>)

    await screen.findByText('Pregunta reportada')
    expect(screen.getByText(/Falló 3 veces/)).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: /Revisar con IA/ }))

    expect(forSelection).toHaveBeenCalledWith(['c1'])
    expect(copiar).toHaveBeenCalledWith('PROMPT SELECCION')
  })

  it('muestra la etiqueta de cada origen (D3): marcada para revisar y falló 3 veces', async () => {
    const { BanksPage } = await import('./BanksPage')
    render(<MemoryRouter><BanksPage /></MemoryRouter>)

    await screen.findByText('Pregunta reportada')

    expect(screen.getByText(/Marcada para revisar/)).toBeInTheDocument()
    expect(screen.getByText(/Falló 3 veces/)).toBeInTheDocument()
    expect(screen.queryByText(/Marcada en práctica/)).not.toBeInTheDocument()
  })
})
