// 7.7 (change separar-practica-y-repaso-espaciado): la vista del tema muestra
// cuántas tarjetas tiene en práctica y ofrece aprobar / devolver a la práctica.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

const materia: Subject = {
  id: 'materia-1', name: '[TEST] Álgebra', description: null, color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z', type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'aTiempo',
}

const approveMock = vi.fn(() => Promise.resolve())
const returnMock = vi.fn(() => Promise.resolve())
// Primera carga: un tema con 3 en práctica. Tras aprobar, 0 (ya aprobado).
let cardsInPractice = 3
const getBySubjectMock = vi.fn(() =>
  Promise.resolve([{ id: 't1', subjectId: 'materia-1', name: '[TEST] Tema', difficulty: null, createdAt: '2026-01-01T00:00:00Z', estimatedTimeMin: null, cardsInPractice }]),
)

vi.mock('../services/subjectsService', () => ({
  subjectsService: { getById: vi.fn(() => Promise.resolve(materia)), remove: vi.fn(() => Promise.resolve()) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: getBySubjectMock, approve: approveMock, returnToPractice: returnMock },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: { getByTopic: vi.fn(() => Promise.resolve([{ cards: 5 }])) },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn(() => Promise.resolve([])) } }))
vi.mock('../../import/services/importService', () => ({ importService: { importCourse: vi.fn() } }))

beforeEach(() => {
  approveMock.mockClear()
  returnMock.mockClear()
  cardsInPractice = 3
})

async function renderSubjectPage() {
  const { SubjectPage } = await import('./SubjectPage')
  render(
    <MemoryRouter initialEntries={['/materia/materia-1']}>
      <Routes>
        <Route path="/materia/:id" element={<SubjectPage />} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('SubjectPage — aprobación por tema (7.7)', () => {
  it('muestra cuántas tarjetas hay en práctica y ofrece aprobar el tema', async () => {
    await renderSubjectPage()
    expect(await screen.findByText(/3 en práctica/)).toBeInTheDocument()
    const boton = screen.getByRole('button', { name: /aprobar tema/i })
    await userEvent.click(boton)
    expect(approveMock).toHaveBeenCalledWith('t1')
  })

  it('un tema sin tarjetas en práctica aparece aprobado y se puede devolver a la práctica', async () => {
    cardsInPractice = 0
    await renderSubjectPage()
    expect(await screen.findByText(/aprobado/)).toBeInTheDocument()
    const boton = screen.getByRole('button', { name: /devolver a la práctica/i })
    await userEvent.click(boton)
    expect(returnMock).toHaveBeenCalledWith('t1')
  })
})
