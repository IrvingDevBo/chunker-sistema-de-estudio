// Spec ui-language (change polish-header-and-vocabulary, tarea 5.3): la cola vacía no dice "vencidas".
// QUÉ cubre: el texto de la cola de repaso sin tarjetas.
// POR QUÉ: una tarjeta cuya fecha llegó es "para repasar hoy", no una deuda.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/cardsService', () => ({
  cardsService: { getDue: () => Promise.resolve([]), getDeliberate: () => Promise.resolve([]), getNext: () => Promise.resolve(null) },
}))

describe('ReviewPage: vocabulario de la cola vacía', () => {
  it('sin agenda explica que las tarjetas se agendan al aprobar un tema (D7)', async () => {
    const { ReviewPage } = await import('./ReviewPage')
    const { container } = render(<MemoryRouter><ReviewPage /></MemoryRouter>)
    expect(await screen.findByText(/se agendan al aprobar un tema/)).toBeInTheDocument()
    expect(container.textContent).not.toMatch(/vencid/i)
  })
})
