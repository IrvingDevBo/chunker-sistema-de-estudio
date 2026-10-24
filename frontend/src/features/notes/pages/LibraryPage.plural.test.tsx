// Spec note-library (change polish-ui-and-ux, tarea 1.8): las cantidades de la Biblioteca
// concuerdan en número. Con un tema de UNA nota, la acción dice "Copiar la nota", no "Copiar las 1 notas".
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'

const getByTopic = vi.fn()

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: () => Promise.resolve([{ id: 's1', name: '[TEST] Materia', type: 'Estudio', color: null }]) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([{ id: 't1', subjectId: 's1', name: '[TEST] Tema', difficulty: null, estimatedTimeMin: null }]) },
}))
vi.mock('../../pomodoro/services/journalService', () => ({
  journalService: { getBySubject: () => Promise.resolve([]) },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]), list: () => Promise.resolve([]) },
}))
vi.mock('../services/notesService', () => ({
  // getBySubject: la Biblioteca lo pide mientras aún no hay tema elegido (change polish-ui-and-ux, 5.3).
  notesService: { getByTopic: (...a: unknown[]) => getByTopic(...a), getBySubject: () => Promise.resolve([]) },
}))

const nota = (id: string): Note => ({
  id, topicId: 't1', title: `[TEST] Nota ${id}`, body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null,
})

async function renderBiblioteca() {
  const { LibraryPage } = await import('./LibraryPage')
  render(
    <MemoryRouter initialEntries={['/biblioteca?subject=s1&topic=t1']}>
      <LibraryPage />
    </MemoryRouter>,
  )
}

beforeEach(() => getByTopic.mockReset())

describe('LibraryPage: singular y plural de "Copiar"', () => {
  it('con una sola nota dice "Copiar la nota"', async () => {
    getByTopic.mockResolvedValue([nota('n1')])
    await renderBiblioteca()
    expect(await screen.findByRole('button', { name: /Copiar la nota/ })).toBeInTheDocument()
    expect(screen.queryByText(/Copiar las 1 notas/)).toBeNull()
  })

  it('con varias notas conserva el plural "Copiar las 2 notas"', async () => {
    getByTopic.mockResolvedValue([nota('n1'), nota('n2')])
    await renderBiblioteca()
    expect(await screen.findByRole('button', { name: /Copiar las 2 notas/ })).toBeInTheDocument()
  })
})
