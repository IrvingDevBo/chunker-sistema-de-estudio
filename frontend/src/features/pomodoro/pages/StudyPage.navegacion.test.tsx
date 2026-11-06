// Navegación global y ciclo de estudio (spec app-navigation, "Sin navegación durante el
// ciclo de estudio"): la barra se ve al preparar la sesión y desaparece mientras corre el
// pomodoro. Se renderiza StudyPage dentro de AppLayout, como en la app real.
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'
import type { PomodoroState } from '../types'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 1 })) },
}))
vi.mock('../services/pomodoroService', () => ({
  pomodoroService: {
    start: vi.fn(),
    complete: vi.fn(() => Promise.resolve()),
    getDescanso: vi.fn(),
    getPendiente: vi.fn(() => Promise.resolve(null)),
  },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))

function guardarEstado(phase: PomodoroState['phase'], mode: PomodoroState['mode'] = 'Temporizador') {
  const base: PomodoroState = {
    sessionId: 's1', subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
    focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode,
    phase, phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false,
  }
  localStorage.setItem('chunker_pomodoro', JSON.stringify(base))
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

const barra = () => screen.queryByRole('navigation', { name: /principal/i })

describe('StudyPage — barra de navegación', () => {
  beforeEach(() => localStorage.clear())

  it('se muestra en el formulario de preparación', async () => {
    await renderizar()
    expect(await screen.findByRole('navigation', { name: /principal/i })).toBeInTheDocument()
  })

  it.each(['foco', 'notas', 'sinPantalla', 'cierre'] as const)('se oculta en la fase %s', async (fase) => {
    guardarEstado(fase)
    await renderizar()
    // Se espera a que StudyPage haya consultado el pendiente y renderizado la fase.
    await vi.waitFor(() => expect(barra()).not.toBeInTheDocument())
  })

  // Cierre pendiente (spec app-navigation): es el cierre de un ciclo que se cortó (emergencia o
  // pausa vencida); no hay estado local, pero sigue siendo parte del ciclo y no muestra la barra.
  it('se oculta en el cierre pendiente (sin estado local)', async () => {
    const { pomodoroService } = await import('../services/pomodoroService')
    vi.mocked(pomodoroService.getPendiente).mockResolvedValueOnce({
      id: 'p1', subjectId: 'sub1', topicId: 'top1', status: 'PendienteDeCierre',
    } as never)
    await renderizar()
    // Se espera a que la rama de pendiente se haya pintado (la barra deja de estar).
    await vi.waitFor(() => expect(barra()).not.toBeInTheDocument())
  })

  it('reaparece al terminar el ciclo', async () => {
    guardarEstado('terminado')
    await renderizar()
    expect(await screen.findByRole('navigation', { name: /principal/i })).toBeInTheDocument()
  })
})

describe('StudyPage — foco en cronómetro (spec pomodoro)', () => {
  beforeEach(() => localStorage.clear())

  it('ofrece "Interrumpir" y solo un botón contiene "Terminar"', async () => {
    guardarEstado('foco', 'Cronometro')
    await renderizar()
    expect(await screen.findByRole('button', { name: 'Interrumpir' })).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: /Terminar/ })).toHaveLength(1)
  })
})
