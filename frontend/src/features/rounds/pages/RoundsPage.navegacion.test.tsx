// Barra de navegación en las rondas (change polish-header-and-vocabulary, D5): solo se oculta con
// una ronda abierta respondiéndose; en la configuración y en el detalle/historial se muestra.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'
import type { RoundDetail } from '../types'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))

const item = (n: number) => ({
  answerId: `a${n}`, order: n, cardId: `c${n}`, question: `Pregunta ${n}`, answer: `Respuesta ${n}`,
  topicName: 'Tema', subjectName: 'Materia', subjectColor: null, myAnswer: null, result: null,
  metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
})
const ronda: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'Turbo', createdAt: '2026-01-01', closedAt: null,
  topics: ['Tema'], items: [item(1)],
}
const cerrada: RoundDetail = { ...ronda, closedAt: '2026-01-01' }

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.resolve(ronda)),
    saveAnswer: vi.fn(() => Promise.resolve()),
    close: vi.fn(() => Promise.resolve(cerrada)),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

async function renderPage() {
  const { RoundsPage } = await import('./RoundsPage')
  render(
    <MemoryRouter initialEntries={['/rondas']}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/rondas" element={<RoundsPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

const barra = () => screen.queryByRole('navigation', { name: /principal/i })

describe('RoundsPage — barra de navegación', () => {
  it('se muestra en la configuración y se oculta con la ronda abierta', async () => {
    await renderPage()
    const retomar = await screen.findByRole('button', { name: /Retomar ronda/ })
    expect(barra()).toBeInTheDocument()
    await userEvent.click(retomar)
    await screen.findByText('Pregunta 1')
    expect(barra()).not.toBeInTheDocument()
  })

  it('reaparece en el detalle al cerrar la ronda', async () => {
    await renderPage()
    await userEvent.click(await screen.findByRole('button', { name: /Retomar ronda/ }))
    await screen.findByText('Pregunta 1')
    await userEvent.click(screen.getByRole('button', { name: /Terminar y cerrar ahora/ }))
    await screen.findByText(/Ronda del/)
    expect(barra()).toBeInTheDocument()
  })

  // Recurso (A2a, spec note-resource): la ronda no muestra el Recurso de la nota. Guard: el ítem
  // trae el texto a propósito para que un descuido en la página se note.
  it('no muestra el Recurso de la nota de una tarjeta de la ronda', async () => {
    const { roundsService } = await import('../services/roundsService')
    vi.mocked(roundsService.getOpen).mockResolvedValue({
      ...ronda,
      items: [{ ...item(1), resource: '[TEST] Fuente secreta de la nota' } as RoundDetail['items'][number]],
    })
    try {
      await renderPage()
      await userEvent.click(await screen.findByRole('button', { name: /Retomar ronda/ }))
      await screen.findByText('Pregunta 1')
      expect(screen.queryByText(/Fuente secreta/)).toBeNull()
    } finally {
      vi.mocked(roundsService.getOpen).mockResolvedValue(ronda)
    }
  })
})
