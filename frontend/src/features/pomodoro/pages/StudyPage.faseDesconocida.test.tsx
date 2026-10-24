// Escenario "Fase desconocida" (spec app-navigation, polish-header-and-vocabulary D5): si la
// pantalla de estudio recibe un pomodoro con una fase que el ciclo no conoce, la barra SE MUESTRA
// para que el usuario nunca quede sin salida. El estado guardado en localStorage ya se descarta si
// su fase es desconocida (savedState), así que se simula el estado en el hook del temporizador.
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../services/pomodoroService', () => ({
  pomodoroService: { getPendiente: vi.fn(() => Promise.resolve(null)) },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))
vi.mock('../hooks/usePomodoroTimer', () => ({
  usePomodoroTimer: () => ({
    estado: {
      sessionId: 's1', subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
      focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
      phase: 'faseInventada', phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false,
    },
    faseTerminada: false,
    salir: vi.fn(),
    empezar: vi.fn(),
  }),
}))

describe('StudyPage — fase desconocida', () => {
  it('muestra la barra de navegación', async () => {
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
    // Se espera a que se asiente el efecto del hook (pendiente consultado) antes de afirmar.
    await vi.waitFor(() => expect(screen.getByRole('navigation', { name: /principal/i })).toBeInTheDocument())
    await new Promise((r) => setTimeout(r, 20))
    expect(screen.getByRole('navigation', { name: /principal/i })).toBeInTheDocument()
  })
})
