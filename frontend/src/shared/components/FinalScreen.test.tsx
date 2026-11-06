// Change flujos-diarios-completos, tarea 5.1 (spec guided-closure, D7): pantalla final común. Muestra título,
// resumen, contenido propio, UNA sola acción con estilo principal, las secundarias debajo y "Volver al tablero"
// siempre al final.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { FinalScreen } from './FinalScreen'

function renderFinal(ui: React.ReactElement) {
  render(<MemoryRouter>{ui}</MemoryRouter>)
}

describe('FinalScreen (D7)', () => {
  it('muestra título, resumen y el contenido propio entre el resumen y las acciones', () => {
    renderFinal(
      <FinalScreen title="Cola completada" summary="Repasaste 12 tarjetas" primary={{ label: 'Ir a Practicar', to: '/practicar' }}>
        <p>Contenido propio</p>
      </FinalScreen>,
    )
    expect(screen.getByRole('heading', { name: 'Cola completada' })).toBeInTheDocument()
    expect(screen.getByText('Repasaste 12 tarjetas')).toBeInTheDocument()
    expect(screen.getByText('Contenido propio')).toBeInTheDocument()
  })

  it('tiene una sola acción principal; las secundarias van debajo y "Volver al tablero" es la última', () => {
    renderFinal(
      <FinalScreen
        title="T" summary="S"
        primary={{ label: 'Revisar con IA (4)', onClick: vi.fn() }}
        secondary={[{ label: 'Practicar de nuevo', onClick: vi.fn() }, { label: 'Repasar todo', to: '/repaso-espaciado' }]}
      />,
    )
    const acciones = Array.from(document.querySelectorAll('button, a')).map((e) => e.textContent)
    expect(acciones).toEqual(['Revisar con IA (4)', 'Practicar de nuevo', 'Repasar todo', 'Volver al tablero'])

    const principal = screen.getByText('Revisar con IA (4)')
    expect(principal).not.toHaveClass('secundario')
    for (const t of ['Practicar de nuevo', 'Repasar todo', 'Volver al tablero']) {
      expect(screen.getByText(t)).toHaveClass('secundario')
    }
    expect(screen.getByRole('link', { name: 'Volver al tablero' })).toHaveAttribute('href', '/')
  })

  it('una acción con onClick es un botón y la llama; una con "to" es un enlace', async () => {
    const onClick = vi.fn()
    renderFinal(<FinalScreen title="T" summary="S" primary={{ label: 'Hacer', onClick }} secondary={[{ label: 'Ir', to: '/x' }]} />)
    await userEvent.click(screen.getByRole('button', { name: 'Hacer' }))
    expect(onClick).toHaveBeenCalledTimes(1)
    expect(screen.getByRole('link', { name: 'Ir' })).toHaveAttribute('href', '/x')
  })

  it('una acción pequeña lleva la clase pequeno', () => {
    renderFinal(<FinalScreen title="T" summary="S" primary={{ label: 'P', to: '/p' }} secondary={[{ label: 'Chica', to: '/c', small: true }]} />)
    expect(screen.getByText('Chica')).toHaveClass('pequeno')
  })
})
