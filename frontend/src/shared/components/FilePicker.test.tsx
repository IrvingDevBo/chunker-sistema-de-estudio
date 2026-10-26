// Tests en ROJO antes del código (unify-design-system-across-app, grupo 3; spec visual-theme
// "El selector de archivos usa un control propio"). Cubren los dos escenarios de la spec.
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { FilePicker } from './FilePicker'

function elegir(input: HTMLElement, archivos: File[]) {
  fireEvent.change(input, { target: { files: archivos } })
}

describe('FilePicker', () => {
  it('antes de elegir: botón de la app "Elegir archivo…" y "Ningún archivo seleccionado", no el control nativo', () => {
    render(<FilePicker accept=".md" onFiles={vi.fn()} />)

    expect(screen.getByRole('button', { name: /Elegir archivo…/ })).toHaveClass('secundario')
    expect(screen.getByText('Ningún archivo seleccionado')).toBeInTheDocument()
  })

  it('el input nativo queda oculto y el botón lo dispara', () => {
    const { container } = render(<FilePicker accept=".md" onFiles={vi.fn()} />)
    const input = container.querySelector('input[type="file"]')!
    const clic = vi.spyOn(input as HTMLInputElement, 'click')

    expect(input).toHaveAttribute('hidden')
    screen.getByRole('button', { name: /Elegir archivo…/ }).click()
    expect(clic).toHaveBeenCalledTimes(1)
  })

  it('después de elegir uno: muestra el nombre del archivo y entrega {name, content}', async () => {
    const onFiles = vi.fn()
    const { container } = render(<FilePicker accept=".md" onFiles={onFiles} />)

    elegir(container.querySelector('input[type="file"]')!, [new File(['# Hola'], 'tema.md', { type: 'text/markdown' })])

    expect(await screen.findByText('tema.md')).toBeInTheDocument()
    await waitFor(() => expect(onFiles).toHaveBeenCalledWith([{ name: 'tema.md', content: '# Hola' }]))
  })

  it('con varios archivos (multiple): muestra "N archivos" y entrega todos', async () => {
    const onFiles = vi.fn()
    const { container } = render(<FilePicker accept=".md" multiple onFiles={onFiles} />)

    elegir(container.querySelector('input[type="file"]')!, [
      new File(['a'], 'a.md'),
      new File(['b'], 'b.md'),
    ])

    expect(await screen.findByText('2 archivos')).toBeInTheDocument()
    await waitFor(() =>
      expect(onFiles).toHaveBeenCalledWith([
        { name: 'a.md', content: 'a' },
        { name: 'b.md', content: 'b' },
      ]),
    )
    expect(screen.getByRole('button', { name: /Elegir archivos…/ })).toBeInTheDocument()
  })
})
