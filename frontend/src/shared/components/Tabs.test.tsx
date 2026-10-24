// Tests en ROJO antes del código (polish-header-and-vocabulary, tarea 4.3, D14).
// Cubren el escenario "Materias y Proyectos como pestañas" de specs/subject-study-ui/spec.md.
//
// QUÉ: el patrón WAI-ARIA de pestañas (roles, roving tabindex y teclado).
// POR QUÉ: una pestaña no es un botón con aria-pressed; el lector de pantalla debe anunciar
// "pestaña seleccionada" y el teclado debe entrar solo a la activa (Tab) y moverse con flechas.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { Tabs } from './Tabs'
import { panelId, tabId } from './tabIds'

const TABS = [
  { id: 'a', label: 'Materias', count: 2 },
  { id: 'b', label: 'Proyectos', count: 1 },
  { id: 'c', label: 'Otros' },
]

// Contenedor con estado, como lo usa quien consume Tabs (el panel lo pinta el consumidor).
function Harness({ onSelect = () => {} }: { onSelect?: (id: string) => void }) {
  const [sel, setSel] = useState('a')
  return (
    <>
      <Tabs
        label="Ver lista"
        idPrefix="t"
        tabs={TABS}
        selectedId={sel}
        onSelect={(id) => {
          setSel(id)
          onSelect(id)
        }}
      />
      <section role="tabpanel" id={panelId('t')} aria-labelledby={tabId('t', sel)}>
        contenido {sel}
      </section>
    </>
  )
}

describe('Tabs — roles y atributos ARIA', () => {
  it('expone un tablist con aria-label y una pestaña por elemento', () => {
    render(<Harness />)
    expect(screen.getByRole('tablist', { name: 'Ver lista' })).toBeInTheDocument()
    expect(screen.getAllByRole('tab')).toHaveLength(3)
  })

  it('solo la pestaña activa está seleccionada y cada una apunta al panel con aria-controls', () => {
    render(<Harness />)
    const [a, b] = screen.getAllByRole('tab')
    expect(a).toHaveAttribute('aria-selected', 'true')
    expect(b).toHaveAttribute('aria-selected', 'false')
    expect(a).toHaveAttribute('aria-controls', panelId('t'))
    expect(b).toHaveAttribute('aria-controls', panelId('t'))
  })

  it('el panel se nombra por la pestaña activa (aria-labelledby)', () => {
    render(<Harness />)
    expect(screen.getByRole('tabpanel', { name: /Materias/ })).toBeInTheDocument()
  })

  it('muestra el conteo junto a la etiqueta cuando existe', () => {
    render(<Harness />)
    expect(screen.getByRole('tab', { name: /Materias.*2/ })).toBeInTheDocument()
    expect(screen.getByRole('tab', { name: 'Otros' })).toBeInTheDocument()
  })
})

describe('Tabs — roving tabindex', () => {
  it('solo la pestaña activa es tabulable (tabIndex 0); las demás -1', () => {
    render(<Harness />)
    const tabs = screen.getAllByRole('tab')
    expect(tabs.map((t) => t.getAttribute('tabindex'))).toEqual(['0', '-1', '-1'])
  })

  it('Tab desde fuera entra a la pestaña activa y salta las demás', async () => {
    const user = userEvent.setup()
    render(
      <>
        <button type="button">antes</button>
        <Harness />
      </>,
    )
    await user.click(screen.getByRole('button', { name: 'antes' }))
    await user.tab()
    expect(screen.getByRole('tab', { name: /Materias/ })).toHaveFocus()
  })
})

describe('Tabs — teclado', () => {
  it('flecha derecha mueve foco y selecciona (activación automática)', async () => {
    const onSelect = vi.fn()
    const user = userEvent.setup()
    render(<Harness onSelect={onSelect} />)
    screen.getByRole('tab', { name: /Materias/ }).focus()
    await user.keyboard('{ArrowRight}')
    const b = screen.getByRole('tab', { name: /Proyectos/ })
    expect(b).toHaveFocus()
    expect(b).toHaveAttribute('aria-selected', 'true')
    expect(b).toHaveAttribute('tabindex', '0')
    expect(onSelect).toHaveBeenCalledWith('b')
  })

  it('flecha derecha en la última da la vuelta a la primera; izquierda en la primera va a la última', async () => {
    const user = userEvent.setup()
    render(<Harness />)
    screen.getByRole('tab', { name: /Materias/ }).focus()
    await user.keyboard('{ArrowLeft}')
    expect(screen.getByRole('tab', { name: 'Otros' })).toHaveFocus()
    await user.keyboard('{ArrowRight}')
    expect(screen.getByRole('tab', { name: /Materias/ })).toHaveFocus()
  })

  it('End va a la última y Home a la primera', async () => {
    const user = userEvent.setup()
    render(<Harness />)
    screen.getByRole('tab', { name: /Materias/ }).focus()
    await user.keyboard('{End}')
    expect(screen.getByRole('tab', { name: 'Otros' })).toHaveAttribute('aria-selected', 'true')
    await user.keyboard('{Home}')
    expect(screen.getByRole('tab', { name: /Materias/ })).toHaveAttribute('aria-selected', 'true')
  })

  it('clic selecciona la pestaña', async () => {
    const user = userEvent.setup()
    render(<Harness />)
    await user.click(screen.getByRole('tab', { name: /Proyectos/ }))
    expect(screen.getByRole('tab', { name: /Proyectos/ })).toHaveAttribute('aria-selected', 'true')
  })
})
