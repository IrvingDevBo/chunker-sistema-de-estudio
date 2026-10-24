// Caracterización de "Eliminar" en SubjectPage (pulidos-grupo-2-subjects, renombres 3.1).
// Actualizado en confirmacion-feedback-y-pausa-pomodoro (grupo 1): el window.confirm
// nativo se reemplazó por el modal in-app ConfirmDialog; estos tests verifican el
// mismo comportamiento (texto, cancelación, confirmación, error) a través del modal.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

let subjectFixture: Subject
const removeMock = vi.fn()

vi.mock('../services/subjectsService', () => ({
  subjectsService: {
    getById: vi.fn(() => Promise.resolve(subjectFixture)),
    remove: (...args: unknown[]) => removeMock(...args),
  },
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.reject(new Error('sin stats'))) },
}))
vi.mock('../../metrics/services/metricsService', () => ({
  metricsService: { get: vi.fn(() => Promise.reject(new Error('sin metricas'))) },
}))
vi.mock('../../videos/services/videosService', () => ({
  videosService: { getAll: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: { getByTopic: vi.fn(() => Promise.resolve([])) },
}))

const base = {
  id: 'materia-1',
  name: '[TEST] Álgebra',
  description: null,
  color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 0,
  nextReview: null,
  reviewUrgency: 'ninguno',
} as unknown as Subject

beforeEach(() => {
  subjectFixture = { ...base }
  removeMock.mockReset()
  removeMock.mockResolvedValue(undefined)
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

describe('SubjectPage — eliminar (caracterización de bordes)', () => {
  it('[TEST] el modal de confirmación de una materia usa "la materia" y el nombre entre comillas', async () => {
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(screen.getByText('¿Eliminar la materia "[TEST] Álgebra"?')).toBeInTheDocument()
  })

  it('[TEST] cancelar el modal no llama a remove y la materia sigue visible', async () => {
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))
    await user.click(screen.getByRole('button', { name: 'Conservar' }))

    expect(removeMock).not.toHaveBeenCalled()
    expect(screen.getByRole('heading', { name: '[TEST] Álgebra' })).toBeInTheDocument()
  })

  it('[TEST] confirmar en el modal llama a remove con el id de la materia', async () => {
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))
    await user.click(screen.getByRole('button', { name: 'Eliminar definitivamente' }))

    expect(removeMock).toHaveBeenCalledWith('materia-1')
  })

  it('[TEST] en un proyecto (Trabajo) el modal dice "el proyecto" y la pantalla usa la rama de proyecto', async () => {
    subjectFixture = { ...base, type: 'Trabajo' } as Subject
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(screen.getByText('¿Eliminar el proyecto "[TEST] Álgebra"?')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Empezar bloque/ })).toHaveAttribute('href', '/estudiar?subject=materia-1')
  })

  it('[TEST] si remove falla, muestra el error y la materia sigue en pantalla', async () => {
    removeMock.mockRejectedValueOnce(new Error('network error'))
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))
    await user.click(screen.getByRole('button', { name: 'Eliminar definitivamente' }))

    expect(await screen.findByText(/no se pudo conectar con el servidor/i)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: '[TEST] Álgebra' })).toBeInTheDocument()
  })
})
