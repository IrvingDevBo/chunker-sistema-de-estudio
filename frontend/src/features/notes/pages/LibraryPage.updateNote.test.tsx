// G6 (tarea 1.9, design D13): la recarga que dispara `updateNote` también descarta su respuesta si la
// materia cambió mientras volaba. Si no, la lista de la materia anterior pisa la actual.
// NoteDetail se reemplaza por un doble que dispara `onCambio`, para no depender de su formulario.
import { act, render, screen } from '@testing-library/react'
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

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: {
    getAll: () => Promise.resolve([
      { id: 's1', name: '[TEST] Materia uno', type: 'Estudio', color: null, courseUrl: null },
      { id: 's2', name: '[TEST] Materia dos', type: 'Estudio', color: null, courseUrl: null },
    ]),
  },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([]) },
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
    getByTopic: () => Promise.resolve([]),
  },
}))
// Doble de NoteDetail: un botón que simula guardar la nota (llama a onCambio con la nota editada).
vi.mock('../components/NoteDetail', () => ({
  NoteDetail: ({ nota, onCambio }: { nota: Note; onCambio: (n: Note) => void }) => (
    <button onClick={() => onCambio({ ...nota, title: '[TEST] Nota a editada' })}>Simular guardar</button>
  ),
}))

const nota = (id: string, subjectTitle: string): Note => ({
  id, topicId: 't', topicName: '[TEST] Tema', title: subjectTitle, body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null,
})

beforeEach(() => {
  getBySubject.mockReset()
})

describe('LibraryPage: updateNote no pisa la lista de otra materia', () => {
  it('la recarga tardía de la materia anterior, tras cambiar de materia, no reemplaza las notas actuales', async () => {
    const user = userEvent.setup()
    const recargaLenta = diferida<Note[]>()
    // 1ª llamada (montaje, s1): inmediata. 2ª (recarga de updateNote, s1): diferida. s2: inmediata.
    getBySubject
      .mockResolvedValueOnce([nota('a', '[TEST] Nota a')])
      .mockImplementationOnce(() => recargaLenta.promesa)
      .mockImplementation((id: string) =>
        id === 's2' ? Promise.resolve([nota('b', '[TEST] Nota b')]) : Promise.resolve([]))

    const { LibraryPage } = await import('./LibraryPage')
    render(
      <MemoryRouter initialEntries={['/biblioteca?subject=s1&note=a']}>
        <LibraryPage />
      </MemoryRouter>,
    )

    // Se guarda la nota: updateNote lanza la recarga de s1 (que queda en vuelo).
    await user.click(await screen.findByRole('button', { name: 'Simular guardar' }))
    expect(getBySubject).toHaveBeenCalledWith('s1')

    // Mientras vuela, se cambia a la materia 2.
    await user.selectOptions(screen.getAllByRole('combobox')[0], 's2')
    expect(await screen.findByText('[TEST] Nota b')).toBeInTheDocument()

    // La recarga de s1 llega tarde: no debe volver a pintar las notas de s1 sobre s2.
    await act(async () => { recargaLenta.resolver([nota('a', '[TEST] Nota a recargada')]) })
    expect(screen.queryByText('[TEST] Nota a recargada')).toBeNull()
    expect(screen.getByText('[TEST] Nota b')).toBeInTheDocument()
  })
})
