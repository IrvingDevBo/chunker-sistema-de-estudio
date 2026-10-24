// Pasada independiente del tester (modo B, confirmacion-feedback-y-pausa-pomodoro):
// de los 9 call-sites de ConfirmDialog, "Eliminar tarjeta" (CardsEditor) no tenía
// ningún test propio de su flujo de confirmación específico (solo el genérico de
// ConfirmDialog.test.tsx). Cubre: abrir el modal al pulsar "×", cancelar NO borra,
// confirmar SÍ borra y baja el contador.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Card } from '../types'

const tarjeta: Card = {
  id: 'c1', noteId: 'n1', question: '¿Pregunta?', answer: 'Respuesta', marker: 'aaaa0000',
  interval: 1, easeFactor: 2.5, repetitions: 0, nextReview: '2099-01-01T00:00:00Z',
  lastResult: null, metaphor: null, approvedAt: '2026-01-01T00:00:00Z',
}

const removeMock = vi.fn((_id: string) => Promise.resolve())

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getByNote: vi.fn(() => Promise.resolve([tarjeta])),
    remove: (id: string) => removeMock(id),
  },
}))

beforeEach(() => {
  removeMock.mockClear()
})

describe('CardsEditor — eliminar tarjeta (ConfirmDialog)', () => {
  it('cancelar el modal NO borra la tarjeta', async () => {
    const { CardsEditor } = await import('./CardsEditor')
    const onTotalCambio = vi.fn()
    const user = userEvent.setup()
    render(<CardsEditor noteId="n1" onTotalCambio={onTotalCambio} />)

    await user.click(await screen.findByTitle('Eliminar tarjeta'))
    expect(screen.getByText(/¿Eliminar esta tarjeta\?/)).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Conservarla' }))

    expect(removeMock).not.toHaveBeenCalled()
    expect(screen.getByText('¿Pregunta?')).toBeInTheDocument()
  })

  it('confirmar borra la tarjeta y actualiza el contador', async () => {
    const { CardsEditor } = await import('./CardsEditor')
    const onTotalCambio = vi.fn()
    const user = userEvent.setup()
    render(<CardsEditor noteId="n1" onTotalCambio={onTotalCambio} />)

    await user.click(await screen.findByTitle('Eliminar tarjeta'))
    await user.click(screen.getByRole('button', { name: 'Borrar tarjeta' }))

    expect(removeMock).toHaveBeenCalledWith('c1')
    expect(onTotalCambio).toHaveBeenCalledWith(0)
  })
})
