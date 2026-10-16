// Tests de la página de materia (change ui-hub-repaso-y-mezclas).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'
import type { Video } from '../../videos/types'

const materiaBase: Subject = {
  id: 'materia-1',
  name: '[TEST] Álgebra',
  description: null,
  color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 2,
  nextReview: null,
  reviewUrgency: 'vencido',
}

let videos: Video[] = []
const getAllVideosMock = vi.fn(() => Promise.resolve(videos))

vi.mock('../services/subjectsService', () => ({
  subjectsService: { getById: vi.fn(() => Promise.resolve(materiaBase)) },
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.reject(new Error('sin stats'))) },
}))
vi.mock('../../metrics/services/metricsService', () => ({
  metricsService: { get: vi.fn(() => Promise.reject(new Error('sin metricas'))) },
}))
vi.mock('../../videos/services/videosService', () => ({
  videosService: { getAll: getAllVideosMock },
}))

beforeEach(() => {
  videos = []
  getAllVideosMock.mockClear()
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

describe('SubjectPage — pestaña de videos (D6)', () => {
  it('el acceso de videos está habilitado y muestra solo los videos de esta materia', async () => {
    videos = [
      { id: 'v1', url: 'https://x.test/1', title: '[TEST] Video 1', platform: null, transcript: null, createdAt: '2026-01-01T00:00:00Z', linkedNotes: 0 },
    ]
    const user = userEvent.setup()
    await renderSubjectPage()

    const boton = await screen.findByRole('button', { name: /videos/i })
    expect(boton).toBeEnabled()
    await user.click(boton)

    expect(await screen.findByText(/\[TEST\] Video 1/)).toBeInTheDocument()
    expect(getAllVideosMock).toHaveBeenCalledWith('materia-1')
  })

  it('materia sin videos muestra la vista vacía, sin error', async () => {
    videos = []
    const user = userEvent.setup()
    await renderSubjectPage()

    await user.click(await screen.findByRole('button', { name: /videos/i }))

    expect(await screen.findByText(/sin videos|no tiene videos|todavía no/i)).toBeInTheDocument()
    expect(screen.queryByText(/error/i)).not.toBeInTheDocument()
  })

  // Caso borde: si videosService.getAll falla (red caída, backend abajo) al
  // abrir la pestaña, la página debe mostrar el error de esa sección sin
  // romper el resto de la pantalla (los botones y el resto de "en esta
  // materia" siguen ahí).
  it('si videosService.getAll falla, muestra el error sin romper la página', async () => {
    getAllVideosMock.mockRejectedValueOnce(new Error('network error'))
    const user = userEvent.setup()
    await renderSubjectPage()

    await user.click(await screen.findByRole('button', { name: /videos/i }))

    // getApiErrorMessage devuelve el mensaje genérico cuando el error no es
    // de axios (p.ej. "Network Error" nativo del navegador).
    expect(await screen.findByText(/no se pudo conectar con el servidor/i)).toBeInTheDocument()
    // El resto de la página sigue intacta: el título de la materia y otros
    // accesos de "en esta materia" no desaparecieron por el error de videos.
    expect(screen.getByText('[TEST] Álgebra')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /repasar esta materia/i })).toBeInTheDocument()
  })
})

describe('SubjectPage — repasar esta materia (D7)', () => {
  it('el botón "Repasar esta materia" está habilitado y lanza /repaso filtrado a esta materia', async () => {
    await renderSubjectPage()
    const boton = await screen.findByRole('link', { name: /repasar esta materia/i })
    expect(boton).toHaveAttribute('href', '/repaso?subjects=materia-1')
  })
})
