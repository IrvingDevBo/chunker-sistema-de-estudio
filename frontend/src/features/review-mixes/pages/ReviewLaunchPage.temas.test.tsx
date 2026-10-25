// Tarea 9.3 (spec scoped-review): en ReviewLaunchPage se crea una mezcla de TEMAS y, al usarla, se
// navega a /repaso-espaciado?topics=… (no ?subjects=).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { ReviewMix } from '../types'

let mezclas: ReviewMix[] = []
const createMock = vi.fn()

vi.mock('../services/reviewMixesService', () => ({
  reviewMixesService: { getAll: () => Promise.resolve(mezclas), create: (d: unknown) => createMock(d), remove: vi.fn() },
}))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: () => Promise.resolve([
    { id: 's1', name: 'C#', type: 'Estudio', description: null, color: null, createdAt: '2026-01-01T00:00:00Z', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional' },
    { id: 's2', name: 'SO', type: 'Estudio', description: null, color: null, createdAt: '2026-01-01T00:00:00Z', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional' },
  ]) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: (id: string) => Promise.resolve(
      id === 's1'
        ? [{ id: 't1', subjectId: 's1', name: 'Hilos', difficulty: null, estimatedTimeMin: null, cardsInPractice: 0 }]
        : [{ id: 't2', subjectId: 's2', name: 'Planificador', difficulty: null, estimatedTimeMin: null, cardsInPractice: 0 }],
    ),
  },
}))

beforeEach(() => {
  mezclas = []
  createMock.mockReset()
  createMock.mockImplementation((d) => Promise.resolve({ id: 'mix-new', name: d.name, subjectIds: [], topics: [] }))
})

async function renderPage() {
  const { ReviewLaunchPage } = await import('./ReviewLaunchPage')
  render(<MemoryRouter><ReviewLaunchPage /></MemoryRouter>)
}

describe('ReviewLaunchPage — mezclas de temas (9.3)', () => {
  it('una mezcla de temas se lanza con ?topics= (no ?subjects=)', async () => {
    mezclas = [{ id: 'mix-t', name: 'Concurrencia', subjectIds: [], topics: [
      { topicId: 't1', topicName: 'Hilos', subjectName: 'C#' },
      { topicId: 't2', topicName: 'Planificador', subjectName: 'SO' },
    ] }]
    await renderPage()

    const lanzar = await screen.findByRole('link', { name: /Concurrencia/ })
    expect(lanzar).toHaveAttribute('href', '/repaso-espaciado?topics=t1,t2')
  })

  it('crear una mezcla de temas llama a create con topicIds', async () => {
    const user = userEvent.setup()
    await renderPage()

    await user.click(await screen.findByRole('button', { name: /crear mezcla/i }))
    await user.click(screen.getByRole('button', { name: 'Temas' }))
    // Los temas de todas las materias se cargan con su materia.
    await user.type(screen.getByPlaceholderText(/nombre de la mezcla/i), 'Concurrencia')
    await user.click(await screen.findByLabelText(/C# · Hilos/))
    await user.click(await screen.findByLabelText(/SO · Planificador/))
    await user.click(screen.getByRole('button', { name: /guardar mezcla/i }))

    expect(createMock).toHaveBeenCalledWith({ name: 'Concurrencia', topicIds: ['t1', 't2'] })
  })
})
