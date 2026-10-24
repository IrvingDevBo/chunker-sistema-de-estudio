// Spec note-library (change polish-ui-and-ux, tareas 5.2 y 5.4): la Biblioteca pone el contenido primero.
// QUÉ cubre: notas de toda la materia sin elegir tema (con el tema de cada una), acotar por tema, la lista
// antes que los controles, sin tipo ni URL del curso, estimación con etiqueta visible y estado vacío útil.
// POR QUÉ: leer las notas es el motivo de abrir la Biblioteca; la configuración va después o en otra página.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'

const getBySubject = vi.fn()
const getByTopic = vi.fn()

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: {
    getAll: () => Promise.resolve([
      { id: 's1', name: '[TEST] Materia uno', type: 'Estudio', color: null, courseUrl: null },
      { id: 's2', name: '[TEST] Materia dos', type: 'Trabajo', color: null, courseUrl: null },
    ]),
  },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: () => Promise.resolve([
      { id: 't1', subjectId: 's1', name: '[TEST] Tema uno', difficulty: null, estimatedTimeMin: 50 },
      { id: 't2', subjectId: 's1', name: '[TEST] Tema dos', difficulty: null, estimatedTimeMin: null },
    ]),
  },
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

const nota = (id: string, topicId: string, topicName: string): Note => ({
  id, topicId, topicName, title: `[TEST] Nota ${id}`, body: 'cuerpo', metaphor: null, difficulty: null,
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
  getBySubject.mockResolvedValue([nota('n1', 't1', '[TEST] Tema uno'), nota('n2', 't2', '[TEST] Tema dos')])
  getByTopic.mockResolvedValue([nota('n1', 't1', '[TEST] Tema uno')])
})

describe('LibraryPage: contenido primero', () => {
  it('con materia y sin tema muestra las notas de todos los temas, cada una con su tema', async () => {
    await renderBiblioteca('/biblioteca?subject=s1')

    const n1 = (await screen.findByText('[TEST] Nota n1')).closest('li')!
    const n2 = screen.getByText('[TEST] Nota n2').closest('li')!
    expect(within(n1).getByText(/\[TEST\] Tema uno/)).toBeInTheDocument()
    expect(within(n2).getByText(/\[TEST\] Tema dos/)).toBeInTheDocument()
    expect(getBySubject).toHaveBeenCalledWith('s1')
  })

  it('elegir un tema acota la lista a ese tema', async () => {
    const user = userEvent.setup()
    await renderBiblioteca('/biblioteca?subject=s1')
    await screen.findByText('[TEST] Nota n2')

    const selects = screen.getAllByRole('combobox')
    await user.selectOptions(selects[1], 't1')

    expect(await screen.findByText('[TEST] Nota n1')).toBeInTheDocument()
    expect(screen.queryByText('[TEST] Nota n2')).toBeNull()
    expect(getByTopic).toHaveBeenCalledWith('t1')
  })

  it('la lista de notas aparece antes que los controles del tema', async () => {
    await renderBiblioteca('/biblioteca?subject=s1&topic=t1')

    const nota1 = await screen.findByText('[TEST] Nota n1')
    const estimacion = await screen.findByLabelText(/Estimación del tema/i)
    // DOCUMENT_POSITION_FOLLOWING: el control viene DESPUÉS de la nota en el DOM.
    expect(nota1.compareDocumentPosition(estimacion) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })

  it('no ofrece el tipo materia/proyecto ni la URL del curso', async () => {
    await renderBiblioteca('/biblioteca?subject=s1')
    await screen.findByText('[TEST] Nota n1')

    expect(screen.queryByRole('button', { name: /Proyecto/ })).toBeNull()
    expect(screen.queryByText(/URL del curso/i)).toBeNull()
    expect(screen.queryByPlaceholderText(/curso/i)).toBeNull()
  })

  it('la estimación del tema tiene una etiqueta visible aunque el campo tenga valor', async () => {
    await renderBiblioteca('/biblioteca?subject=s1&topic=t1')

    const campo = await screen.findByLabelText(/Estimación del tema \(minutos\)/i)
    expect(campo).toHaveValue(50)
  })
})

describe('LibraryPage: estado vacío útil', () => {
  it('sin materia elegida lista las materias con un enlace a cada una', async () => {
    await renderBiblioteca('/biblioteca')

    const enlace1 = await screen.findByRole('link', { name: /\[TEST\] Materia uno/ })
    const enlace2 = screen.getByRole('link', { name: /\[TEST\] Materia dos/ })
    expect(enlace1).toHaveAttribute('href', '/biblioteca?subject=s1')
    expect(enlace2).toHaveAttribute('href', '/biblioteca?subject=s2')
  })

  it('con una materia elegida ya no muestra el estado vacío', async () => {
    await renderBiblioteca('/biblioteca?subject=s1')
    await screen.findByText('[TEST] Nota n1')

    expect(screen.queryByRole('link', { name: /\[TEST\] Materia dos/ })).toBeNull()
  })
})
