// Change flujos-diarios-completos, tarea 4.1/4.2 (D6): el repaso lanzado desde el tablero lleva `?limit=20` y
// ReviewPage se lo pasa a cardsService.getDue; sin `limit` en la URL no cambia nada.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const getDue = vi.fn((..._a: unknown[]) => Promise.resolve([]))

vi.mock('../services/cardsService', () => ({
  cardsService: { getDue: (...a: unknown[]) => getDue(...a), getDeliberate: vi.fn(() => Promise.resolve([])), getNext: vi.fn(() => Promise.resolve(null)) },
}))

async function renderEn(url: string) {
  const { ReviewPage } = await import('./ReviewPage')
  render(<MemoryRouter initialEntries={[url]}><ReviewPage /></MemoryRouter>)
  await screen.findByText(/Nada que repasar/)
}

beforeEach(() => getDue.mockClear())

describe('ReviewPage — tope de la cola (D6)', () => {
  it('con ?limit=20 se lo pasa a getDue', async () => {
    await renderEn('/repaso-espaciado?limit=20')
    expect(getDue).toHaveBeenCalledWith(undefined, undefined, undefined, 20)
  })

  it('sin limit llama a getDue como antes', async () => {
    await renderEn('/repaso-espaciado')
    expect(getDue).toHaveBeenCalledWith(undefined)
  })

  it('un limit inválido se ignora', async () => {
    await renderEn('/repaso-espaciado?limit=abc')
    expect(getDue).toHaveBeenCalledWith(undefined)
  })
})
