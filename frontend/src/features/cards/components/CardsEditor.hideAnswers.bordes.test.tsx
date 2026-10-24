// Casos borde de CardsEditor con hideAnswersByDefault (change polish-ui-and-ux, tarea 5.6):
// revelar, editar, cancelar la edición, guardar y borrar sin que se filtren respuestas ajenas.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Card } from '../types'

const tarjeta = (id: string, n: number, metaphor: string | null = null): Card => ({
  id, noteId: 'n1', question: `Pregunta ${n}`, answer: `Respuesta secreta ${n}`, marker: 'aaaa0000',
  interval: 1, easeFactor: 2.5, repetitions: 0, nextReview: '2099-01-01T00:00:00Z',
  lastResult: null, metaphor, approvedAt: '2026-01-01T00:00:00Z',
})

const update = vi.fn()
const remove = vi.fn()

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getByNote: vi.fn(() =>
      Promise.resolve([tarjeta('c1', 1, '[TEST] metáfora uno'), tarjeta('c2', 2), tarjeta('c3', 3)])),
    update: (...a: unknown[]) => update(...a),
    remove: (...a: unknown[]) => remove(...a),
  },
}))

beforeEach(() => {
  update.mockReset()
  remove.mockReset()
})

async function renderEditor() {
  const { CardsEditor } = await import('./CardsEditor')
  render(<CardsEditor noteId="n1" onTotalCambio={() => {}} hideAnswersByDefault />)
  await screen.findByText('Pregunta 1')
}

describe('CardsEditor hideAnswersByDefault: bordes', () => {
  it('oculta también la metáfora mientras la respuesta está oculta', async () => {
    const user = userEvent.setup()
    await renderEditor()
    expect(screen.queryByText(/metáfora uno/)).toBeNull()
    await user.click(screen.getAllByRole('button', { name: /Mostrar respuesta/ })[0])
    expect(screen.getByText(/metáfora uno/)).toBeInTheDocument()
  })

  it('cancelar la edición deja la tarjeta visible y sin tocar las demás', async () => {
    const user = userEvent.setup()
    await renderEditor()

    await user.click(screen.getAllByTitle('Editar tarjeta')[1])
    expect(screen.getByDisplayValue('Respuesta secreta 2')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Cancelar' }))

    expect(screen.getByText('Respuesta secreta 2')).toBeInTheDocument()
    expect(screen.queryByText('Respuesta secreta 1')).toBeNull()
    expect(screen.queryByText('Respuesta secreta 3')).toBeNull()
  })

  it('guardar una edición no vuelve a ocultar la respuesta de esa tarjeta', async () => {
    const user = userEvent.setup()
    update.mockResolvedValue({ ...tarjeta('c2', 2), answer: 'Respuesta corregida' })
    await renderEditor()

    await user.click(screen.getAllByTitle('Editar tarjeta')[1])
    await user.click(screen.getByRole('button', { name: /Guardar/ }))

    expect(await screen.findByText('Respuesta corregida')).toBeInTheDocument()
    expect(screen.queryByText('Respuesta secreta 3')).toBeNull()
  })

  it('revelar la misma tarjeta dos veces no oculta ni rompe nada (idempotente)', async () => {
    const user = userEvent.setup()
    await renderEditor()
    await user.click(screen.getAllByRole('button', { name: /Mostrar respuesta/ })[0])
    // Ya no existe el botón de esa tarjeta: quedan 2 botones de las otras.
    expect(screen.getAllByRole('button', { name: /Mostrar respuesta/ })).toHaveLength(2)
    expect(screen.getByText('Respuesta secreta 1')).toBeInTheDocument()
  })

  it('borrar una tarjeta revelada no revela las restantes', async () => {
    const user = userEvent.setup()
    remove.mockResolvedValue(undefined)
    await renderEditor()
    await user.click(screen.getAllByRole('button', { name: /Mostrar respuesta/ })[0])

    await user.click(screen.getAllByTitle('Eliminar tarjeta')[0])
    await user.click(await screen.findByRole('button', { name: 'Borrar tarjeta' }))

    expect(remove).toHaveBeenCalledWith('c1')
    expect(screen.queryByText('Pregunta 1')).toBeNull()
    expect(screen.queryByText('Respuesta secreta 2')).toBeNull()
    expect(screen.queryByText('Respuesta secreta 3')).toBeNull()
    expect(screen.getAllByRole('button', { name: /Mostrar respuesta/ })).toHaveLength(2)
  })

  it('un fallo al borrar deja todo como estaba, con las respuestas ocultas', async () => {
    const user = userEvent.setup()
    remove.mockRejectedValue(new Error('falló'))
    await renderEditor()

    await user.click(screen.getAllByTitle('Eliminar tarjeta')[0])
    await user.click(await screen.findByRole('button', { name: 'Borrar tarjeta' }))

    expect(screen.getByText('Pregunta 1')).toBeInTheDocument()
    expect(screen.queryByText('Respuesta secreta 1')).toBeNull()
  })
})
