// polish-ui-and-ux, grupo 6 (spec subject-study-ui): enlaces de tema a la Biblioteca, zona de
// eliminación separada y configuración (tipo y URL del curso) en la página de la materia.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

let subjectFixture: Subject
const updateMock = vi.fn()

vi.mock('../services/subjectsService', () => ({
  subjectsService: {
    getById: vi.fn(() => Promise.resolve(subjectFixture)),
    update: (...args: unknown[]) => updateMock(...args),
    remove: vi.fn(),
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
  topicsService: {
    getBySubject: vi.fn(() =>
      Promise.resolve([
        { id: 'tema-1', name: 'Búsqueda binaria', cardsInPractice: 0 },
        // Tema SIN notas: también debe ofrecer su enlace a la Biblioteca.
        { id: 'tema-2', name: 'Grafos', cardsInPractice: 0 },
      ]),
    ),
  },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: { getByTopic: vi.fn((topicId: string) => Promise.resolve(topicId === 'tema-2' ? [] : [{ id: 'n1', cards: 1 }])) },
}))

const base = {
  id: 'materia-1',
  name: '[TEST] Álgebra',
  description: null,
  color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  courseUrl: null,
  reviewsDue: 0,
  nextReview: null,
  reviewUrgency: 'ninguno',
} as unknown as Subject

beforeEach(() => {
  subjectFixture = { ...base }
  updateMock.mockReset()
})

async function renderPage() {
  const { SubjectPage } = await import('./SubjectPage')
  render(
    <MemoryRouter initialEntries={['/materia/materia-1']}>
      <Routes>
        <Route path="/materia/:id" element={<SubjectPage />} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('SubjectPage — grupo 6 (subject-study-ui)', () => {
  it('[TEST] cada tema enlaza a la Biblioteca con la materia y el tema elegidos', async () => {
    await renderPage()
    const link = await screen.findByRole('link', { name: /Búsqueda binaria/ })
    expect(link).toHaveAttribute('href', '/biblioteca?subject=materia-1&topic=tema-1')
  })

  it('[TEST] un tema sin notas también enlaza a la Biblioteca', async () => {
    await renderPage()
    const link = await screen.findByRole('link', { name: /Grafos/ })
    expect(link).toHaveAttribute('href', '/biblioteca?subject=materia-1&topic=tema-2')
  })

  it('[TEST] "Eliminar" vive en una zona final separada de Importar y de las acciones del tema', async () => {
    await renderPage()
    const eliminar = await screen.findByRole('button', { name: /^eliminar$/i })
    const zona = eliminar.closest('.zona-peligro') as HTMLElement
    expect(zona).not.toBeNull()
    expect(within(zona).queryByText(/Importar notas y tarjetas/i)).toBeNull()
    expect(within(zona).queryByRole('button', { name: /Aprobar tema|Devolver/ })).toBeNull()
    // Zona final: nada de contenido de la materia viene después.
    expect(zona.nextElementSibling).toBeNull()
  })

  it('[TEST] guardar una URL de curso actualiza la materia con esa URL', async () => {
    const user = userEvent.setup()
    updateMock.mockImplementation((_id, data) => Promise.resolve({ ...base, ...data }))
    await renderPage()
    const input = await screen.findByLabelText(/URL del curso/i)
    await user.type(input, 'https://curso.test/algebra')
    await user.click(screen.getByRole('button', { name: /Guardar URL del curso/i }))
    expect(updateMock).toHaveBeenCalledWith(
      'materia-1',
      expect.objectContaining({ courseUrl: 'https://curso.test/algebra', type: 'Estudio' }),
    )
  })

  it('[TEST] cambiar a proyecto desde la página guarda el tipo Trabajo', async () => {
    const user = userEvent.setup()
    updateMock.mockImplementation((_id, data) => Promise.resolve({ ...base, ...data }))
    await renderPage()
    await user.click(await screen.findByRole('button', { name: /^Proyecto$/ }))
    expect(updateMock).toHaveBeenCalledWith(
      'materia-1',
      expect.objectContaining({ type: 'Trabajo', name: '[TEST] Álgebra' }),
    )
    expect(await screen.findByRole('button', { name: /^Proyecto$/ })).toHaveAttribute('aria-pressed', 'true')
  })
})
