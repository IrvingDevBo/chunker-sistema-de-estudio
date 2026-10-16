// Pasada independiente (modo B): NoteStages (pipeline por nota), sin barra ni %.
import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { NoteStages } from './NoteStages'

describe('NoteStages', () => {
  it('nota sin tarjetas: la etapa de tarjetas queda pendiente (marca ○), las otras hechas', () => {
    render(<NoteStages note={{ cards: 0 }} />)
    const items = screen.getAllByRole('listitem')
    expect(items).toHaveLength(3)
    expect(items[0]).toHaveTextContent('✓ estudiada')
    expect(items[1]).toHaveTextContent('✓ nota')
    expect(items[2]).toHaveTextContent('○ tarjetas pendientes')
    expect(items[2]).toHaveClass('etapa-pendiente')
  })

  it('nota con tarjetas: todo hecho y sin barra de progreso ni porcentaje', () => {
    const { container } = render(<NoteStages note={{ cards: 2 }} />)
    expect(screen.getAllByRole('listitem').every((li) => li.className === 'etapa-hecha')).toBe(true)
    expect(container.querySelector('progress, [role="progressbar"]')).toBeNull()
    expect(container).not.toHaveTextContent('%')
  })
})
