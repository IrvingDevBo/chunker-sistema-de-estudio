// Change flujos-diarios-completos, tarea 9.5 (spec pomodoro, "Resolver un pendiente deja limpio el estado local",
// D20, hallazgo N1): si al entrar había un ciclo guardado en pausa y el servidor ya lo pasó a "pendiente de cierre",
// resolverlo (cerrar sin nota o crear la nota) borra el estado guardado de ESA sesión; el estado de otra sesión no se
// toca. Antes reaparecía una pausa fantasma ("Reanudar") de una sesión ya cerrada.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'
import type { PomodoroState } from '../types'

const closeWithoutNote = vi.fn((..._a: unknown[]) => Promise.resolve({}))
const complete = vi.fn((..._a: unknown[]) => Promise.resolve({}))
const crearNota = vi.fn((..._a: unknown[]) => Promise.resolve({ id: 'n1' }))

const pendiente = {
  id: 's1', subjectId: 'sub1', topicId: 'top1', status: 'PendienteDeCierre', mode: 'Temporizador',
  focusPhaseMin: 25, notesPhaseMin: 5, offScreenPhaseMin: 5, startedAt: '2026-01-01T00:00:00Z', completedAt: null,
  actualFocusSec: null,
}

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../services/pomodoroService', () => ({
  pomodoroService: {
    start: vi.fn(),
    complete: (...a: unknown[]) => complete(...a),
    closeWithoutNote: (...a: unknown[]) => closeWithoutNote(...a),
    getDescanso: vi.fn(),
    getPendiente: vi.fn(() => Promise.resolve(pendiente)),
  },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getById: vi.fn(() => Promise.resolve({ id: 'sub1', name: 'Materia', type: 'Estudio' })), getAll: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: vi.fn(() => Promise.resolve([{ id: 'top1', name: 'Tema' }])) },
}))
vi.mock('../../notes/services/notesService', () => ({ notesService: { create: (...a: unknown[]) => crearNota(...a) } }))
vi.mock('../../study/services/studyService', () => ({ studyService: { getHardStart: vi.fn(() => Promise.resolve([])) } }))

const CLAVE = 'chunker_pomodoro'

function guardarPausado(sessionId: string) {
  const estado: PomodoroState = {
    sessionId, subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
    focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
    phase: 'pausado', phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false, focoAcumuladoSec: 8,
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

beforeEach(() => {
  localStorage.clear()
  closeWithoutNote.mockClear()
  complete.mockClear()
  crearNota.mockClear()
})

describe('StudyPage — resolver un pendiente limpia el estado guardado (D20)', () => {
  it('"Cerrar sin nota" borra el estado en pausa de esa sesión y ya no muestra la pausa', async () => {
    guardarPausado('s1')
    await renderizar()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Cerrar sin nota/ }))

    expect(closeWithoutNote).toHaveBeenCalledWith('s1')
    expect(await screen.findByText(/Nueva sesión de estudio/i)).toBeInTheDocument()
    expect(localStorage.getItem(CLAVE)).toBeNull()
    expect(screen.queryByText(/El reloj está detenido/)).toBeNull()
  })

  it('"Crear la nota" (guardar la nota) borra el estado en pausa de esa sesión', async () => {
    guardarPausado('s1')
    await renderizar()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Crear la nota/ }))
    await screen.findByPlaceholderText(/Una idea por nota/)
    const [titulo, cuerpo] = screen.getAllByRole('textbox')
    await user.type(titulo, '[TEST] Nota')
    await user.type(cuerpo, 'cuerpo de la nota')
    await user.click(screen.getByRole('button', { name: /Guardar nota y descansar/ }))

    expect(complete).toHaveBeenCalledWith('s1', {})
    expect(await screen.findByText(/Nueva sesión de estudio/i)).toBeInTheDocument()
    expect(localStorage.getItem(CLAVE)).toBeNull()
  })

  it('si el estado guardado es de OTRA sesión, no se borra', async () => {
    guardarPausado('otra-sesion')
    await renderizar()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: /Cerrar sin nota/ }))
    await screen.findByText(/El reloj está detenido|Nueva sesión de estudio/i)

    expect(JSON.parse(localStorage.getItem(CLAVE)!).sessionId).toBe('otra-sesion')
  })
})
