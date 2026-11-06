// quitar-fricciones-diarias (spec practice-card-selection, "Practicar de nuevo tras actualizar"):
// al cerrar una práctica, "Practicar de nuevo" es acción del cierre (una sola vez), haya
// importado mejoras o no, con el aviso "mejor tras un descanso o mañana" que no bloquea.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RoundDetail } from '../types'

const rondaCerrada: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'Intercalada', createdAt: '2026-01-01', closedAt: '2026-01-01T10:00:00Z',
  topics: ['Álgebra'], topicIds: ['t1'],
  items: [{
    answerId: 'a1', order: 1, cardId: 'c1', question: '¿Qué es una ronda?', answer: 'Un simulacro',
    topicName: 'Álgebra', subjectName: 'Materia', subjectColor: null, myAnswer: 'algo', result: null,
    metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
  }],
}
const rondaNueva: RoundDetail = { ...rondaCerrada, id: 'r2', closedAt: null, items: [{ ...rondaCerrada.items[0], myAnswer: null }] }

const repeat = vi.fn()
vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([{
      id: 'r1', date: '2026-01-01', mode: 'Intercalada', closedAt: '2026-01-01T10:00:00Z',
      topics: ['Álgebra'], total: 1, answered: 1,
    }])),
    getOpen: vi.fn(() => Promise.resolve(null)),
    get: vi.fn(() => Promise.resolve(rondaCerrada)),
    repeat: (...a: unknown[]) => repeat(...a),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))
vi.mock('../../import/components/CardUpdateImport', () => ({ CardUpdateImport: () => null }))

beforeEach(() => repeat.mockReset())

async function abrirDetalleCerrado() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
  await userEvent.click(await screen.findByRole('button', { name: /Intercalada/ }))
  return await screen.findByRole('region', { name: /Pantalla final de la ronda/i })
}

describe('RoundsPage — "Practicar de nuevo" en el cierre', () => {
  it('sin importar mejoras, el cierre ofrece "Practicar de nuevo" una sola vez, con el aviso', async () => {
    const cierre = await abrirDetalleCerrado()

    expect(screen.getAllByRole('button', { name: 'Practicar de nuevo' })).toHaveLength(1)
    expect(within(cierre).getByRole('button', { name: 'Practicar de nuevo' })).toBeEnabled()
    expect(within(cierre).getByText(/mejor tras un descanso o mañana/i)).toBeInTheDocument()
  })

  it('al pulsarlo llama a repeat con la ronda y abre la ronda nueva', async () => {
    repeat.mockResolvedValue(rondaNueva)
    const cierre = await abrirDetalleCerrado()

    await userEvent.click(within(cierre).getByRole('button', { name: 'Practicar de nuevo' }))

    expect(repeat).toHaveBeenCalledWith('r1')
    expect(await screen.findByText(/¿Qué es una ronda\?/)).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: /Pantalla final de la ronda/i })).toBeNull()
  })
})
