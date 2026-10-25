// Tarea 6.5 (spec ai-tutor-review): "Revisar con IA" en la nota copia el prompt del tutor; si la nota
// no tiene Recurso, avisa pero copia igual.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'

const forNote = vi.fn()
const copiar = vi.fn((_t: string) => Promise.resolve(true))

vi.mock('../../../shared/utils/clipboard', () => ({ copiarAlPortapapeles: (t: string) => copiar(t) }))
vi.mock('../../import/services/tutorReviewService', () => ({ tutorReviewService: { forNote: (...a: unknown[]) => forNote(...a) } }))
vi.mock('../services/notesService', () => ({
  notesService: {
    getByTopic: vi.fn(() => Promise.resolve([])),
    getById: vi.fn(() => Promise.resolve(baseNote)),
    getMarkdown: vi.fn(() => Promise.resolve({ fileName: 'a.md', markdown: '# a' })),
    update: vi.fn(),
    exportToVault: vi.fn(),
  },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: { getByNote: vi.fn(() => Promise.resolve([])), create: vi.fn() },
}))
vi.mock('../../videos/components/VideoLinker', () => ({ VideoLinker: () => null }))
vi.mock('../../import/components/CardUpdateImport', () => ({ CardUpdateImport: () => null }))

const baseNote: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null, resource: 'La fuente de la nota',
}

beforeEach(() => {
  forNote.mockReset()
  forNote.mockResolvedValue({ prompt: '# Revisa mis tarjetas como tutor' })
  copiar.mockClear()
})

describe('NoteDetail: Revisar con IA (6.5)', () => {
  it('copia el prompt del tutor', async () => {
    const user = userEvent.setup()
    const { NoteDetail } = await import('./NoteDetail')
    render(<NoteDetail nota={baseNote} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: /Revisar con IA/ }))

    expect(forNote).toHaveBeenCalledWith('n1')
    expect(copiar).toHaveBeenCalledWith('# Revisa mis tarjetas como tutor')
  })

  it('sin Recurso avisa pero copia igual', async () => {
    const user = userEvent.setup()
    const { NoteDetail } = await import('./NoteDetail')
    render(<NoteDetail nota={{ ...baseNote, resource: null }} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: /Revisar con IA/ }))

    expect(copiar).toHaveBeenCalled()
    expect(await screen.findByText(/sin Recurso|no tiene Recurso/i)).toBeInTheDocument()
  })
})
