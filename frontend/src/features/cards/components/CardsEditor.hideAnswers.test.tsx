// Spec note-library (change polish-ui-and-ux, tarea 5.5): respuestas ocultas por defecto en la Biblioteca.
// QUÉ cubre: con hideAnswersByDefault la tarjeta muestra la pregunta y no la respuesta; revelar una no
// revela las demás; editar muestra la respuesta; sin la prop (vista de autoría) las respuestas se ven.
// POR QUÉ: releer pregunta y respuesta juntas es relectura pasiva (ilusión de competencia, LHTL).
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
  cardsService: {
    getByNote: vi.fn(() => Promise.resolve([tarjeta('c1', 1), tarjeta('c2', 2)])),
  },
}))

async function renderEditor(hide?: boolean) {
  const { CardsEditor } = await import('./CardsEditor')
  render(<CardsEditor noteId="n1" onTotalCambio={() => {}} hideAnswersByDefault={hide} />)
  await screen.findByText('Pregunta 1')
}

describe('CardsEditor: respuestas ocultas por defecto', () => {
  it('con hideAnswersByDefault muestra la pregunta y no la respuesta', async () => {
    await renderEditor(true)
    expect(screen.getByText('Pregunta 2')).toBeInTheDocument()
    expect(screen.queryByText('Respuesta secreta 1')).toBeNull()
    expect(screen.queryByText('Respuesta secreta 2')).toBeNull()
  })

  it('revelar una respuesta no revela las demás', async () => {
    const user = userEvent.setup()
    await renderEditor(true)

    await user.click(screen.getAllByRole('button', { name: /Mostrar respuesta/ })[0])

    expect(screen.getByText('Respuesta secreta 1')).toBeInTheDocument()
    expect(screen.queryByText('Respuesta secreta 2')).toBeNull()
  })

  it('editar una tarjeta muestra su respuesta para poder modificarla', async () => {
    const user = userEvent.setup()
    await renderEditor(true)

    await user.click(screen.getAllByTitle('Editar tarjeta')[0])

    expect(screen.getByDisplayValue('Respuesta secreta 1')).toBeInTheDocument()
  })

  it('sin la prop (vista de autoría tras el pomodoro) las respuestas siguen visibles', async () => {
    await renderEditor()
    expect(screen.getByText('Respuesta secreta 1')).toBeInTheDocument()
    expect(screen.getByText('Respuesta secreta 2')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Mostrar respuesta/ })).toBeNull()
  })
})
