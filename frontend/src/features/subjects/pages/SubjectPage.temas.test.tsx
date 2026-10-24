// change polish-header-and-vocabulary, tarea 6.5 (D10, spec subject-study-ui): renombrar y borrar un tema.
// QUÉ cubre: renombrado en línea que CONSERVA dificultad y estimación (el PUT es de reemplazo total, trampa #13),
// nombre vacío rechazado, y borrado con confirmación que dice qué se pierde.
// POR QUÉ: un PUT con difficulty/estimatedTimeMin omitidos los borraría en silencio.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

const materia: Subject = {
  id: 'materia-1', name: '[TEST] Álgebra', description: null, color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z', type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'aTiempo',
}
const updateMock = vi.fn((..._args: unknown[]) => Promise.resolve({}))
const removeTopicMock = vi.fn((_id: string) => Promise.resolve())

vi.mock('../services/subjectsService', () => ({
  subjectsService: { getById: vi.fn(() => Promise.resolve(materia)), remove: vi.fn() },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: vi.fn(() =>
      Promise.resolve([
        { id: 't1', subjectId: 'materia-1', name: 'Arboles', difficulty: 4, createdAt: '2026-01-01T00:00:00Z', estimatedTimeMin: 30, cardsInPractice: 0 },
      ]),
    ),
    update: (...a: unknown[]) => updateMock(...a),
    remove: (id: string) => removeTopicMock(id),
  },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: { getByTopic: vi.fn(() => Promise.resolve([{ cards: 5 }, { cards: 7 }, { cards: 0 }])) },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn(() => Promise.resolve([])) } }))

beforeEach(() => {
  updateMock.mockClear()
  removeTopicMock.mockClear()
})

async function renderPage() {
  const { SubjectPage } = await import('./SubjectPage')
  render(
    <MemoryRouter initialEntries={['/materia/materia-1']}>
      <Routes><Route path="/materia/:id" element={<SubjectPage />} /></Routes>
    </MemoryRouter>,
  )
  await screen.findByText('Arboles')
}

describe('SubjectPage: renombrar tema', () => {
  it('guarda el nombre nuevo conservando dificultad y estimación, y la lista lo muestra', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Renombrar' }))
    const input = screen.getByRole('textbox', { name: /nombre del tema/i })
    await user.clear(input)
    await user.type(input, 'Árboles binarios{Enter}')

    expect(updateMock).toHaveBeenCalledTimes(1)
    expect(updateMock.mock.calls[0]).toEqual(['t1', 'Árboles binarios', 4, 30])
    expect(await screen.findByText('Árboles binarios')).toBeInTheDocument()
    expect(screen.queryByText('Arboles')).toBeNull()
  })

  it('nombre vacío no se guarda y avisa que el tema necesita un nombre', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Renombrar' }))
    await user.clear(screen.getByRole('textbox', { name: /nombre del tema/i }))
    await user.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(updateMock).not.toHaveBeenCalled()
    expect(screen.getByText(/necesita un nombre/i)).toBeInTheDocument()
  })

  it('Escape cancela sin guardar', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Renombrar' }))
    await user.type(screen.getByRole('textbox', { name: /nombre del tema/i }), 'xx{Escape}')

    expect(updateMock).not.toHaveBeenCalled()
    expect(screen.getByText('Arboles')).toBeInTheDocument()
    expect(screen.queryByRole('textbox', { name: /nombre del tema/i })).toBeNull()
  })
})

describe('SubjectPage: borrar tema', () => {
  it('la confirmación dice cuántas notas y tarjetas se pierden, y también pendientes y sesiones', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))

    expect(screen.getByText(/3 notas y 12 tarjetas/)).toBeInTheDocument()
    expect(screen.getByText(/pendientes/)).toBeInTheDocument()
    expect(screen.getByText(/sesiones de estudio/)).toBeInTheDocument()
  })

  it('cancelar no borra nada', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    await user.click(screen.getByRole('button', { name: 'Conservar tema' }))

    expect(removeTopicMock).not.toHaveBeenCalled()
    expect(screen.getByText('Arboles')).toBeInTheDocument()
  })

  it('confirmar borra el tema y sale de la lista', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    await user.click(screen.getByRole('button', { name: 'Borrar tema' }))

    expect(removeTopicMock).toHaveBeenCalledWith('t1')
    expect(screen.queryByText('Arboles')).toBeNull()
  })
})
