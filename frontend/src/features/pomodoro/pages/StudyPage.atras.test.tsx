// Change flujos-diarios-completos, tarea 9.1 (spec pomodoro, D9): "Atrás" del navegador durante el foco pausa el
// bloque, como el botón "Pausar", y muestra la pantalla de pausa. En otras fases no hace nada; los botones propios
// (Interrumpir) siguen funcionando igual.
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'
import type { PomodoroState } from '../types'

const pause = vi.fn((..._a: unknown[]) => Promise.resolve({}))
const terminate = vi.fn((..._a: unknown[]) => Promise.resolve({
  id: 's1', subjectId: 'sub1', topicId: 'top1', status: 'PendienteDeCierre', mode: 'Temporizador',
  focusPhaseMin: 25, notesPhaseMin: 5, offScreenPhaseMin: 5, startedAt: '2026-01-01T00:00:00Z', completedAt: null,
  actualFocusSec: null,
}))

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../services/pomodoroService', () => ({
  pomodoroService: {
    start: vi.fn(),
    complete: vi.fn(() => Promise.resolve()),
    pause: (...a: unknown[]) => pause(...a),
    terminate: (...a: unknown[]) => terminate(...a),
    getDescanso: vi.fn(),
    getPendiente: vi.fn(() => Promise.resolve(null)),
  },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))
vi.mock('../../subjects/services/subjectsService', () => ({ subjectsService: { getById: vi.fn(() => Promise.resolve({ id: 'sub1', name: 'M', type: 'Estudio' })) } }))
vi.mock('../../topics/services/topicsService', () => ({ topicsService: { getBySubject: vi.fn(() => Promise.resolve([])) } }))

const CLAVE = 'chunker_pomodoro'

function guardar(phase: PomodoroState['phase']) {
  const estado: PomodoroState = {
    sessionId: 's1', subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
    focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
    phase, phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false,
  }
  localStorage.setItem(CLAVE, JSON.stringify(estado))
}

async function renderizar() {
  const { StudyPage } = await import('./StudyPage')
  render(
    <MemoryRouter initialEntries={['/estudiar']}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/estudiar" element={<StudyPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

async function atras() {
  await act(async () => {
    window.dispatchEvent(new PopStateEvent('popstate'))
  })
}

beforeEach(() => {
  localStorage.clear()
  pause.mockClear()
  terminate.mockClear()
})

describe('StudyPage — "Atrás" pausa el foco (D9)', () => {
  it('con el foco en curso, "Atrás" pausa el bloque y muestra la pantalla de pausa', async () => {
    guardar('foco')
    await renderizar()
    await screen.findByRole('button', { name: 'Pausar' })

    await atras()

    expect(pause).toHaveBeenCalledWith('s1')
    expect(await screen.findByText(/El reloj está detenido/)).toBeInTheDocument()
  })

  it('al entrar al foco deja una entrada centinela en el historial', async () => {
    guardar('foco')
    await renderizar()
    await screen.findByRole('button', { name: 'Pausar' })

    expect(window.history.state).toMatchObject({ chunkerGuard: true })
  })

  it('en la fase de notas, "Atrás" no pausa nada', async () => {
    guardar('notas')
    await renderizar()
    await screen.findByText(/Notas/i)

    await atras()

    expect(pause).not.toHaveBeenCalled()
  })

  it('"Atrás" varias veces seguidas no pausa dos veces el mismo foco', async () => {
    guardar('foco')
    await renderizar()
    await screen.findByRole('button', { name: 'Pausar' })

    await atras()
    await screen.findByText(/El reloj está detenido/)
    await atras()

    expect(pause).toHaveBeenCalledTimes(1)
  })

  it('Interrumpir sigue funcionando igual', async () => {
    guardar('foco')
    await renderizar()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Interrumpir/ }))
    const confirmar = screen.queryByRole('button', { name: /Sí, interrumpir|Sí, terminar/ })
    if (confirmar) await user.click(confirmar)

    expect((await screen.findAllByText(/POMODORO SIN CERRAR/i)).length).toBeGreaterThan(0)
    expect(pause).not.toHaveBeenCalled()
  })
})
