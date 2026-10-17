// Tests de la vista nota-protagonista (8.1, 8.3 y 9.1-9.2 de ui-hub-jerarquia-y-cierre-guiado).
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'
import type { Card } from '../../cards/types'

const nota: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'Texto COMPLETO de la nota para estudiar.',
  metaphor: null, difficulty: null, createdAt: '2026-01-01T00:00:00Z', updatedAt: null,
  tags: [], links: [], cards: 0, videos: [],
}
let tarjetas: Card[] = []
const createCardMock = vi.fn()

vi.mock('../services/notesService', () => ({
  notesService: {
    getByTopic: vi.fn(() => Promise.resolve([])),
    getById: vi.fn(() => Promise.resolve(nota)),
    getMarkdown: vi.fn(() => Promise.resolve({ fileName: 'a.md', markdown: '# a' })),
  },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: {
    getByNote: vi.fn(() => Promise.resolve(tarjetas)),
    create: (...a: unknown[]) => createCardMock(...a),
  },
}))
vi.mock('../../videos/components/VideoLinker', () => ({ VideoLinker: () => null }))

function tarjeta(id: string): Card {
  return { id, noteId: 'n1', question: `P ${id}`, answer: `R ${id}`, marker: '', interval: 1, easeFactor: 2.5,
    repetitions: 0, nextReview: '2099-01-01T00:00:00Z', lastResult: null, metaphor: null, approvedAt: '2026-01-01T00:00:00Z' }
}

async function renderDetail(n: Note = nota) {
  const { NoteDetail } = await import('./NoteDetail')
  render(<NoteDetail nota={n} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)
}

beforeEach(() => {
  tarjetas = []
  createCardMock.mockReset()
  createCardMock.mockImplementation((_n, q) => Promise.resolve(tarjeta(`nueva-${q}`)))
})

describe('NoteDetail — nota protagonista (8.1)', () => {
  it('muestra el texto completo de la nota y la creación de tarjetas como acción principal', async () => {
    await renderDetail()
    expect(screen.getByText('Texto COMPLETO de la nota para estudiar.')).toBeInTheDocument()
    const crear = screen.getByRole('button', { name: '+ Tarjeta' })
    expect(crear).not.toHaveClass('ghost')
  })

  it('copiar markdown está subordinado (botón ghost pequeño)', async () => {
    await renderDetail()
    const copiar = screen.getByRole('button', { name: /Copiar markdown/ })
    expect(copiar).toHaveClass('ghost')
    expect(copiar).toHaveClass('pequeno')
  })

  it('las tarjetas existentes se listan como estado calmo, sin contador destacado', async () => {
    tarjetas = [tarjeta('a'), tarjeta('b')]
    await renderDetail({ ...nota, cards: 2 })
    expect(await screen.findByText('P a')).toBeInTheDocument()
    expect(screen.getByText('P b')).toBeInTheDocument()
  })
})

describe('NoteDetail — pipeline por nota (8.3)', () => {
  it('sin tarjetas: etapa de tarjetas pendiente, sin barra ni porcentaje', async () => {
    await renderDetail()
    const etapas = screen.getByRole('list', { name: 'Estado de cierre de la nota' })
    expect(within(etapas).getByText(/tarjetas pendientes/)).toBeInTheDocument()
    expect(screen.queryByRole('progressbar')).toBeNull()
    expect(document.body.textContent).not.toMatch(/\d\s*%/)
  })

  it('con tarjetas: la etapa de tarjetas queda hecha', async () => {
    await renderDetail({ ...nota, cards: 2 })
    const etapas = screen.getByRole('list', { name: 'Estado de cierre de la nota' })
    expect(within(etapas).queryByText(/pendientes/)).toBeNull()
  })
})

describe('NoteDetail — pegar lote (9.1, 9.2)', () => {
  async function pegar(texto: string) {
    const user = userEvent.setup()
    await renderDetail()
    await user.click(screen.getByRole('button', { name: /Importar tarjetas/ }))
    await user.click(screen.getByLabelText('Lote de tarjetas'))
    await user.paste(texto)
    await user.click(screen.getByRole('button', { name: 'Revisar' }))
    return user
  }

  it('muestra un preview y NO crea nada hasta confirmar; la línea sin :: se señala inválida', async () => {
    await pegar('P1 :: R1\nlinea sin separador')
    expect(screen.getByText('P1')).toBeInTheDocument()
    expect(screen.getByText(/Línea 2 inválida/)).toBeInTheDocument()
    expect(createCardMock).not.toHaveBeenCalled()
  })

  it('al confirmar crea solo las válidas', async () => {
    const user = await pegar('P1 :: R1\nbasura\nP2 :: R2')
    await user.click(screen.getByRole('button', { name: /Guardar 2 tarjetas/ }))
    expect(createCardMock).toHaveBeenCalledTimes(2)
    expect(createCardMock).toHaveBeenNthCalledWith(1, 'n1', 'P1', 'R1')
  })
})
