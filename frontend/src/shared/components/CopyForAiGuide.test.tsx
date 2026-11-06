// Change flujos-diarios-completos, tarea 8.3 (spec ai-tutor-review, "Guía después de copiar para la IA", D12): tras
// copiar para la IA se ve "Copiado ✓", los 4 pasos en orden, el área propia de cada pantalla (children) y un
// desplegable cerrado con el texto exacto que se copió. Si la copia falla, no aparecen los pasos.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const copiar = vi.fn((_t: string) => Promise.resolve(true))
vi.mock('../utils/clipboard', () => ({ copiarAlPortapapeles: (t: string) => copiar(t) }))

const TEXTO = 'PROMPT PARA LA IA\nlinea 2'

async function montar(props: Partial<{ buildText: () => string | Promise<string> }> = {}) {
  const { CopyForAiGuide } = await import('./CopyForAiGuide')
  render(
    <CopyForAiGuide buildText={props.buildText ?? (() => TEXTO)} buttonLabel="Revisar con IA (3)">
      <p>Área para pegar el resultado</p>
    </CopyForAiGuide>,
  )
  return userEvent.setup()
}

beforeEach(() => {
  copiar.mockReset().mockResolvedValue(true)
})

describe('CopyForAiGuide (D12)', () => {
  it('antes de copiar solo está el botón: sin pasos ni "Copiado"', async () => {
    await montar()
    expect(screen.getByRole('button', { name: 'Revisar con IA (3)' })).toBeInTheDocument()
    expect(screen.queryByText(/Copiado/)).toBeNull()
    expect(screen.queryByText(/Abre claude.ai/)).toBeNull()
  })

  it('tras copiar muestra "Copiado ✓" y los 4 pasos literales en orden', async () => {
    const user = await montar()
    await user.click(screen.getByRole('button', { name: 'Revisar con IA (3)' }))

    expect(await screen.findByText('Copiado ✓')).toBeInTheDocument()
    expect(copiar).toHaveBeenCalledWith(TEXTO)
    const pasos = within(screen.getByRole('list')).getAllByRole('listitem').map((li) => li.textContent)
    expect(pasos).toEqual([
      'Abre claude.ai y pega el texto (Ctrl+V).',
      'Estudia con Claude las tarjetas y escribe tú las respuestas; Claude las verifica.',
      'Al final, Claude te arma el bloque de tarjetas. Cópialo.',
      'Pégalo aquí abajo y revisa la vista previa antes de guardar.',
    ])
  })

  it('muestra el área propia de la pantalla (children)', async () => {
    const user = await montar()
    await user.click(screen.getByRole('button', { name: 'Revisar con IA (3)' }))

    expect(await screen.findByText('Área para pegar el resultado')).toBeInTheDocument()
  })

  it('el desplegable "Ver lo que se copió" está cerrado y trae el texto exacto', async () => {
    const user = await montar()
    await user.click(screen.getByRole('button', { name: 'Revisar con IA (3)' }))

    const resumen = await screen.findByText(`Ver lo que se copió (${TEXTO.length} caracteres)`)
    const detalle = resumen.closest('details') as HTMLDetailsElement
    expect(detalle.open).toBe(false)
    expect(detalle.querySelector('pre')?.textContent).toBe(TEXTO)
  })

  it('si la copia falla no aparecen los pasos y se avisa', async () => {
    copiar.mockResolvedValue(false)
    const user = await montar()
    await user.click(screen.getByRole('button', { name: 'Revisar con IA (3)' }))

    expect(await screen.findByText('No se pudo copiar al portapapeles.')).toBeInTheDocument()
    expect(screen.queryByText('Copiado ✓')).toBeNull()
    expect(screen.queryByText(/Abre claude.ai/)).toBeNull()
  })

  it('si armar el texto falla, no copia y muestra el error', async () => {
    const user = await montar({ buildText: () => Promise.reject(new Error('sin red')) })
    await user.click(screen.getByRole('button', { name: 'Revisar con IA (3)' }))

    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(copiar).not.toHaveBeenCalled()
    expect(screen.queryByText(/Abre claude.ai/)).toBeNull()
  })
})
