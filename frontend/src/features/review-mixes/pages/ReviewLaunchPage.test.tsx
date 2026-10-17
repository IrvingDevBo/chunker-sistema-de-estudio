// Tests de la página de lanzamiento de repaso (change ui-hub-repaso-y-mezclas).
//
// Tarea 3.1 (ROJO): la página (ruta `/mezclas`, aún no existe) muestra
// "Repasar todo" como acción PRIMARIA arriba; elegirla inicia la sesión de
// repaso con la cola GLOBAL (sin filtro de materias) — D3/D7.
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { ReviewMix } from '../types'
import type { Subject } from '../../subjects/types'

let mezclas: ReviewMix[] = []
let materias: Subject[] = []

const removeMock = vi.fn(() => Promise.resolve())
const createMock = vi.fn()

vi.mock('../services/reviewMixesService', () => ({
  reviewMixesService: {
    getAll: vi.fn(() => Promise.resolve(mezclas)),
    create: createMock,
    remove: removeMock,
  },
}))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: vi.fn(() => Promise.resolve(materias)) },
}))

beforeEach(() => {
  mezclas = []
  materias = []
})
afterEach(() => vi.clearAllMocks())

async function renderPage() {
  const { ReviewLaunchPage } = await import('./ReviewLaunchPage')
  render(
    <MemoryRouter>
      <ReviewLaunchPage />
    </MemoryRouter>,
  )
}

describe('ReviewLaunchPage — "Repasar todo" como acción primaria', () => {
  it('muestra "Repasar todo" arriba, como la acción principal de la página', async () => {
    await renderPage()
    const repasarTodo = await screen.findByRole('link', { name: /repasar todo/i })
    expect(repasarTodo).toBeInTheDocument()
  })

  it('elegir "Repasar todo" lleva a /repaso-espaciado SIN filtro de materias', async () => {
    await renderPage()
    const repasarTodo = await screen.findByRole('link', { name: /repasar todo/i })
    expect(repasarTodo).toHaveAttribute('href', '/repaso-espaciado')
  })
})

describe('ReviewLaunchPage — mezclas: atajo secundario, lanzar, gestionar y el porqué', () => {
  beforeEach(() => {
    materias = [
      { id: 's1', name: '[TEST] React', description: null, color: null, createdAt: '2026-01-01T00:00:00Z', type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional' },
      { id: 's2', name: '[TEST] C#', description: null, color: null, createdAt: '2026-01-01T00:00:00Z', type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional' },
    ]
    mezclas = [{ id: 'mix-1', name: '[TEST] Programación', subjectIds: ['s1', 's2'] }]
  })

  it('lista las mezclas guardadas DEBAJO de "Repasar todo", sin competir con ella', async () => {
    await renderPage()
    const repasarTodo = await screen.findByRole('link', { name: /repasar todo/i })
    const mezcla = await screen.findByText('[TEST] Programación')
    // Orden en el documento: "Repasar todo" antes que la mezcla (subordinada).
    expect(repasarTodo.compareDocumentPosition(mezcla) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })

  it('elegir una mezcla guardada inicia el repaso filtrado a sus materias', async () => {
    await renderPage()
    const lanzar = await screen.findByRole('link', { name: /\[TEST\] Programación/i })
    expect(lanzar).toHaveAttribute('href', '/repaso-espaciado?subjects=s1,s2')
  })

  it('crear una mezcla muestra la línea del porqué (agrupar materias relacionadas)', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByRole('button', { name: /crear mezcla|nueva mezcla/i }))
    expect(screen.getByText(/agrup|relacionad/i)).toBeInTheDocument()
  })

  it('borrar una mezcla la quita de la lista', async () => {
    const user = userEvent.setup()
    await renderPage()
    const fila = (await screen.findByText('[TEST] Programación')).closest('li')!
    await user.click(within(fila).getByRole('button', { name: /eliminar|borrar/i }))
    await waitFor(() => expect(screen.queryByText('[TEST] Programación')).not.toBeInTheDocument())
    expect(removeMock).toHaveBeenCalledWith('mix-1')
  })

  // Caso borde: una mezcla de UNA sola materia debe leerse en singular
  // ("1 materia"), no "1 materias". El plural ya está cubierto implícitamente
  // por la mezcla de 2 materias de los tests de arriba.
  it('una mezcla con una sola materia muestra el singular "1 materia"', async () => {
    mezclas = [{ id: 'mix-solo', name: '[TEST] Solo React', subjectIds: ['s1'] }]
    await renderPage()
    const fila = (await screen.findByText('[TEST] Solo React')).closest('li')!
    expect(fila).toHaveTextContent('1 materia')
    expect(fila).not.toHaveTextContent('1 materias')
  })

  it('lanzar una mezcla de una sola materia filtra la cola a ese único id', async () => {
    mezclas = [{ id: 'mix-solo', name: '[TEST] Solo React', subjectIds: ['s1'] }]
    await renderPage()
    const lanzar = await screen.findByRole('link', { name: /\[TEST\] Solo React/i })
    expect(lanzar).toHaveAttribute('href', '/repaso-espaciado?subjects=s1')
  })

  it('crear mezcla sin nombre ni materias elegidas muestra el error y no llama a create', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByRole('button', { name: /crear mezcla|nueva mezcla/i }))
    await user.click(screen.getByRole('button', { name: /guardar mezcla/i }))

    expect(await screen.findByText(/elige un nombre|al menos una materia/i)).toBeInTheDocument()
    expect(createMock).not.toHaveBeenCalled()
  })

  it('crear mezcla con nombre pero sin materias elegidas muestra el error y no llama a create', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByRole('button', { name: /crear mezcla|nueva mezcla/i }))
    await user.type(screen.getByPlaceholderText(/nombre de la mezcla/i), '[TEST] Sin materias')
    await user.click(screen.getByRole('button', { name: /guardar mezcla/i }))

    expect(await screen.findByText(/elige un nombre|al menos una materia/i)).toBeInTheDocument()
    expect(createMock).not.toHaveBeenCalled()
  })
})
