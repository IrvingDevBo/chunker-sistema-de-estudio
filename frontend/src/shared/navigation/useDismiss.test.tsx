// Hook useDismiss (spec app-navigation: "Los menús de la barra se cierran sin elegir").
// Por qué un componente de prueba: el hook necesita un ref real y un botón que abra.
import { useRef, useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { useDismiss } from './useDismiss'

function Harness() {
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  useDismiss(ref, open, () => setOpen(false))
  return (
    <div>
      <div ref={ref}>
        <button type="button" onClick={() => setOpen((o) => !o)}>Abrir</button>
        {open && <p>Contenido</p>}
      </div>
      <button type="button">Afuera</button>
    </div>
  )
}

describe('useDismiss', () => {
  it('cierra con Escape y devuelve el foco al botón que abrió', async () => {
    render(<Harness />)
    await userEvent.click(screen.getByRole('button', { name: 'Abrir' }))
    expect(screen.getByText('Contenido')).toBeInTheDocument()
    // El foco se mueve a otro lado mientras está abierto: debe volver al abrir-botón.
    screen.getByRole('button', { name: 'Afuera' }).focus()
    await userEvent.keyboard('{Escape}')
    expect(screen.queryByText('Contenido')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Abrir' })).toHaveFocus()
  })

  it('cierra con pointerdown fuera del contenedor', async () => {
    render(<Harness />)
    await userEvent.click(screen.getByRole('button', { name: 'Abrir' }))
    await userEvent.click(screen.getByRole('button', { name: 'Afuera' }))
    expect(screen.queryByText('Contenido')).not.toBeInTheDocument()
  })

  it('no cierra con pointerdown dentro del contenedor', async () => {
    render(<Harness />)
    await userEvent.click(screen.getByRole('button', { name: 'Abrir' }))
    await userEvent.click(screen.getByText('Contenido'))
    expect(screen.getByText('Contenido')).toBeInTheDocument()
  })

  it('no hace nada si está cerrado (Escape no mueve el foco)', async () => {
    render(<Harness />)
    screen.getByRole('button', { name: 'Afuera' }).focus()
    await userEvent.keyboard('{Escape}')
    expect(screen.getByRole('button', { name: 'Afuera' })).toHaveFocus()
  })
})
