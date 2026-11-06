// Change flujos-diarios-completos, tarea 10.5 (spec app-navigation, "Corregir reportadas una tras otra", D10): abrir
// una reportada desde el panel (reported=1&returnTo=/bancos) ofrece "Guardar y siguiente": guarda, y navega a la
// siguiente reportada; en la última, guarda y vuelve al panel.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const update = vi.fn((id: string, q: string) => Promise.resolve({ id, noteId: 'n1', question: q, answer: 'R', marker: id, approvedAt: null }))
const getReportadas = vi.fn()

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
  notesService: {
    getByTopic: () => Promise.resolve([{
      id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'cuerpo', metaphor: null, difficulty: null,
      createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 1, videos: [],
      isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null,
    }]),
    getBySubject: () => Promise.resolve([]),
  },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: {
    getByNote: () => Promise.resolve([{ id: 'c1', noteId: 'n1', question: 'Pregunta 1', answer: 'R', marker: 'c1', approvedAt: null, metaphor: null }]),
    update: (...a: [string, string]) => update(...a),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getTarjetasReportadas: () => getReportadas() },
}))

const reportada = (id: string) => ({
  cardId: id, question: id, noteId: 'n1', topicName: 'T', subjectName: 'M', subjectId: 's1', topicId: 't1',
  questionProblem: true, metaphorProblem: false, remarks: [], lastFlaggedAt: '2026-11-01T00:00:00Z',
})

function Ubicacion() {
  const { pathname, search } = useLocation()
  return <p data-testid="ubicacion">{pathname + search}</p>
}

async function abrir(card: string) {
  const { LibraryPage } = await import('./LibraryPage')
  render(
    <MemoryRouter initialEntries={[`/biblioteca?subject=s1&topic=t1&note=n1&card=${card}&returnTo=%2Fbancos&reported=1`]}>
      <LibraryPage />
      <Ubicacion />
    </MemoryRouter>,
  )
}

beforeEach(() => {
  update.mockClear()
  getReportadas.mockReset()
})

describe('LibraryPage — "Guardar y siguiente" en reportadas (D10)', () => {
  it('guarda y navega a la siguiente reportada (la primera que no sea la recién guardada)', async () => {
    getReportadas.mockResolvedValue([reportada('c2'), reportada('c3')])
    await abrir('c1')
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Guardar y siguiente/ }))

    expect(update).toHaveBeenCalledWith('c1', 'Pregunta 1', 'R', null)
    const destino = await screen.findByTestId('ubicacion')
    await vi.waitFor(() => expect(destino.textContent).toContain('card=c2'))
    expect(destino.textContent).toContain('reported=1')
    expect(destino.textContent).toContain('returnTo=%2Fbancos')
  })

  it('en la última guarda y vuelve al panel (returnTo)', async () => {
    getReportadas.mockResolvedValue([])
    await abrir('c1')
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Guardar y siguiente/ }))

    await vi.waitFor(() => expect(screen.getByTestId('ubicacion').textContent).toBe('/bancos'))
    expect(update).toHaveBeenCalledTimes(1)
  })

  it('sin reported=1 no se ofrece "Guardar y siguiente"', async () => {
    getReportadas.mockResolvedValue([])
    const { LibraryPage } = await import('./LibraryPage')
    render(
      <MemoryRouter initialEntries={['/biblioteca?subject=s1&topic=t1&note=n1&card=c1']}>
        <LibraryPage />
      </MemoryRouter>,
    )
    await screen.findByRole('button', { name: /^Guardar$/ })
    expect(screen.queryByRole('button', { name: /Guardar y siguiente/ })).toBeNull()
  })
})
