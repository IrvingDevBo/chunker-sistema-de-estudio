// Change flujos-diarios-completos, tarea 2.11 (spec pomodoro, D17): el registro de sesiones muestra el chip
// "interrumpido" en las entradas con estado Incompleto, y no en las Completo.
import { render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: () => Promise.resolve([{ id: 's1', name: '[TEST] Materia', type: 'Estudio', color: null }]) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([{ id: 't1', subjectId: 's1', name: '[TEST] Tema', difficulty: null, estimatedTimeMin: null }]) },
}))
vi.mock('../../pomodoro/services/journalService', () => ({
  journalService: {
    getBySubject: () => Promise.resolve([
      { sessionId: 'e1', date: '2026-10-02T10:00:00Z', topicName: '[TEST] Tema', focusMinutes: 25, content: 'Texto cortado', goal: null, achieved: null, status: 'Incompleto' },
      { sessionId: 'e2', date: '2026-10-01T10:00:00Z', topicName: '[TEST] Tema', focusMinutes: 25, content: 'Texto completo', goal: null, achieved: null, status: 'Completo' },
    ]),
  },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]), list: () => Promise.resolve([]) },
}))
vi.mock('../services/notesService', () => ({
  notesService: { getByTopic: () => Promise.resolve([]), getBySubject: () => Promise.resolve([]) },
}))

describe('LibraryPage — registro de sesiones (D17)', () => {
  it('la entrada Incompleto lleva el chip "interrumpido" y la Completo no', async () => {
    const { LibraryPage } = await import('./LibraryPage')
    render(
      <MemoryRouter initialEntries={['/biblioteca?subject=s1&topic=t1']}>
        <LibraryPage />
      </MemoryRouter>,
    )

    const cortada = (await screen.findByText('Texto cortado')).closest('li')!
    const completa = screen.getByText('Texto completo').closest('li')!

    expect(within(cortada).getByText('interrumpido')).toBeInTheDocument()
    expect(within(completa).queryByText('interrumpido')).not.toBeInTheDocument()
  })
})
