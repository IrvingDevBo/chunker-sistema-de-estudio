// Change flujos-diarios-completos, tarea 10.3 (spec guided-closure / app-navigation, D10): la Biblioteca muestra un
// "Volver" cuando se abre con `returnTo`, y solo acepta rutas internas; cualquier otra cosa vuelve al tablero.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: () => Promise.resolve([{ id: 's1', name: '[TEST] Materia', type: 'Estudio', color: null }]) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([{ id: 't1', subjectId: 's1', name: '[TEST] Tema', difficulty: null, estimatedTimeMin: null }]) },
}))
vi.mock('../../pomodoro/services/journalService', () => ({ journalService: { getBySubject: () => Promise.resolve([]) } }))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]), list: () => Promise.resolve([]) },
}))
vi.mock('../services/notesService', () => ({
  notesService: { getByTopic: () => Promise.resolve([]), getBySubject: () => Promise.resolve([]) },
}))

async function abrir(query: string) {
  const { LibraryPage } = await import('./LibraryPage')
  render(
    <MemoryRouter initialEntries={[`/biblioteca?subject=s1&topic=t1${query}`]}>
      <LibraryPage />
    </MemoryRouter>,
  )
  await screen.findByText('Biblioteca de chunks')
}

describe('LibraryPage — Volver con returnTo (D10)', () => {
  it('con returnTo=/estudiar muestra "Volver" hacia /estudiar', async () => {
    await abrir('&returnTo=%2Festudiar')
    expect(screen.getByRole('link', { name: /Volver/ })).toHaveAttribute('href', '/estudiar')
  })

  it('con returnTo externo "Volver" lleva al tablero, nunca fuera de la app', async () => {
    await abrir('&returnTo=https%3A%2F%2Fx.com')
    expect(screen.getByRole('link', { name: /Volver/ })).toHaveAttribute('href', '/')
  })

  it('con returnTo de protocolo relativo "Volver" lleva al tablero', async () => {
    await abrir('&returnTo=%2F%2Fejemplo.com')
    expect(screen.getByRole('link', { name: /Volver/ })).toHaveAttribute('href', '/')
  })

  it('sin returnTo no hay "Volver"', async () => {
    await abrir('')
    expect(screen.queryByRole('link', { name: /Volver/ })).toBeNull()
  })
})
