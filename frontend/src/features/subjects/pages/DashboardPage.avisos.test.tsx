// Change flujos-diarios-completos, tarea 4.5 (spec subject-study-ui, "Avisos del tablero"): debajo de la acción
// principal, como máximo 3 avisos con su número y su enlace: tarjetas reportadas, notas sin tarjetas y, desde las
// 20:00 y sin plan para mañana, "Planificar mañana". Un aviso sin nada que contar no se muestra.
import { render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

const getReportadas = vi.fn()
const getNotas = vi.fn()
const getByDate = vi.fn()

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'test@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, create: vi.fn(), remove: vi.fn() }),
}))
vi.mock('../../plans/services/plansService', () => ({
  plansService: {
    getToday: vi.fn().mockResolvedValue(null),
    getByDate: (...a: unknown[]) => getByDate(...a),
  },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn().mockRejectedValue(new Error('x')) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn().mockRejectedValue(new Error('x')) } }))
vi.mock('../../pomodoro/services/pomodoroService', () => ({ pomodoroService: { getPendiente: vi.fn().mockResolvedValue(null) } }))
vi.mock('../../cards/services/cardsService', () => ({ cardsService: { getDueCount: vi.fn().mockResolvedValue(0) } }))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getNotasSinTarjetas: (...a: unknown[]) => getNotas(...a),
    getTarjetasReportadas: (...a: unknown[]) => getReportadas(...a),
  },
}))

const nota = { id: 'n1', title: '[TEST] Nota', subjectName: 'M', topicName: 'T', topicId: 't1', subjectId: 's1', daysSinceCreation: 3 }
const reportada = (id: string) => ({ cardId: id, question: 'q', noteId: 'n', topicName: 'T', subjectName: 'M', subjectId: 's', topicId: 't', questionProblem: true, metaphorProblem: false, remarks: [], lastFlaggedAt: '2026-11-01T00:00:00Z' })

function aLas(hora: number) {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 10, 6, hora, 0, 0))
}

async function renderTablero() {
  const { DashboardPage } = await import('./DashboardPage')
  render(<MemoryRouter><DashboardPage /></MemoryRouter>)
}

beforeEach(() => {
  getReportadas.mockReset().mockResolvedValue([])
  getNotas.mockReset().mockResolvedValue({ total: 0, notes: [] })
  getByDate.mockReset().mockResolvedValue(null)
})
afterEach(() => vi.useRealTimers())

describe('DashboardPage — avisos (D1)', () => {
  it('con 2 reportadas y 1 nota sin tarjetas muestra esos dos avisos con su número', async () => {
    aLas(10)
    getReportadas.mockResolvedValue([reportada('a'), reportada('b')])
    getNotas.mockResolvedValue({ total: 1, notes: [nota] })
    await renderTablero()

    const avisos = await screen.findByRole('region', { name: 'Avisos' })
    const rep = within(avisos).getByRole('link', { name: /Tarjetas reportadas/ })
    expect(rep).toHaveTextContent('2')
    expect(rep).toHaveAttribute('href', '/bancos')
    const notas = within(avisos).getByRole('link', { name: /Notas sin tarjetas/ })
    expect(notas).toHaveTextContent('1')
  })

  it('a las 21:00, sin plan para mañana, aparece "Planificar mañana"', async () => {
    aLas(21)
    await renderTablero()

    const avisos = await screen.findByRole('region', { name: 'Avisos' })
    expect(within(avisos).getByRole('link', { name: /Planificar mañana/ })).toHaveAttribute('href', '/planificar')
    expect(getByDate).toHaveBeenCalledWith('2026-11-07')
  })

  it('a las 10:00 no aparece "Planificar mañana" ni se consulta el plan de mañana', async () => {
    aLas(10)
    getReportadas.mockResolvedValue([reportada('a')])
    await renderTablero()

    const avisos = await screen.findByRole('region', { name: 'Avisos' })
    expect(within(avisos).queryByRole('link', { name: /Planificar mañana/ })).not.toBeInTheDocument()
    expect(getByDate).not.toHaveBeenCalled()
  })

  it('a las 21:00 con plan para mañana ya hecho no se avisa', async () => {
    aLas(21)
    getByDate.mockResolvedValue({ id: 'p', date: '2026-11-07', items: [{ id: 'i' }] })
    await renderTablero()

    await waitFor(() => expect(getByDate).toHaveBeenCalled())
    expect(screen.queryByRole('region', { name: 'Avisos' })).not.toBeInTheDocument()
  })

  it('nunca hay más de 3 avisos', async () => {
    aLas(22)
    getReportadas.mockResolvedValue([reportada('a'), reportada('b')])
    getNotas.mockResolvedValue({ total: 4, notes: [nota] })
    await renderTablero()

    const avisos = await screen.findByRole('region', { name: 'Avisos' })
    await waitFor(() => expect(within(avisos).getAllByRole('link').length).toBe(3))
    expect(within(avisos).getAllByRole('link').length).toBeLessThanOrEqual(3)
  })

  it('el tablero ya no ofrece Intercalar', async () => {
    aLas(10)
    await renderTablero()
    await screen.findByText('¿Listo para estudiar?')
    expect(screen.queryByRole('link', { name: /Intercalar/ })).not.toBeInTheDocument()
  })
})
