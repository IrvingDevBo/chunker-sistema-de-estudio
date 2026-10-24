// Casos borde de Tabs (pasada independiente del tester, modo B; change polish-header-and-vocabulary, D14).
//
// QUÉ: flechas en los extremos, una sola pestaña y un selectedId que no existe.
// POR QUÉ: el roving tabindex falla en silencio si ninguna pestaña queda con tabIndex 0
// (el teclado no podría entrar al grupo) o si dos lo tienen (Tab se detiene dos veces).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { Tabs } from './Tabs'

const TRES = [
  { id: 'a', label: 'Uno' },
  { id: 'b', label: 'Dos' },
  { id: 'c', label: 'Tres' },
]

function Harness({ inicial = 'a' }: { inicial?: string }) {
  const [sel, setSel] = useState(inicial)
  return <Tabs label="grupo" idPrefix="x" tabs={TRES} selectedId={sel} onSelect={setSel} />
}

const tabIndexes = () => screen.getAllByRole('tab').map((t) => t.getAttribute('tabindex'))

describe('Tabs — casos borde', () => {
  it('ArrowRight en la última da la vuelta a la primera y deja un solo tabIndex 0', async () => {
    const user = userEvent.setup()
    render(<Harness inicial="c" />)
    screen.getByRole('tab', { name: 'Tres' }).focus()
    await user.keyboard('{ArrowRight}')
    expect(screen.getByRole('tab', { name: 'Uno' })).toHaveFocus()
    expect(tabIndexes()).toEqual(['0', '-1', '-1'])
  })

  it('ArrowLeft en la primera va a la última y deja un solo tabIndex 0', async () => {
    const user = userEvent.setup()
    render(<Harness />)
    screen.getByRole('tab', { name: 'Uno' }).focus()
    await user.keyboard('{ArrowLeft}')
    expect(screen.getByRole('tab', { name: 'Tres' })).toHaveFocus()
    expect(tabIndexes()).toEqual(['-1', '-1', '0'])
  })

  it('Home estando ya en la primera y End estando ya en la última no rompen nada', async () => {
    const user = userEvent.setup()
    render(<Harness />)
    screen.getByRole('tab', { name: 'Uno' }).focus()
    await user.keyboard('{Home}')
    expect(screen.getByRole('tab', { name: 'Uno' })).toHaveFocus()
    await user.keyboard('{End}{End}')
    expect(screen.getByRole('tab', { name: 'Tres' })).toHaveFocus()
    expect(tabIndexes()).toEqual(['-1', '-1', '0'])
  })

  it('con una sola pestaña, flechas/Home/End la mantienen seleccionada y con foco', async () => {
    const user = userEvent.setup()
    const onSelect = vi.fn()
    render(<Tabs label="g" idPrefix="x" tabs={[TRES[0]]} selectedId="a" onSelect={onSelect} />)
    screen.getByRole('tab').focus()
    await user.keyboard('{ArrowRight}{ArrowLeft}{Home}{End}')
    expect(screen.getByRole('tab')).toHaveFocus()
    expect(screen.getByRole('tab')).toHaveAttribute('tabindex', '0')
    expect(onSelect.mock.calls.every(([id]) => id === 'a')).toBe(true)
  })

  it('una tecla ajena (letra, ArrowUp) no selecciona nada', async () => {
    const user = userEvent.setup()
    const onSelect = vi.fn()
    render(<Tabs label="g" idPrefix="x" tabs={TRES} selectedId="a" onSelect={onSelect} />)
    screen.getByRole('tab', { name: 'Uno' }).focus()
    await user.keyboard('x{ArrowUp}{ArrowDown}')
    expect(onSelect).not.toHaveBeenCalled()
  })

  it('selectedId inexistente: ninguna pestaña seleccionada y nunca dos con tabIndex 0', () => {
    render(<Harness inicial="zzz" />)
    expect(screen.getAllByRole('tab').filter((t) => t.getAttribute('aria-selected') === 'true')).toHaveLength(0)
    expect(tabIndexes().filter((i) => i === '0').length).toBeLessThanOrEqual(1)
  })

  // Con selectedId inexistente la primera pestaña es la tabulable, para que Tab pueda entrar al grupo.
  it('selectedId inexistente: el teclado debería poder entrar al grupo (alguna pestaña con tabIndex 0)', () => {
    render(<Harness inicial="zzz" />)
    expect(tabIndexes()).toContain('0')
  })

  it('selectedId inexistente: ArrowRight parte de la primera y va a la segunda', async () => {
    const user = userEvent.setup()
    render(<Harness inicial="zzz" />)
    screen.getByRole('tab', { name: 'Uno' }).focus()
    await user.keyboard('{ArrowRight}')
    expect(screen.getByRole('tab', { name: 'Dos' })).toHaveFocus()
  })

  it('selectedId inexistente: ArrowLeft parte de la primera y va a la última', async () => {
    const user = userEvent.setup()
    render(<Harness inicial="zzz" />)
    screen.getByRole('tab', { name: 'Uno' }).focus()
    await user.keyboard('{ArrowLeft}')
    expect(screen.getByRole('tab', { name: 'Tres' })).toHaveFocus()
  })
})
