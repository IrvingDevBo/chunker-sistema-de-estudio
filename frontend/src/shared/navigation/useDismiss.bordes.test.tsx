// Casos borde de useDismiss (pasada independiente del tester, modo B).
// QUÉ: listeners con open=false, limpieza al desmontar, anidación y foco cuando el opener desaparece.
// POR QUÉ: un listener global que sobrevive al menú cerrado o al desmontaje es una fuga silenciosa
// que cierra o roba foco en otras pantallas.
import { useRef, useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { useDismiss } from './useDismiss'

function Simple({ open, onClose }: { open: boolean; onClose: () => void }) {
  const ref = useRef<HTMLDivElement>(null)
  useDismiss(ref, open, onClose)
  return (
    <div>
      <div ref={ref}>
        <span><b data-testid="profundo">dentro</b></span>
      </div>
      <button type="button">fuera</button>
    </div>
  )
}

describe('useDismiss — casos borde', () => {
  it('con open=false ni Escape ni clic fuera llaman a onClose', async () => {
    const onClose = vi.fn()
    render(<Simple open={false} onClose={onClose} />)
    await userEvent.keyboard('{Escape}')
    await userEvent.click(screen.getByRole('button', { name: 'fuera' }))
    expect(onClose).not.toHaveBeenCalled()
  })

  it('al desmontar quita los listeners: Escape y pointerdown posteriores no llaman a onClose', async () => {
    const onClose = vi.fn()
    const { unmount } = render(<Simple open onClose={onClose} />)
    unmount()
    await userEvent.keyboard('{Escape}')
    document.body.dispatchEvent(new MouseEvent('pointerdown', { bubbles: true }))
    expect(onClose).not.toHaveBeenCalled()
  })

  it('al pasar de open a closed quita los listeners (no queda ninguno colgado)', async () => {
    const onClose = vi.fn()
    const { rerender } = render(<Simple open onClose={onClose} />)
    rerender(<Simple open={false} onClose={onClose} />)
    await userEvent.keyboard('{Escape}')
    expect(onClose).not.toHaveBeenCalled()
  })

  it('un clic en un descendiente profundo del contenedor no cierra', async () => {
    const onClose = vi.fn()
    render(<Simple open onClose={onClose} />)
    await userEvent.click(screen.getByTestId('profundo'))
    expect(onClose).not.toHaveBeenCalled()
  })

  it('un clic fuera cierra una vez; un Escape, una vez más', async () => {
    const onClose = vi.fn()
    render(<Simple open onClose={onClose} />)
    await userEvent.click(screen.getByRole('button', { name: 'fuera' }))
    expect(onClose).toHaveBeenCalledTimes(1)
    await userEvent.keyboard('{Escape}')
    expect(onClose).toHaveBeenCalledTimes(2)
  })

  it('otras teclas no cierran', async () => {
    const onClose = vi.fn()
    render(<Simple open onClose={onClose} />)
    await userEvent.keyboard('a{Enter}{Tab}')
    expect(onClose).not.toHaveBeenCalled()
  })

  it('si el elemento enfocado al abrir ya no existe, Escape cierra sin lanzar', async () => {
    function Efimero() {
      const [open, setOpen] = useState(false)
      const [hayBoton, setHayBoton] = useState(true)
      const ref = useRef<HTMLDivElement>(null)
      useDismiss(ref, open, () => setOpen(false))
      return (
        <div ref={ref}>
          {hayBoton && (
            <button type="button" onClick={() => { setOpen(true); setHayBoton(false) }}>abrir-y-desaparecer</button>
          )}
          {open && <p>abierto</p>}
        </div>
      )
    }
    render(<Efimero />)
    await userEvent.click(screen.getByRole('button'))
    expect(screen.getByText('abierto')).toBeInTheDocument()
    await userEvent.keyboard('{Escape}')
    expect(screen.queryByText('abierto')).not.toBeInTheDocument()
  })

  it('dos useDismiss anidados: un solo Escape cierra ambos (comportamiento real documentado)', async () => {
    // Es el caso de "Más" dentro de la hamburguesa: ambos listeners escuchan el mismo keydown.
    function Anidado() {
      const [a, setA] = useState(true)
      const [b, setB] = useState(true)
      const refA = useRef<HTMLDivElement>(null)
      const refB = useRef<HTMLDivElement>(null)
      useDismiss(refA, a, () => setA(false))
      useDismiss(refB, b, () => setB(false))
      return (
        <div ref={refA}>
          <div ref={refB}>
            {a && <p>externo</p>}
            {b && <p>interno</p>}
          </div>
        </div>
      )
    }
    render(<Anidado />)
    await userEvent.keyboard('{Escape}')
    expect(screen.queryByText('externo')).not.toBeInTheDocument()
    expect(screen.queryByText('interno')).not.toBeInTheDocument()
  })
})
