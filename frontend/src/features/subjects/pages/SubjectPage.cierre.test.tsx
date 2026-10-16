// Conteo de cierre por tema en la página de materia (8.3/8.4 de ui-hub-jerarquia-y-cierre-guiado).
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/subjectsService', () => ({
  subjectsService: {
    getById: vi.fn(() =>
      Promise.resolve({ id: 'm1', name: '[TEST] Álgebra', description: null, color: null, createdAt: '', type: 'Estudio' }),
    ),
    remove: vi.fn(),
  },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn() } }))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: vi.fn(() => Promise.resolve([{ id: 't1', name: 'Matrices' }, { id: 't2', name: 'Vacío' }])) },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: {
    getByTopic: vi.fn((id: string) =>
      Promise.resolve(id === 't1' ? [{ cards: 0 }, { cards: 2 }, { cards: 0 }] : []),
    ),
  },
}))

describe('SubjectPage — conteo de cierre por tema', () => {
  it('muestra "N notas · M sin cerrar" arriba de cada tema con notas, sin barra ni %', async () => {
    const { SubjectPage } = await import('./SubjectPage')
    render(
      <MemoryRouter initialEntries={['/materia/m1']}>
        <Routes>
          <Route path="/materia/:id" element={<SubjectPage />} />
        </Routes>
      </MemoryRouter>,
    )
    expect(await screen.findByText('Matrices')).toBeInTheDocument()
    expect(await screen.findByText('3 notas · 2 sin cerrar')).toBeInTheDocument()
    expect(screen.queryByRole('progressbar')).toBeNull()
  })
})
