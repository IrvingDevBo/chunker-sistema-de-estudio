// Casos borde de la Biblioteca (change polish-ui-and-ux, grupo 5): respuestas en vuelo al cambiar de
// materia, materia sin temas y tema sin notas. Peticiones controladas a mano para que sean deterministas.
import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'

function diferida<T>() {
  let resolver!: (v: T) => void
  const promesa = new Promise<T>((r) => { resolver = r })
  return { promesa, resolver }
}

const getBySubject = vi.fn()
const getByTopic = vi.fn()
const getTopics = vi.fn()

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: {
    getAll: () => Promise.resolve([
      { id: 's1', name: '[TEST] Materia uno', type: 'Estudio', color: null, courseUrl: null },
      { id: 's2', name: '[TEST] Materia dos', type: 'Estudio', color: null, courseUrl: null },
    ]),
  },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: (...a: unknown[]) => getTopics(...a) },
}))
vi.mock('../../pomodoro/services/journalService', () => ({
  journalService: { getBySubject: () => Promise.resolve([]) },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]), list: () => Promise.resolve([]) },
}))
vi.mock('../services/notesService', () => ({
  notesService: {
    getBySubject: (...a: unknown[]) => getBySubject(...a),
    getByTopic: (...a: unknown[]) => getByTopic(...a),
  },
}))

const nota = (id: string, topicName: string): Note => ({
  id, topicId: 't', topicName, title: `[TEST] Nota ${id}`, body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null,
})

async function renderBiblioteca(url: string) {
  const { LibraryPage } = await import('./LibraryPage')
  render(
    <MemoryRouter initialEntries={[url]}>
      <LibraryPage />
    </MemoryRouter>,
  )
}

beforeEach(() => {
  getBySubject.mockReset()
  getByTopic.mockReset()
  getTopics.mockReset()
  getTopics.mockResolvedValue([])
  getBySubject.mockResolvedValue([])
  getByTopic.mockResolvedValue([])
})

describe('LibraryPage: bordes', () => {
  it('cambiar de materia con una carga en vuelo no pinta las notas de la materia anterior', async () => {
    const user = userEvent.setup()
    const lenta = diferida<Note[]>()
    getBySubject.mockImplementation((id: string) =>
      id === 's1' ? lenta.promesa : Promise.resolve([nota('de-s2', '[TEST] T2')]))
    await renderBiblioteca('/biblioteca?subject=s1')

    await screen.findByRole('option', { name: /Materia dos/ })
    await user.selectOptions(screen.getAllByRole('combobox')[0], 's2')
    expect(await screen.findByText('[TEST] Nota de-s2')).toBeInTheDocument()

    // La respuesta vieja de s1 llega tarde: no debe sobreescribir la lista de s2.
    await act(async () => { lenta.resolver([nota('de-s1', '[TEST] T1')]) })
    expect(screen.queryByText('[TEST] Nota de-s1')).toBeNull()
    expect(screen.getByText('[TEST] Nota de-s2')).toBeInTheDocument()
  })

  it('materia sin temas: no hay notas ni error y el selector de tema queda sin opciones reales', async () => {
    await renderBiblioteca('/biblioteca?subject=s1')
    await waitFor(() => expect(getBySubject).toHaveBeenCalledWith('s1'))
    expect(screen.queryByRole('listitem')).toBeNull()
    expect(document.querySelector('.error')).toBeNull()
    const selectTema = screen.getAllByRole('combobox')[1] as HTMLSelectElement
    expect(selectTema.options).toHaveLength(1) // solo el marcador "— tema —"
    expect(screen.queryByText(/aún no tiene notas/i)).toBeNull() // el aviso es solo con un tema elegido
  })

  it('tema elegido sin notas muestra el aviso de que se crean estudiando', async () => {
    getTopics.mockResolvedValue([{ id: 't1', subjectId: 's1', name: '[TEST] Tema vacío', difficulty: null, estimatedTimeMin: null }])
    await renderBiblioteca('/biblioteca?subject=s1&topic=t1')
    expect(await screen.findByText(/aún no tiene notas/i)).toBeInTheDocument()
    expect(getByTopic).toHaveBeenCalledWith('t1')
  })

  it('materia con temas pero sin notas en ninguno no muestra el aviso de tema vacío', async () => {
    getTopics.mockResolvedValue([{ id: 't1', subjectId: 's1', name: '[TEST] Tema', difficulty: null, estimatedTimeMin: null }])
    await renderBiblioteca('/biblioteca?subject=s1')
    await waitFor(() => expect(getBySubject).toHaveBeenCalled())
    expect(screen.queryByText(/aún no tiene notas/i)).toBeNull()
  })

  // Estado vacío con la lista de materias (5.4): el enlace de una materia la selecciona.
  it('sin materia elegida lista las materias y al pulsar una carga sus notas', async () => {
    const user = userEvent.setup()
    getBySubject.mockResolvedValue([nota('x1', '[TEST] T')])
    await renderBiblioteca('/biblioteca')
    await user.click(await screen.findByRole('link', { name: /\[TEST\] Materia dos/ }))
    expect(await screen.findByText('[TEST] Nota x1')).toBeInTheDocument()
    expect(getBySubject).toHaveBeenCalledWith('s2')
  })

  // BUG DOCUMENTADO: la carga de TEMAS no tiene el guard "vigente" que sí tiene la de notas. Si se
  // cambia de materia mientras vuela getBySubject(s1) de temas, la respuesta tardía de s1 pisa los
  // temas de s2: el selector de tema muestra los temas de OTRA materia. `it.fails` pasa a rojo
  // cuando se corrija (entonces cambiarlo a `it`).
  it.fails('BUG: la respuesta tardía de temas de la materia anterior no debería pisar los de la actual', async () => {
    const user = userEvent.setup()
    const lenta = diferida<unknown[]>()
    getTopics.mockImplementation((id: string) =>
      id === 's1' ? lenta.promesa : Promise.resolve([{ id: 't2', subjectId: 's2', name: '[TEST] Tema de s2', difficulty: null, estimatedTimeMin: null }]))
    await renderBiblioteca('/biblioteca?subject=s1')

    await screen.findByRole('option', { name: /Materia dos/ })
    await user.selectOptions(screen.getAllByRole('combobox')[0], 's2')
    await screen.findByRole('option', { name: '[TEST] Tema de s2' })

    await act(async () => {
      lenta.resolver([{ id: 't1', subjectId: 's1', name: '[TEST] Tema de s1', difficulty: null, estimatedTimeMin: null }])
    })
    expect(screen.queryByRole('option', { name: '[TEST] Tema de s1' })).toBeNull()
  })
})
