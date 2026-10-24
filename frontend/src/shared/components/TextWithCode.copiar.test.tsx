import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { TextWithCode } from './TextWithCode'

/**
 * Botón "Copiar" en cada bloque de código (note-rich-content, tareas 4.1 y 4.2).
 *
 * CONCEPTO: el usuario copia código de la nota para pegarlo en otra herramienta
 * (sobre todo Mermaid, que se dibuja fuera de Chunker). Por eso el botón copia
 * SOLO el contenido del bloque, nunca los delimitadores ``` ni la etiqueta.
 */
describe('TextWithCode — botón Copiar en cada bloque de código', () => {
  // POR QUÉ mockear: jsdom no tiene portapapeles real; sin el mock no podemos
  // comprobar qué texto llega al sistema.
  let writeText: ReturnType<typeof vi.fn>

  beforeEach(() => {
    writeText = vi.fn(() => Promise.resolve())
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText },
      configurable: true,
    })
  })

  afterEach(() => {
    // Limpiar el mock para no contaminar otros tests del mismo proceso.
    delete (navigator as { clipboard?: unknown }).clipboard
  })

  const texto = [
    'Prosa antes del código.',
    '```python',
    'print("hola")',
    '```',
    '```mermaid',
    'A-->B',
    '```',
  ].join('\n')

  it('el texto copiado conserva <= tal como se escribió (sin fusionarlo en ≤)', () => {
    render(<TextWithCode texto={['```js', 'while (lo <= hi) {}', '```'].join('\n')} />)
    fireEvent.click(screen.getByRole('button', { name: 'Copiar' }))
    expect(writeText).toHaveBeenCalledWith('while (lo <= hi) {}')
    expect(writeText.mock.calls[0][0]).not.toContain('≤')
  })

  it('cada bloque de código muestra un botón "Copiar" dentro de su pre', () => {
    render(<TextWithCode texto={texto} />)

    const botones = screen.getAllByRole('button', { name: 'Copiar' })
    expect(botones).toHaveLength(2)
    botones.forEach((b) => expect(b.closest('pre.bloque-codigo')).not.toBeNull())
  })

  it('al pulsar Copiar se copia solo el contenido del bloque, sin ``` ni la etiqueta de lenguaje', () => {
    render(<TextWithCode texto={texto} />)

    const [botonPython, botonMermaid] = screen.getAllByRole('button', { name: 'Copiar' })
    fireEvent.click(botonPython)
    expect(writeText).toHaveBeenLastCalledWith('print("hola")')

    fireEvent.click(botonMermaid)
    expect(writeText).toHaveBeenLastCalledWith('A-->B')
  })

  it('tras copiar, el botón muestra "Copiado"', async () => {
    render(<TextWithCode texto={texto} />)

    fireEvent.click(screen.getAllByRole('button', { name: 'Copiar' })[0])
    expect(await screen.findByRole('button', { name: 'Copiado' })).toBeInTheDocument()
  })
})
