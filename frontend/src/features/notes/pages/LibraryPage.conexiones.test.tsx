// Tarea 8.4 (spec connection-questions): al abrir el tema "Conexiones y escenarios", la Biblioteca
// muestra un texto que explica qué es.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../../../shared/utils/clipboard', () => ({ copiarAlPortapapeles: () => Promise.resolve(true) }))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: () => Promise.resolve([{ id: 's1', name: '[TEST] Materia', type: 'Estudio', color: null, courseUrl: null }]) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: () => Promise.resolve([
      { id: 'tc', subjectId: 's1', name: 'Conexiones y escenarios', difficulty: null, estimatedTimeMin: null, cardsInPractice: 0, isConnections: true },
      { id: 't1', subjectId: 's1', name: '[TEST] Tema normal', difficulty: null, estimatedTimeMin: null, cardsInPractice: 0, isConnections: false },
    ]),
  },
}))
vi.mock('../../pomodoro/services/journalService', () => ({ journalService: { getBySubject: () => Promise.resolve([]) } }))
vi.mock('../../actionItems/services/actionItemsService', () => ({ actionItemsService: { getByTopic: () => Promise.resolve([]), list: () => Promise.resolve([]) } }))
vi.mock('../services/notesService', () => ({
  notesService: { getBySubject: () => Promise.resolve([]), getByTopic: () => Promise.resolve([]), getResourcesByTopic: vi.fn(), getResourcesBySubject: vi.fn() },
}))

async function render_(url: string) {
  const { LibraryPage } = await import('./LibraryPage')
  render(<MemoryRouter initialEntries={[url]}><LibraryPage /></MemoryRouter>)
}

describe('LibraryPage: tema de conexiones (8.4)', () => {
  it('al abrir el tema de conexiones muestra el texto explicativo', async () => {
    await render_('/biblioteca?subject=s1&topic=tc')
    expect(await screen.findByText(/conectan temas entre sí o los llevan a escenarios reales/i)).toBeInTheDocument()
  })

  it('en un tema normal no muestra ese texto', async () => {
    await render_('/biblioteca?subject=s1&topic=t1')
    // Espera a que cargue la página (el selector de tema ya existe).
    await screen.findByRole('option', { name: /Tema normal/ })
    expect(screen.queryByText(/escenarios reales/i)).not.toBeInTheDocument()
  })
})
