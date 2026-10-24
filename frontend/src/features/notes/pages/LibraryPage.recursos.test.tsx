// Recolectar recursos (change study-core-ai-tutor-loop-and-pause, tarea 4.5; spec note-resource, A2b).
// QUÉ: el tema y la materia copian un Markdown con los Recursos de sus notas, y la UI confirma cuántos.
// Sin Recursos, avisa y NO toca el portapapeles.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const copiar = vi.fn((_texto: string) => Promise.resolve(true))
const getResourcesByTopic = vi.fn()
const getResourcesBySubject = vi.fn()

vi.mock('../../../shared/utils/clipboard', () => ({
  copiarAlPortapapeles: (texto: string) => copiar(texto),
}))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: {
    getAll: () => Promise.resolve([
      { id: 's1', name: '[TEST] Materia uno', type: 'Estudio', color: null, courseUrl: null },
    ]),
  },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: () => Promise.resolve([{ id: 't1', subjectId: 's1', name: '[TEST] Tema uno', difficulty: null, estimatedTimeMin: null }]),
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
    getBySubject: () => Promise.resolve([]),
    getByTopic: () => Promise.resolve([]),
    getResourcesByTopic: (...a: unknown[]) => getResourcesByTopic(...a),
    getResourcesBySubject: (...a: unknown[]) => getResourcesBySubject(...a),
  },
}))

async function renderBiblioteca(url: string) {
  const { LibraryPage } = await import('./LibraryPage')
  render(
    <MemoryRouter initialEntries={[url]}>
      <LibraryPage />
    </MemoryRouter>,
  )
}

beforeEach(() => {
  copiar.mockClear()
  getResourcesByTopic.mockReset()
  getResourcesBySubject.mockReset()
})

describe('LibraryPage: recolectar recursos (A2b)', () => {
  it('en el tema copia el Markdown de sus recursos y confirma la cantidad', async () => {
    getResourcesByTopic.mockResolvedValue({ markdown: '## [TEST] Nota\n\nFuente', cantidad: 2 })
    const user = userEvent.setup()
    await renderBiblioteca('/biblioteca?subject=s1&topic=t1')

    await user.click(await screen.findByRole('button', { name: 'Recolectar recursos del tema' }))

    expect(getResourcesByTopic).toHaveBeenCalledWith('t1')
    expect(copiar).toHaveBeenCalledWith('## [TEST] Nota\n\nFuente')
    expect(await screen.findByText('Se copiaron 2 recursos.')).toBeInTheDocument()
  })

  it('en la materia copia los recursos de todos sus temas y confirma la cantidad', async () => {
    getResourcesBySubject.mockResolvedValue({ markdown: '## [TEST] Nota A\n\nA', cantidad: 1 })
    const user = userEvent.setup()
    await renderBiblioteca('/biblioteca?subject=s1')

    await user.click(await screen.findByRole('button', { name: 'Recolectar recursos de la materia' }))

    expect(getResourcesBySubject).toHaveBeenCalledWith('s1')
    expect(copiar).toHaveBeenCalledWith('## [TEST] Nota A\n\nA')
    expect(await screen.findByText('Se copió 1 recurso.')).toBeInTheDocument()
  })

  it('sin recursos avisa y no toca el portapapeles', async () => {
    getResourcesByTopic.mockResolvedValue({ markdown: '', cantidad: 0 })
    const user = userEvent.setup()
    await renderBiblioteca('/biblioteca?subject=s1&topic=t1')

    await user.click(await screen.findByRole('button', { name: 'Recolectar recursos del tema' }))

    expect(await screen.findByText(/no hay recursos/i)).toBeInTheDocument()
    expect(copiar).not.toHaveBeenCalled()
  })
})
