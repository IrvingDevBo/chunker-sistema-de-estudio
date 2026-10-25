// Tarea 11.6 (spec subject-study-ui/subject-pause): "Pausar materia" abre la pregunta con fecha
// opcional; "Retomar" aparece en pausa y muestra el motivo.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

const activa: Subject = {
  id: 'materia-1', name: '[TEST] Álgebra', description: null, color: null, createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional',
}
const pausada: Subject = { ...activa, pausedAt: '2026-11-01T00:00:00Z', pauseReason: 'priorizo SQL' }

let current: Subject = activa
const pauseMock = vi.fn()
const resumeMock = vi.fn()

vi.mock('../services/subjectsService', () => ({
  subjectsService: {
    getById: () => Promise.resolve(current),
    remove: vi.fn(),
    pause: (...a: unknown[]) => pauseMock(...a),
    resume: (...a: unknown[]) => resumeMock(...a),
  },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: () => Promise.reject(new Error('x')) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: () => Promise.reject(new Error('x')) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: () => Promise.resolve([]) } }))
vi.mock('../../import/services/importService', () => ({ importService: { importCourse: vi.fn() } }))

beforeEach(() => {
  current = activa
  pauseMock.mockReset()
  pauseMock.mockResolvedValue(pausada)
  resumeMock.mockReset()
  resumeMock.mockResolvedValue(activa)
})

async function render_() {
  const { SubjectPage } = await import('./SubjectPage')
  render(
    <MemoryRouter initialEntries={['/materia/materia-1']}>
      <Routes><Route path="/materia/:id" element={<SubjectPage />} /></Routes>
    </MemoryRouter>,
  )
}

describe('SubjectPage — pausar/retomar (11.6)', () => {
  it('"Pausar materia" abre la pregunta con la fecha opcional y pausa', async () => {
    const user = userEvent.setup()
    await render_()

    await user.click(await screen.findByRole('button', { name: 'Pausar materia' }))
    expect(screen.getByText(/¿Por qué la pausas\?/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/Hasta/)).toBeInTheDocument()
    await user.type(screen.getByPlaceholderText(/Motivo/i), 'priorizo SQL')
    await user.click(screen.getByRole('button', { name: 'Pausar' }))

    expect(pauseMock).toHaveBeenCalledWith('materia-1', expect.objectContaining({ reason: 'priorizo SQL' }))
    // Tras pausar, aparece "Retomar" y el motivo.
    expect(await screen.findByRole('button', { name: 'Retomar' })).toBeInTheDocument()
  })

  it('en pausa muestra el motivo y el botón Retomar', async () => {
    current = pausada
    await render_()

    expect(await screen.findByText(/priorizo SQL/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Retomar' })).toBeInTheDocument()
  })
})
