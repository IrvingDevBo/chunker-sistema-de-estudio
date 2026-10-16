// Test del conteo por tema reutilizable (8.3/8.4).
import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { TopicClosureCount } from './TopicClosureCount'

describe('TopicClosureCount', () => {
  it('muestra "N notas · M sin cerrar" sin barra ni porcentaje', () => {
    render(<TopicClosureCount notes={[{ cards: 0 }, { cards: 1 }]} />)
    expect(screen.getByText('2 notas · 1 sin cerrar')).toBeInTheDocument()
    expect(screen.queryByRole('progressbar')).toBeNull()
  })
  it('no renderiza nada si el tema no tiene notas', () => {
    const { container } = render(<TopicClosureCount notes={[]} />)
    expect(container).toBeEmptyDOMElement()
  })
})
