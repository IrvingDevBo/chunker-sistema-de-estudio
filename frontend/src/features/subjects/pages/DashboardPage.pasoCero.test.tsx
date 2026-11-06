// Change flujos-diarios-completos, tarea 4.7 (spec pomodoro, D8): si al abrir el tablero hay un ciclo guardado en
// el descanso cuyo descanso ya venció, se completa en el servidor sin pedir nada y se avisa. Si el descanso sigue
// corriendo no se toca; si el servidor responde 409 se descarta el estado guardado sin mostrar error.
import { render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const complete = vi.fn()

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'test@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, create: vi.fn(), remove: vi.fn() }),
}))
vi.mock('../../plans/services/plansService', () => ({
  plansService: { getToday: vi.fn().mockResolvedValue(null), getByDate: vi.fn().mockResolvedValue(null) },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn().mockRejectedValue(new Error('x')) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn().mockRejectedValue(new Error('x')) } }))
vi.mock('../../cards/services/cardsService', () => ({ cardsService: { getDueCount: vi.fn().mockResolvedValue(0) } }))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getNotasSinTarjetas: vi.fn().mockResolvedValue({ total: 0, notes: [] }),
    getTarjetasReportadas: vi.fn().mockResolvedValue([]),
  },
}))
vi.mock('../../pomodoro/services/pomodoroService', () => ({
  pomodoroService: { getPendiente: vi.fn().mockResolvedValue(null), complete: (...a: unknown[]) => complete(...a) },
}))

const CLAVE = 'chunker_pomodoro'

function guardar(overrides: Record<string, unknown>) {
  localStorage.setItem(CLAVE, JSON.stringify({
    sessionId: 's1', subjectId: 'm', subjectName: 'M', topicId: 't', topicName: 'Chunking', focusMin: 25,
    notesMin: 5, offScreenMin: 3, sound: false, mode: 'Temporizador', phase: 'sinPantalla',
    phaseStartMs: Date.now() - 4 * 60_000, completed: 0, notesSaved: 1, isWork: false, ...overrides,
  }))
}

async function renderTablero() {
  const { DashboardPage } = await import('./DashboardPage')
  render(<MemoryRouter><DashboardPage /></MemoryRouter>)
}

beforeEach(() => {
  localStorage.clear()
  complete.mockReset().mockResolvedValue({})
})

describe('DashboardPage — paso 0: descanso vencido (D8)', () => {
  it('con el descanso vencido completa el ciclo una vez, lo deja terminado y avisa', async () => {
    guardar({})
    await renderTablero()

    expect(await screen.findByText('Tu bloque de Chunking se guardó como completo.')).toBeInTheDocument()
    expect(complete).toHaveBeenCalledTimes(1)
    const guardado = JSON.parse(localStorage.getItem(CLAVE)!)
    expect(guardado.phase).toBe('terminado')
    expect(guardado.completed).toBe(1)
  })

  it('con el descanso todavía corriendo no llama a complete', async () => {
    guardar({ phaseStartMs: Date.now() - 60_000 })
    await renderTablero()

    await screen.findByText('¿Listo para estudiar?')
    expect(complete).not.toHaveBeenCalled()
    expect(JSON.parse(localStorage.getItem(CLAVE)!).phase).toBe('sinPantalla')
  })

  it('si complete responde 409 borra el estado guardado y no muestra error', async () => {
    guardar({})
    complete.mockRejectedValue({ response: { status: 409 } })
    await renderTablero()

    await waitFor(() => expect(localStorage.getItem(CLAVE)).toBeNull())
    expect(screen.queryByText(/se guardó como completo/)).not.toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('un ciclo en otra fase no se toca', async () => {
    guardar({ phase: 'foco' })
    await renderTablero()

    await screen.findByText('¿Listo para estudiar?')
    expect(complete).not.toHaveBeenCalled()
  })
})
