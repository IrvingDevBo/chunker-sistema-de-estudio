// Caracterización de "Eliminar" en SubjectPage (pulidos-grupo-2-subjects, renombres 3.1).
// Nace en VERDE: fija confirm (texto y cancelación), borrado y error de borrado.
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
  it('[TEST] el confirm de una materia usa "la materia" y el nombre entre comillas', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false)
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(confirmSpy).toHaveBeenCalledWith('¿Eliminar la materia "[TEST] Álgebra"?')
    confirmSpy.mockRestore()
  })

  it('[TEST] cancelar el confirm no llama a remove y la materia sigue visible', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false)
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(removeMock).not.toHaveBeenCalled()
    expect(screen.getByRole('heading', { name: '[TEST] Álgebra' })).toBeInTheDocument()
    confirmSpy.mockRestore()
  })

  it('[TEST] aceptar el confirm llama a remove con el id de la materia', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(removeMock).toHaveBeenCalledWith('materia-1')
    confirmSpy.mockRestore()
  })

  it('[TEST] en un proyecto (Trabajo) el confirm dice "el proyecto" y la pantalla usa la rama de proyecto', async () => {
    subjectFixture = { ...base, type: 'Trabajo' } as Subject
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false)
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(confirmSpy).toHaveBeenCalledWith('¿Eliminar el proyecto "[TEST] Álgebra"?')
    expect(screen.getByRole('link', { name: /Empezar bloque/ })).toHaveAttribute('href', '/estudiar?subject=materia-1')
    confirmSpy.mockRestore()
  })

  it('[TEST] si remove falla, muestra el error y la materia sigue en pantalla', async () => {
    removeMock.mockRejectedValueOnce(new Error('network error'))
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))

    expect(await screen.findByText(/no se pudo conectar con el servidor/i)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: '[TEST] Álgebra' })).toBeInTheDocument()
    confirmSpy.mockRestore()
  })
})
