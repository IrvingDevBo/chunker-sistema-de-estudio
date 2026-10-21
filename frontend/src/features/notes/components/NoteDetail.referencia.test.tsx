// Tests de la marca "material de referencia" en la edición de la nota (change add-vault-export, tarea 6.2).
// Verifican que la casilla se muestra en el formulario de edición y que viaja en el PUT (isReference).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'

const update = vi.fn()

vi.mock('../services/notesService', () => ({
  notesService: {
    getByTopic: vi.fn(() => Promise.resolve([])),
    getById: vi.fn(() => Promise.resolve(nota)),
    getMarkdown: vi.fn(() => Promise.resolve({ fileName: 'a.md', markdown: '# a' })),
    update: (...a: unknown[]) => update(...a),
    exportToVault: vi.fn(),
  },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: { getByNote: vi.fn(() => Promise.resolve([])), create: vi.fn() },
}))
vi.mock('../../videos/components/VideoLinker', () => ({ VideoLinker: () => null }))

const nota: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null,
}

beforeEach(() => {
  update.mockReset()
  update.mockResolvedValue({ ...nota, isReference: true })
})

describe('NoteDetail: marcar como referencia (6.2)', () => {
  it('en edición muestra la casilla "Material de referencia" sin marcar si la nota no lo es', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    const user = userEvent.setup()
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: 'Editar' }))

    const casilla = screen.getByRole('checkbox', { name: /Material de referencia/ })
    expect(casilla).not.toBeChecked()
  })

  it('guardar la edición envía isReference al backend', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    const user = userEvent.setup()
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: 'Editar' }))
    await user.click(screen.getByRole('checkbox', { name: /Material de referencia/ }))
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }))

    expect(update).toHaveBeenCalledWith('n1', expect.objectContaining({ isReference: true }))
  })
})
