// Pulido F2 (change study-core-ai-tutor-loop-and-pause, tarea 2.2; spec subject-study-ui, "Fila del
// tema con acciones separadas"). QUÉ: cada fila de tema tiene su propia clase (.tema-fila), ya no
// reutiliza .plan-hoy-lista, y "Borrar" va en un contenedor apartado. POR QUÉ: la fila reusaba la
// lista del plan del día, y "Borrar" quedaba pegado a "Renombrar".
import { render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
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
    getBySubject: vi.fn(() =>
      Promise.resolve([
        { id: 't1', subjectId: 'materia-1', name: 'Arboles', difficulty: 4, createdAt: '2026-01-01T00:00:00Z', estimatedTimeMin: 30, cardsInPractice: 0 },
      ]),
    ),
    update: vi.fn(() => Promise.resolve({})),
    remove: vi.fn(() => Promise.resolve()),
  },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: { getByTopic: vi.fn(() => Promise.resolve([{ cards: 5 }])) },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn(() => Promise.resolve([])) } }))

beforeEach(() => {
  vi.clearAllMocks()
})

async function filaDelTema() {
  const { SubjectPage } = await import('./SubjectPage')
  render(
    <MemoryRouter initialEntries={['/materia/materia-1']}>
      <Routes><Route path="/materia/:id" element={<SubjectPage />} /></Routes>
    </MemoryRouter>,
  )
  const enlace = await screen.findByRole('link', { name: 'Arboles' })
  return enlace.closest('li') as HTMLElement
}

describe('SubjectPage: fila del tema (F2)', () => {
  it('la fila del tema usa la clase .tema-fila', async () => {
    const fila = await filaDelTema()
    expect(fila).toHaveClass('tema-fila')
  })

  it('la fila ya no reutiliza la lista del plan de hoy (.plan-hoy-lista)', async () => {
    const fila = await filaDelTema()
    expect(fila.closest('.plan-hoy-lista')).toBeNull()
  })

  it('"Borrar" va en un contenedor apartado (.tema-fila__peligro), no junto a las demás acciones', async () => {
    const fila = await filaDelTema()
    const borrar = within(fila).getByRole('button', { name: 'Borrar' })
    expect(borrar.parentElement).toHaveClass('tema-fila__peligro')
  })

  it('"Renombrar" se ve en reposo con el mismo estilo de botón pequeño secundario', async () => {
    const fila = await filaDelTema()
    expect(within(fila).getByRole('button', { name: 'Renombrar' })).toHaveClass('secundario', 'pequeno')
  })
})
