// Change flujos-diarios-completos, tarea 4.9 (spec subject-study-ui, "Estudiar un tema desde la página de la
// materia", D18): cada fila de tema ofrece "Estudiar" hacia el setup con materia y tema elegidos, antes de
// "Renombrar" y separado de "Borrar".
import { render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

const materia: Subject = {
  id: 'materia-1', name: '[TEST] Álgebra', description: null, color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z', type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'aTiempo',
}

vi.mock('../services/subjectsService', () => ({
  subjectsService: { getById: vi.fn(() => Promise.resolve(materia)), remove: vi.fn() },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: vi.fn(() => Promise.resolve([
      { id: 't1', subjectId: 'materia-1', name: 'Arboles', difficulty: 4, createdAt: '2026-01-01T00:00:00Z', estimatedTimeMin: 30, cardsInPractice: 0 },
    ])),
    update: vi.fn(), remove: vi.fn(),
  },
}))
vi.mock('../../notes/services/notesService', () => ({ notesService: { getByTopic: vi.fn(() => Promise.resolve([{ cards: 5 }])) } }))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn(() => Promise.resolve([])) } }))

describe('SubjectPage — "Estudiar" en la fila del tema (D18)', () => {
  it('la fila ofrece Estudiar hacia el setup con la materia y el tema, separado de Borrar', async () => {
    const { SubjectPage } = await import('./SubjectPage')
    render(
      <MemoryRouter initialEntries={['/materia/materia-1']}>
        <Routes><Route path="/materia/:id" element={<SubjectPage />} /></Routes>
      </MemoryRouter>,
    )
    const fila = (await screen.findByRole('link', { name: 'Arboles' })).closest('li') as HTMLElement

    const estudiar = within(fila).getByRole('link', { name: 'Estudiar' })
    expect(estudiar).toHaveAttribute('href', '/estudiar?subject=materia-1&topic=t1')

    const borrar = within(fila).getByRole('button', { name: 'Borrar' })
    expect(borrar.closest('.tema-fila__peligro')).not.toBeNull()
    expect(estudiar.closest('.tema-fila__peligro')).toBeNull()
  })
})
