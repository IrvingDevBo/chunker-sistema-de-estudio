// quitar-fricciones-diarias (spec study-phases, "El tamaño de ronda elegido se recuerda"):
// se propone el último tamaño elegido en el navegador; sin dato (o inválido) son 15;
// los temas NO se recuerdan.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.resolve(null)),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() =>
      Promise.resolve([
        { topicId: 't1', topicName: 'Árboles AVL', subjectId: 's1', subjectName: '[TEST] Algoritmos', difficulty: 3, notes: 1, cards: 20 },
      ]),
    ),
  },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

const CLAVE = 'chunker_tamano_ronda'

beforeEach(() => localStorage.clear())

async function montar() {
  const { RoundsPage } = await import('./RoundsPage')
  const ui = (
    <MemoryRouter>
      <RoundsPage />
    </MemoryRouter>
  )
  const r = render(ui)
  await screen.findByText(/Árboles AVL/)
  return { ...r, ui }
}

const selectorTamano = () => screen.getByLabelText(/Tamaño/)

describe('RoundsPage — tamaño de ronda recordado', () => {
  it('tras elegir 10 y volver a montar, el tamaño propuesto es 10 y ningún tema viene marcado', async () => {
    const user = userEvent.setup()
    const { unmount, ui } = await montar()
    await user.click(screen.getByText(/Árboles AVL/)) // el tema se elige, no se recuerda
    await user.selectOptions(selectorTamano(), '10')
    unmount()

    render(ui)
    await screen.findByText(/Árboles AVL/)
    expect(selectorTamano()).toHaveValue('10')
    expect(screen.getAllByRole('checkbox').filter((c) => (c as HTMLInputElement).checked)).toHaveLength(0)
  })

  it('sin nada guardado propone 15', async () => {
    await montar()
    expect(selectorTamano()).toHaveValue('15')
  })

  it('con un valor guardado inválido propone 15', async () => {
    localStorage.setItem(CLAVE, '7')
    await montar()
    expect(selectorTamano()).toHaveValue('15')
  })
})
