/// <reference types="node" />
// Señal de enfoque (change polish-ui-and-ux, delta visual-theme): estática y sin
// apariencia de control accionable.
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { FocusSignal } from './FocusSignal'

const css = readFileSync(resolve(__dirname, '../../index.css'), 'utf-8')

// Cuerpo de la regla `.focus-signal { ... }` (jsdom no carga index.css, así que se
// verifica la intención sobre el CSS fuente, como lightModeTint.test.ts).
function focusSignalRule(): string {
  const match = css.match(/\.focus-signal\s*\{([^}]*)\}/)
  if (!match) throw new Error('No se encontró la regla .focus-signal')
  return match[1]
}

describe('FocusSignal', () => {
  it('conserva el texto y el objetivo, y no es un control interactivo', () => {
    render(<FocusSignal />)
    const signal = screen.getByText(/Recupera de memoria/)
    expect(signal.querySelector('svg.icon')).not.toBeNull()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
    expect(signal.closest('button, a')).toBeNull()
  })

  it('no se presenta como bloque relleno ni responde al puntero como un botón', () => {
    const rule = focusSignalRule()
    expect(rule).not.toMatch(/background\s*:\s*var\(--accent-fill\)/)
    expect(rule).not.toMatch(/cursor\s*:\s*pointer/)
    expect(css).not.toMatch(/\.focus-signal:hover/)
  })

  it('es estática: sin animación ni transición', () => {
    expect(focusSignalRule()).not.toMatch(/animation|transition/)
  })
})
