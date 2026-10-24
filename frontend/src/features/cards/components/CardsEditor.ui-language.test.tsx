// Spec ui-language, "Restricciones de formato explicadas": el campo de pregunta explica
// POR QUÉ no se usa `::` (separa pregunta y respuesta al importar), no solo muestra el símbolo.
import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/cardsService', () => ({
  cardsService: { getByNote: vi.fn(() => Promise.resolve([])) },
}))

describe('CardsEditor — indicación del campo de pregunta (ui-language)', () => {
  it('explica que :: no se usa porque separa pregunta y respuesta al importar', async () => {
    const { CardsEditor } = await import('./CardsEditor')
    render(<CardsEditor noteId="n1" onTotalCambio={() => {}} />)

    expect(await screen.findByPlaceholderText(/::.*separa.*pregunta y respuesta.*importar/i)).toBeInTheDocument()
  })
})
