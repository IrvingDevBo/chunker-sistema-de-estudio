// Change otra-ronda-sin-repetir (spec practice-card-selection): al cerrar una práctica por temas, la
// pantalla final ofrece "Otra ronda · N sin ver" (secundaria). La cadena vive solo en el estado de la
// página: excluye todas las tarjetas ya vistas, avisa cuando la ronda es corta y termina con
// "Ya recorriste todas las tarjetas de estos temas".
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RoundDetail, RoundItem, RoundMode } from '../types'

const item = (n: number, over: Partial<RoundItem> = {}): RoundItem => ({
  answerId: `a${n}`, order: n, cardId: `c${n}`, question: `¿Pregunta ${n}?`, answer: `Respuesta ${n}`,
  topicName: 'Álgebra', subjectName: 'Materia', subjectColor: null, myAnswer: 'algo', result: 'Saque',
  metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null, ...over,
} as RoundItem)

/** Ronda cerrada con las tarjetas c{desde}..c{desde+cantidad-1}. */
const rondaCerrada = (id: string, desde: number, cantidad: number, mode: RoundMode = 'PorTema'): RoundDetail => ({
  id, date: '2026-01-01', mode, createdAt: '2026-01-01', closedAt: '2026-01-01T10:00:00Z',
  topics: ['Álgebra'], topicIds: ['t1'],
  items: Array.from({ length: cantidad }, (_, i) => item(desde + i)),
})

let detalle: RoundDetail
let totalTarjetas = 30
const create = vi.fn()
const close = vi.fn()
const saveAnswer = vi.fn()

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([{
      id: 'r1', date: '2026-01-01', mode: 'PorTema', closedAt: '2026-01-01T10:00:00Z', topics: ['Álgebra'], total: 15, answered: 15,
    }])),
    getOpen: vi.fn(() => Promise.resolve(null)),
    get: vi.fn(() => Promise.resolve(detalle)),
    create: (...a: unknown[]) => create(...a),
    close: (...a: unknown[]) => close(...a),
    saveAnswer: (...a: unknown[]) => saveAnswer(...a),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() => Promise.resolve([
      { topicId: 't1', topicName: 'Álgebra', subjectId: 's1', subjectName: 'Materia', difficulty: null, notes: 3, cards: totalTarjetas, cardsInPractice: totalTarjetas },
    ])),
  },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))
vi.mock('../../pomodoro/services/pomodoroService', () => ({ pomodoroService: { getPendiente: vi.fn(() => Promise.resolve(null)) } }))
vi.mock('../../cards/services/cardsService', () => ({ cardsService: { getDueCount: vi.fn(() => Promise.resolve(0)) } }))
vi.mock('../../subjects/services/subjectsService', () => ({ subjectsService: { getAll: vi.fn(() => Promise.resolve([])) } }))
vi.mock('../../plans/services/plansService', () => ({ plansService: { getToday: vi.fn(() => Promise.resolve(null)) } }))

beforeEach(() => {
  create.mockReset()
  close.mockReset()
  saveAnswer.mockReset()
  totalTarjetas = 30
  localStorage.clear()
  detalle = rondaCerrada('r1', 1, 15)
})

/** Abre la ronda cerrada r1 desde el historial y devuelve su pantalla final. */
async function abrirFinal() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
  await userEvent.click(await screen.findByRole('button', { name: /PorTema/ }))
  return await screen.findByRole('region', { name: /Pantalla final de la ronda/i })
}

/** Una ronda recién creada y abierta, con una sola tarjeta pendiente: se cierra con "Terminar y cerrar ahora". */
const abierta = (id: string, desde: number, cantidad: number): RoundDetail => ({
  ...rondaCerrada(id, desde, cantidad), closedAt: null,
  items: Array.from({ length: cantidad }, (_, i) => item(desde + i, { myAnswer: null, result: null })),
})

async function cerrarRondaActiva(cerrada: RoundDetail) {
  close.mockResolvedValue(cerrada)
  await userEvent.click(await screen.findByRole('button', { name: /Terminar y cerrar ahora/ }))
  return await screen.findByRole('region', { name: /Pantalla final de la ronda/i })
}

