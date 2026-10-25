// Tarea 5.4 (spec card-update-import): el componente pega el texto, muestra "N se actualizan, M se
// crean, K sin cambios" y los errores, bloquea "Confirmar" si hay errores, y al confirmar llama a apply.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const preview = vi.fn()
const apply = vi.fn()

vi.mock('../services/cardUpdatesService', () => ({
  cardUpdatesService: {
    preview: (...a: unknown[]) => preview(...a),
    apply: (...a: unknown[]) => apply(...a),
  },
}))

beforeEach(() => {
  preview.mockReset()
  apply.mockReset()
})

async function montar(context = { kind: 'note' as const, noteId: 'n1' }) {
  const { CardUpdateImport } = await import('./CardUpdateImport')
  return render(<CardUpdateImport context={context} />)
}

describe('CardUpdateImport (5.4)', () => {
  it('muestra el resumen de la vista previa', async () => {
    preview.mockResolvedValue({ updates: 2, creates: 1, unchanged: 0, errors: [] })
    const user = userEvent.setup()
    await montar()

    await user.type(screen.getByLabelText('Actualizar preguntas'), 'algo')
    await user.click(screen.getByRole('button', { name: 'Vista previa' }))

    expect(await screen.findByText('2 se actualizan, 1 se crean, 0 sin cambios')).toBeInTheDocument()
  })

  it('con errores bloquea Confirmar y los muestra', async () => {
    preview.mockResolvedValue({
      updates: 0, creates: 0, unchanged: 0,
      errors: ['Tarjeta 1: el marcador ^ffffffff no existe en ninguna tarjeta.'],
    })
    const user = userEvent.setup()
    await montar()

    await user.type(screen.getByLabelText('Actualizar preguntas'), 'algo')
    await user.click(screen.getByRole('button', { name: 'Vista previa' }))

    expect(await screen.findByText(/ffffffff/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Confirmar' })).toBeDisabled()
    expect(apply).not.toHaveBeenCalled()
  })

  it('sin errores, al confirmar llama a apply y avisa al padre', async () => {
    preview.mockResolvedValue({ updates: 1, creates: 0, unchanged: 0, errors: [] })
    apply.mockResolvedValue({ updates: 1, creates: 0, unchanged: 0, errors: [] })
    const onApplied = vi.fn()
    const user = userEvent.setup()
    const { CardUpdateImport } = await import('./CardUpdateImport')
    render(<CardUpdateImport context={{ kind: 'note', noteId: 'n1' }} onApplied={onApplied} />)

    await user.type(screen.getByLabelText('Actualizar preguntas'), '^abc12345\nP\n---\nR')
    await user.click(screen.getByRole('button', { name: 'Vista previa' }))
    await screen.findByText('1 se actualizan, 0 se crean, 0 sin cambios')
    await user.click(screen.getByRole('button', { name: 'Confirmar' }))

    expect(apply).toHaveBeenCalledWith('^abc12345\nP\n---\nR', { kind: 'note', noteId: 'n1' })
    expect(onApplied).toHaveBeenCalled()
  })

  it('Confirmar está deshabilitado hasta tener una vista previa', async () => {
    const user = userEvent.setup()
    await montar()

    await user.type(screen.getByLabelText('Actualizar preguntas'), 'algo')
    expect(screen.getByRole('button', { name: 'Confirmar' })).toBeDisabled()
  })
})
