// Spec ui-language (change polish-header-and-vocabulary, tarea 5.1): la Biblioteca llama "Registro" a lo registrado.
// QUÉ cubre: título "Registro de sesiones" y botón "Exportar registro" (la ruta `/bitacora` vive en journalService).
// POR QUÉ: solo cambia el texto visible; datos y rutas conservan su nombre interno.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: {
    getAll: () => Promise.resolve([{ id: 's1', name: '[TEST] Materia', type: 'Estudio', color: null, courseUrl: null }]),
  },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([]) },
}))
vi.mock('../../pomodoro/services/journalService', () => ({
  journalService: {
    getBySubject: () => Promise.resolve([
      { sessionId: 'x1', date: '2026-01-01T00:00:00Z', topicName: '[TEST] Tema', focusMinutes: 25, content: 'hice algo', goal: null, achieved: null },
    ]),
  },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]), list: () => Promise.resolve([]) },
}))
vi.mock('../services/notesService', () => ({
  notesService: { getBySubject: () => Promise.resolve([]), getByTopic: () => Promise.resolve([]) },
}))

describe('LibraryPage: vocabulario del registro', () => {
  it('usa "Registro de sesiones" y "Exportar registro", sin "bitácora" visible', async () => {
    const { LibraryPage } = await import('./LibraryPage')
    const { container } = render(
      <MemoryRouter initialEntries={['/biblioteca?subject=s1']}><LibraryPage /></MemoryRouter>,
    )
    expect(await screen.findByRole('heading', { name: /Registro de sesiones/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Exportar registro/ })).toBeInTheDocument()
    expect(container.textContent).not.toMatch(/bit[aá]cora/i)
  })
})
