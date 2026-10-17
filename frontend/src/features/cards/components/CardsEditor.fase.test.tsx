// 7.5 (change separar-practica-y-repaso-espaciado): en la lista de tarjetas de una
// nota, cada tarjeta APROBADA muestra su próximo repaso; las que están EN PRÁCTICA
// se indican como tales, sin fecha.
import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import type { Card } from '../types'

const aprobada: Card = {
  id: 'c1', noteId: 'n1', question: '¿Aprobada?', answer: 'sí', marker: 'aaaa0000',
  interval: 6, easeFactor: 2.5, repetitions: 2, nextReview: '2099-01-01T00:00:00Z',
  lastResult: 'bien', metaphor: null, approvedAt: '2026-01-01T00:00:00Z',
}
const enPractica: Card = {
  id: 'c2', noteId: 'n1', question: '¿En práctica?', answer: 'sí', marker: 'bbbb0000',
  interval: 0, easeFactor: 2.5, repetitions: 0, nextReview: '2020-01-01T00:00:00Z',
  lastResult: null, metaphor: null, approvedAt: null,
}

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getByNote: vi.fn(() => Promise.resolve([aprobada, enPractica])),
  },
}))

describe('CardsEditor — estado de repaso por tarjeta (7.5)', () => {
  it('marca la tarjeta en práctica como tal (sin fecha) y la aprobada con su próximo repaso', async () => {
    const { CardsEditor } = await import('./CardsEditor')
    render(<CardsEditor noteId="n1" onTotalCambio={() => {}} />)

    expect(await screen.findByText(/en práctica \(sin aprobar\)/i)).toBeInTheDocument()
    // La aprobada muestra su próximo repaso (fecha futura, no "en práctica").
    expect(screen.getByText(/próximo:/i)).toBeInTheDocument()
  })
})
