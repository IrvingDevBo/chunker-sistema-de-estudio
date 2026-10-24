// G4 (spec pomodoro, design D3): cancelar el foco lo cierra en el SERVIDOR antes de limpiar
// el estado local. Si el servidor falla, se avisa y el estado guardado se conserva.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'
import type { PomodoroState } from '../types'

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
    cancel: vi.fn(() => Promise.resolve({})),
    getDescanso: vi.fn(),
    getPendiente: vi.fn(() => Promise.resolve(null)),
  },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))

const CLAVE = 'chunker_pomodoro'

function guardarFoco() {
  const estado: PomodoroState = {
    sessionId: 's1', subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
    focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
    phase: 'foco', phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false,
  }
  localStorage.setItem(CLAVE, JSON.stringify(estado))
}

async function renderizarEnFoco() {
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

// Abre la confirmación de "Cancelar sesión" y confirma.
async function confirmarCancelarSesion() {
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Cancelar sesión' }))
  await user.click(screen.getByRole('button', { name: 'Sí, cancelar sesión' }))
}

describe('StudyPage — cancelar el foco cierra la sesión en el servidor', () => {
  beforeEach(() => {
    localStorage.clear()
    vi.clearAllMocks()
  })

  it('llama a cancel del servidor ANTES de limpiar el estado guardado', async () => {
    const { pomodoroService } = await import('../services/pomodoroService')
    guardarFoco()
    const claveAlLlamar: boolean[] = []
    vi.mocked(pomodoroService.cancel).mockImplementation(async () => {
      claveAlLlamar.push(localStorage.getItem(CLAVE) !== null)
      return {} as never
    })

    await renderizarEnFoco()
    await confirmarCancelarSesion()

    await vi.waitFor(() => expect(pomodoroService.cancel).toHaveBeenCalledWith('s1'))
    // Al momento de llamar al servidor, el estado local todavía existía.
    expect(claveAlLlamar).toEqual([true])
    await vi.waitFor(() => expect(localStorage.getItem(CLAVE)).toBeNull())
  })

  it('si el servidor falla, avisa y conserva el estado guardado', async () => {
    const { pomodoroService } = await import('../services/pomodoroService')
    guardarFoco()
    vi.mocked(pomodoroService.cancel).mockRejectedValueOnce(new Error('[TEST] red caída'))

    await renderizarEnFoco()
    await confirmarCancelarSesion()

    await vi.waitFor(() => expect(document.querySelector('p.error')).not.toBeNull())
    expect(pomodoroService.cancel).toHaveBeenCalledWith('s1')
    expect(localStorage.getItem(CLAVE)).not.toBeNull()
  })
})
