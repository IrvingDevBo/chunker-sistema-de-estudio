// Tests de la acción "Exportar al vault" por nota (change add-vault-export, tarea 6.1).
// Verifican que los tres estados que devuelve la API se ven distintos, que el resultado
// (Escrito / SinCambios) y los errores 409/422 se muestran, y que tras exportar se relee la
// lista para refrescar el estado real de la nota (el backend calcula el estado en la lista).
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Note } from '../types'
import { formatDateTime } from '../../../shared/dates/dates'

const exportToVault = vi.fn()
const getByTopic = vi.fn()

vi.mock('../services/notesService', () => ({
  notesService: {
    exportToVault: (...a: unknown[]) => exportToVault(...a),
    getByTopic: (...a: unknown[]) => getByTopic(...a),
  },
}))

const nota: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
  isReference: false, vaultStatus: 'NuncaExportada', vaultExportedAt: null,
}

// Error con la forma que axios entrega al frontend (el backend responde { mensaje }).
function errorHttp(status: number, mensaje: string) {
  return Object.assign(new Error(`HTTP ${status}`), {
    isAxiosError: true,
    response: { status, data: { mensaje } },
  })
}

async function renderBoton(n: Note = nota) {
  const onCambio = vi.fn()
  const { VaultExportButton } = await import('./VaultExportButton')
  render(<VaultExportButton nota={n} onCambio={onCambio} />)
  return { onCambio }
}

beforeEach(() => {
  exportToVault.mockReset()
  getByTopic.mockReset()
  getByTopic.mockResolvedValue([])
})

describe('VaultExportButton: estados (6.1)', () => {
  it('nunca exportada: ofrece el botón "Exportar al vault"', async () => {
    await renderBoton()
    expect(screen.getByRole('button', { name: 'Exportar al vault' })).toBeInTheDocument()
  })

  it('al día: muestra "✓ en el vault" con la fecha y NO ofrece exportar', async () => {
    await renderBoton({ ...nota, vaultStatus: 'AlDia', vaultExportedAt: '2026-10-20T10:00:00Z' })
    expect(screen.getByText(/✓ en el vault/)).toBeInTheDocument()
    expect(screen.getByText(formatDateTime('2026-10-20T10:00:00Z'), { exact: false })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Exportar al vault|Reexportar/ })).toBeNull()
  })

  it('con cambios: ofrece "Reexportar"', async () => {
    await renderBoton({ ...nota, vaultStatus: 'ConCambios', vaultExportedAt: '2026-10-20T10:00:00Z' })
    expect(screen.getByRole('button', { name: 'Reexportar' })).toBeInTheDocument()
  })
})

describe('VaultExportButton: exportar y resultado (6.1)', () => {
  it('exportar muestra "Escrito" y relee la lista para reflejar el estado real', async () => {
    const user = userEvent.setup()
    exportToVault.mockResolvedValue({ resultado: 'Escrito' })
    const alDia: Note = { ...nota, vaultStatus: 'AlDia', vaultExportedAt: '2026-10-21T09:00:00Z' }
    getByTopic.mockResolvedValue([alDia])
    const { onCambio } = await renderBoton()

    await user.click(screen.getByRole('button', { name: 'Exportar al vault' }))

    expect(exportToVault).toHaveBeenCalledWith('n1')
    expect(await screen.findByText(/Exportada al vault/)).toBeInTheDocument()
    await waitFor(() => expect(onCambio).toHaveBeenCalledWith(alDia))
    expect(getByTopic).toHaveBeenCalledWith('t1')
  })

  it('reexportar sin cambios muestra "SinCambios" en lenguaje claro', async () => {
    const user = userEvent.setup()
    exportToVault.mockResolvedValue({ resultado: 'SinCambios' })
    await renderBoton({ ...nota, vaultStatus: 'ConCambios', vaultExportedAt: '2026-10-20T10:00:00Z' })

    await user.click(screen.getByRole('button', { name: 'Reexportar' }))

    expect(await screen.findByText(/Sin cambios desde la última exportación/)).toBeInTheDocument()
  })

  it('409 (tarjetas sin aprobar): muestra el mensaje del backend y no cambia la nota', async () => {
    const user = userEvent.setup()
    exportToVault.mockRejectedValue(errorHttp(409, 'Hay tarjetas sin aprobar; apruébalas antes de exportar.'))
    const { onCambio } = await renderBoton()

    await user.click(screen.getByRole('button', { name: 'Exportar al vault' }))

    expect(await screen.findByText(/tarjetas sin aprobar/)).toBeInTheDocument()
    expect(onCambio).not.toHaveBeenCalled()
  })

  it('422 (falta la carpeta del vault): muestra el aviso de configurarla, no un error genérico', async () => {
    const user = userEvent.setup()
    exportToVault.mockRejectedValue(errorHttp(422, 'Falta configurar la carpeta de entrada del vault.'))
    await renderBoton()

    await user.click(screen.getByRole('button', { name: 'Exportar al vault' }))

    expect(await screen.findByText(/Falta configurar la carpeta de entrada del vault/)).toBeInTheDocument()
  })
})
