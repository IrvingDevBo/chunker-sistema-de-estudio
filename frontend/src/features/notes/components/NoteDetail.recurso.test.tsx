// Recurso de la nota (change study-core-ai-tutor-loop-and-pause, tarea 4.3; spec note-resource).
// QUÉ: el Recurso (la fuente de ESTA nota) se muestra en la nota y se edita en su formulario, y
// viaja en el PUT. POR QUÉ viaja siempre: el backend trata el Recurso omitido como "no tocar", pero
// el formulario lo manda con su valor actual para que el guardado sea explícito.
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

const RECURSO = '[TEST] Transcripción: el sistema nervioso transmite señales'

const nota: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null, resource: RECURSO,
}

beforeEach(() => {
  update.mockReset()
  update.mockResolvedValue({ ...nota })
})

describe('NoteDetail: Recurso de la nota (A2a)', () => {
  it('muestra el Recurso de la nota en su sección "Recurso"', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    expect(screen.getByRole('heading', { name: 'Recurso' })).toBeInTheDocument()
    expect(screen.getByText(RECURSO)).toBeInTheDocument()
  })

  it('en edición el Recurso se edita en su campo y guardar envía el texto nuevo', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    const user = userEvent.setup()
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: 'Editar' }))
    const campo = screen.getByLabelText('Recurso')
    expect(campo).toHaveValue(RECURSO)
    await user.clear(campo)
    // Sin corchetes: user.type trata "[" como inicio de una tecla especial.
    await user.type(campo, 'Apuntes nuevos')
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }))

    expect(update).toHaveBeenCalledWith('n1', expect.objectContaining({ resource: 'Apuntes nuevos' }))
  })

  it('guardar sin tocar el Recurso igual lo envía con su valor actual (no lo borra en silencio)', async () => {
    const { NoteDetail } = await import('./NoteDetail')
    const user = userEvent.setup()
    render(<NoteDetail nota={nota} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: 'Editar' }))
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }))

    expect(update).toHaveBeenCalledWith('n1', expect.objectContaining({ resource: RECURSO }))
  })
})