describe('RoundsPage — "Otra ronda" sin repetir tarjetas', () => {
  it('con 15 vistas de 30, ofrece "Otra ronda · 15 sin ver" y crea la ronda excluyendo las vistas', async () => {
    const final = await abrirFinal()
    create.mockResolvedValue(abierta('r2', 16, 15))

    await userEvent.click(within(final).getByRole('button', { name: 'Otra ronda · 15 sin ver' }))

    expect(create).toHaveBeenCalledWith({
      topicIds: ['t1'], turbo: false, size: 15,
      excludeCardIds: Array.from({ length: 15 }, (_, i) => `c${i + 1}`),
    })
    expect(await screen.findByText(/¿Pregunta 16\?/)).toBeInTheDocument()
  })

  it('en la tercera ronda excluye las tarjetas de la primera y de la segunda', async () => {
    totalTarjetas = 45
    const final = await abrirFinal()
    create.mockResolvedValueOnce(abierta('r2', 16, 15))
    await userEvent.click(within(final).getByRole('button', { name: /Otra ronda/ }))
    const final2 = await cerrarRondaActiva(rondaCerrada('r2', 16, 15))

    create.mockResolvedValueOnce(abierta('r3', 31, 15))
    await userEvent.click(within(final2).getByRole('button', { name: /Otra ronda/ }))

    const ultima = create.mock.calls.at(-1)![0] as { excludeCardIds: string[] }
    expect(ultima.excludeCardIds).toEqual(Array.from({ length: 30 }, (_, i) => `c${i + 1}`))
  })

  it('no aparece en una ronda Turbo', async () => {
    detalle = rondaCerrada('r1', 1, 15, 'Turbo')
    const final = await abrirFinal()

    expect(within(final).queryByRole('button', { name: /Otra ronda/ })).toBeNull()
  })

  it('no aparece en una ronda armada eligiendo tarjetas (Selección sin cadena)', async () => {
    detalle = rondaCerrada('r1', 1, 15, 'Seleccion')
    const final = await abrirFinal()

    expect(within(final).queryByRole('button', { name: /Otra ronda/ })).toBeNull()
  })

  it('la cadena no sobrevive a la visita: volver a la configuración la descarta', async () => {
    const final = await abrirFinal()
    create.mockResolvedValueOnce(abierta('r2', 16, 15))
    await userEvent.click(within(final).getByRole('button', { name: /Otra ronda/ }))
    await cerrarRondaActiva(rondaCerrada('r2', 16, 15))
    await userEvent.click(screen.getByRole('button', { name: /Volver a rondas/ }))

    // Los temas no vienen preseleccionados y la ronda se arma como siempre (sin exclusión).
    expect(screen.getByRole('checkbox', { name: /Álgebra/ })).not.toBeChecked()
    await userEvent.click(screen.getByRole('checkbox', { name: /Álgebra/ }))
    create.mockResolvedValueOnce(abierta('r9', 1, 15))
    await userEvent.click(screen.getByRole('button', { name: /Empezar ronda/ }))

    expect(create).toHaveBeenLastCalledWith({ topicIds: ['t1'], turbo: false, size: 15 })
  })
})

describe('RoundsPage — ronda corta y fin de la cadena', () => {
  it('con 5 sin ver y tamaño 15, la ronda nueva avisa "Quedan 5 sin ver"', async () => {
    totalTarjetas = 20
    const final = await abrirFinal()
    create.mockResolvedValue(abierta('r2', 16, 5))

    await userEvent.click(within(final).getByRole('button', { name: 'Otra ronda · 5 sin ver' }))

    expect(await screen.findByText(/Quedan 5 sin ver/)).toBeInTheDocument()
  })

  it('al cerrar la ronda que agotó la cadena, no hay "Otra ronda" y se ve "Ya recorriste todas…"', async () => {
    totalTarjetas = 20
    const final = await abrirFinal()
    create.mockResolvedValue(abierta('r2', 16, 5))
    await userEvent.click(within(final).getByRole('button', { name: /Otra ronda/ }))

    const final2 = await cerrarRondaActiva(rondaCerrada('r2', 16, 5))

    expect(within(final2).queryByRole('button', { name: /Otra ronda/ })).toBeNull()
    expect(within(final2).getByText(/Ya recorriste todas las tarjetas de estos temas/)).toBeInTheDocument()
  })

  it('si create responde 409, muestra el estado final en lugar de un error', async () => {
    const final = await abrirFinal()
    create.mockRejectedValue({ isAxiosError: true, response: { status: 409, data: { mensaje: 'Ya recorriste todas las tarjetas de estos temas.' } } })

    await userEvent.click(within(final).getByRole('button', { name: /Otra ronda/ }))

    const region = await screen.findByRole('region', { name: /Pantalla final de la ronda/i })
    expect(within(region).queryByRole('button', { name: /Otra ronda/ })).toBeNull()
    expect(within(region).getByText(/Ya recorriste todas las tarjetas de estos temas/)).toBeInTheDocument()
    expect(screen.queryByText(/No se pudo conectar/)).toBeNull()
  })
})
