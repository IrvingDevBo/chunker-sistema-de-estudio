// Pasada independiente del tester (modo B, confirmacion-feedback-y-pausa-pomodoro):
// "Eliminar nota" (NoteDetail) no tenía ningún test propio de su flujo de
// confirmación específico. Cubre: cancelar NO borra ni llama onBorrada; confirmar
// SÍ borra y notifica onBorrada con el id de la nota.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'

const nota: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota a borrar', body: 'Cuerpo.',
  metaphor: null, difficulty: null, createdAt: '2026-01-01T00:00:00Z', updatedAt: null,
  tags: [], links: [], cards: 0, videos: [],
}

const removeMock = vi.fn((_id: string) => Promise.resolve())

vi.mock('../services/notesService', () => ({
  notesService: {
    getByTopic: vi.fn(() => Promise.resolve([])),
    getById: vi.fn(() => Promise.resolve(nota)),
    getMarkdown: vi.fn(() => Promise.resolve({ fileName: 'a.md', markdown: '# a' })),
    remove: (id: string) => removeMock(id),
  },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: { getByNote: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../videos/components/VideoLinker', () => ({ VideoLinker: () => null }))

beforeEach(() => {
  removeMock.mockClear()
})

describe('NoteDetail — eliminar nota (ConfirmDialog)', () => {
  it('cancelar el modal NO borra la nota', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    const onBorrada = vi.fn()
    const user = userEvent.setup()
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={onBorrada} />)

    await user.click(screen.getByRole('button', { name: 'Eliminar' }))
    expect(screen.getByText('¿Eliminar la nota "[TEST] Nota a borrar"?')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Conservarla' }))

    expect(removeMock).not.toHaveBeenCalled()
    expect(onBorrada).not.toHaveBeenCalled()
  })

  it('confirmar borra la nota y notifica onBorrada', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    const onBorrada = vi.fn()
    const user = userEvent.setup()
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={onBorrada} />)

    await user.click(screen.getByRole('button', { name: 'Eliminar' }))
    await user.click(screen.getByRole('button', { name: 'Borrar nota' }))

    expect(removeMock).toHaveBeenCalledWith('n1')
    expect(onBorrada).toHaveBeenCalledWith('n1')
  })
})
