// Spec ui-language (change polish-header-and-vocabulary, tarea 5.2): "Pendientes", no "cabos sueltos".
// QUÉ cubre: la lista de cosas por hacer de un tema, vacía.
// POR QUÉ: un concepto, un nombre; el modelo de datos ya se llama ActionItem/pendientes.
import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { ActionItemTask } from './ActionItemTask'

vi.mock('../services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]) },
}))

describe('ActionItemTask: vocabulario', () => {
  it('muestra "Pendientes de este tema" y "sin pendientes abiertos", sin "cabos sueltos"', async () => {
    const { container } = render(<ActionItemTask topicId="t1" />)
    expect(await screen.findByText(/sin pendientes abiertos/)).toBeInTheDocument()
    expect(screen.getByText(/Pendientes de este tema/)).toBeInTheDocument()
    expect(container.textContent).not.toMatch(/cabos? sueltos?/i)
  })
})
