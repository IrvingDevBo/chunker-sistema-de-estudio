// Spec note-library (change polish-header-and-vocabulary, tarea 6.1): invitación a recordar y volver a ocultar.
// QUÉ cubre: microtexto "Intenta recordarla primero" junto a "Mostrar respuesta" y botón "Ocultar".
// POR QUÉ: recuperar antes de ver es recuerdo activo (LHTL); poder reocultar permite reintentar.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { Card } from '../types'

const tarjeta = (id: string, n: number): Card => ({
  id, noteId: 'n1', question: `Pregunta ${n}`, answer: `Respuesta secreta ${n}`, marker: 'aaaa0000',
  interval: 1, easeFactor: 2.5, repetitions: 0, nextReview: '2099-01-01T00:00:00Z',
  lastResult: null, metaphor: null, approvedAt: '2026-01-01T00:00:00Z',
})

vi.mock('../services/cardsService', () => ({
  cardsService: { getByNote: vi.fn(() => Promise.resolve([tarjeta('c1', 1), tarjeta('c2', 2)])) },
}))

async function renderEditor() {
  const { CardsEditor } = await import('./CardsEditor')
  render(<CardsEditor noteId="n1" onTotalCambio={() => {}} hideAnswersByDefault />)
  await screen.findByText('Pregunta 1')
}

describe('CardsEditor: recordar primero y reocultar', () => {
  it('junto a "Mostrar respuesta" se lee "Intenta recordarla primero"', async () => {
    await renderEditor()
    expect(screen.getAllByText('Intenta recordarla primero')).toHaveLength(2)
  })

  it('una respuesta revelada se puede volver a ocultar y reaparece "Mostrar respuesta"', async () => {
    const user = userEvent.setup()
    await renderEditor()
    await user.click(screen.getAllByRole('button', { name: /Mostrar respuesta/ })[0])
    expect(screen.getByText('Respuesta secreta 1')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Ocultar' }))

    expect(screen.queryByText('Respuesta secreta 1')).toBeNull()
    expect(screen.getAllByRole('button', { name: /Mostrar respuesta/ })).toHaveLength(2)
  })
})
