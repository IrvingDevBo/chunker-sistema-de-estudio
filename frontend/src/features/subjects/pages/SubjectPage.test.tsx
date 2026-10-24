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
  subjectsService: {
    getById: vi.fn(() => Promise.resolve(materiaBase)),
    remove: vi.fn(() => Promise.resolve()),
  },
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

const importCourseMock = vi.fn()
vi.mock('../../import/services/importService', () => ({
  importService: { importCourse: (...args: unknown[]) => importCourseMock(...args) },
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
    expect(screen.getByRole('link', { name: /repaso espaciado/i })).toBeInTheDocument()
  })
})

describe('SubjectPage — repasar esta materia (D7)', () => {
  it('el botón de repaso espaciado está habilitado y lanza /repaso-espaciado filtrado a esta materia', async () => {
    await renderSubjectPage()
    const boton = await screen.findByRole('link', { name: /repaso espaciado/i })
    expect(boton).toHaveAttribute('href', '/repaso-espaciado?subjects=materia-1')
  })
})

// Tarea 2.3 (ui-hub-jerarquia-y-cierre-guiado): "Eliminar" vive en la página de la
// materia (zona de administración), no en la tarjeta del hub.
describe('SubjectPage — eliminar materia', () => {
  it('ofrece "Eliminar" y pide confirmación antes de borrar', async () => {
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /eliminar/i }))
    // confirmacion-feedback-y-pausa-pomodoro (grupo 1): la confirmación ahora es un
    // modal in-app (ConfirmDialog), no el window.confirm nativo.
    expect(screen.getByRole('dialog')).toBeInTheDocument()
  })
})

// Grupo 11.2: importar notas y tarjetas DESDE la materia. Todo queda en la materia
// actual (se manda su id) sin importar el nombre `materia:` del archivo.
describe('SubjectPage — importar notas y tarjetas', () => {
  const ARCHIVO = '---\nmateria: Otra\ntipo: Estudio\nfecha-estudio: 2026-01-01\n---\n## Tema: T\n'

  async function abrirPanel() {
    const user = userEvent.setup()
    await renderSubjectPage()
    await user.click(await screen.findByRole('button', { name: /Importar notas y tarjetas/ }))
    return user
  }

  it('manda el contenido con el id de la materia actual y muestra el resumen de conteos', async () => {
    importCourseMock.mockResolvedValueOnce({
      subjectName: '[TEST] Álgebra', subjectReused: true, topicsCreated: 2,
      notesCreated: 3, cardsCreated: 5, rejectionReason: null, accepted: true,
    })
    const user = await abrirPanel()
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste(ARCHIVO)
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(importCourseMock).toHaveBeenCalledWith(ARCHIVO, 'materia-1')
    expect(await screen.findByText(/2 tema\(s\)/)).toBeInTheDocument()
    expect(screen.getByText(/3 nota\(s\)/)).toBeInTheDocument()
    expect(screen.getByText(/5 tarjeta\(s\)/)).toBeInTheDocument()
  })

  it('si el formato es inválido muestra el motivo y que no se creó nada', async () => {
    importCourseMock.mockResolvedValueOnce({
      subjectName: '', subjectReused: false, topicsCreated: 0, notesCreated: 0,
      cardsCreated: 0, rejectionReason: 'Falta el campo obligatorio materia.', accepted: false,
    })
    const user = await abrirPanel()
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('basura')
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(await screen.findByText(/Falta el campo obligatorio/)).toBeInTheDocument()
    expect(screen.getByText(/No se creó nada/)).toBeInTheDocument()
  })
})
