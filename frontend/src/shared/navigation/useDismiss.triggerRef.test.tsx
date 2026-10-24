// F6 (change study-core-ai-tutor-loop-and-pause, tarea 2.5; spec app-navigation, "Escape cuando el
// clic no dio foco al botón"). QUÉ: en Safari un clic NO da foco al botón, así que al abrir el menú
// el elemento activo es el body y el foco no vuelve al botón al cerrar con Escape. useDismiss recibe
// el botón que abrió por `triggerRef` y lo enfoca al cerrar con Escape.
// Se simula el clic con fireEvent (no mueve el foco), igual que en Safari.
import { act, fireEvent, render, screen } from '@testing-library/react'
import { useRef, useState } from 'react'
import { describe, expect, it } from 'vitest'
import { useDismiss } from './useDismiss'

function Menu() {
  const [abierto, setAbierto] = useState(false)
  const menuRef = useRef<HTMLDivElement>(null)
  const botonRef = useRef<HTMLButtonElement>(null)
  useDismiss(menuRef, abierto, () => setAbierto(false), { triggerRef: botonRef })
  return (
    <div>
      <button ref={botonRef} onClick={() => setAbierto(true)}>Más</button>
      {abierto && (
        <div ref={menuRef}>
          <button>Opción</button>
        </div>
      )}
    </div>
  )
}

describe('useDismiss: el foco vuelve al botón que abrió aunque el clic no le dio foco', () => {
  it('abrir sin foco en el botón y cerrar con Escape devuelve el foco a "Más"', async () => {
    render(<Menu />)
    const mas = screen.getByRole('button', { name: 'Más' })

    fireEvent.click(mas) // como Safari: el clic no mueve el foco
    expect(screen.getByRole('button', { name: 'Opción' })).toBeInTheDocument()
    expect(document.activeElement).toBe(document.body)

    await act(async () => { fireEvent.keyDown(document, { key: 'Escape' }) })

    expect(screen.queryByRole('button', { name: 'Opción' })).toBeNull()
    expect(document.activeElement).toBe(mas)
  })
})
