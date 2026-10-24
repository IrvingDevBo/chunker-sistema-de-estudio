// Pasada independiente del tester (modo B, confirmacion-feedback-y-pausa-pomodoro):
// VideosPage no tenía NINGÚN test (ni general ni de su flujo de confirmación de
// "Eliminar video"). Cubre lo mínimo: cancelar NO borra; confirmar SÍ borra y
// lo quita de la lista.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Video } from '../types'

const video: Video = {
  id: 'v1', url: 'https://youtu.be/x', title: '[TEST] Video a borrar',
  platform: null, transcript: null, linkedNotes: 0, createdAt: '2026-01-01T00:00:00Z',
}

const removeMock = vi.fn((_id: string) => Promise.resolve())

vi.mock('../services/videosService', () => ({
  videosService: {
    getAll: vi.fn(() => Promise.resolve([video])),
    remove: (id: string) => removeMock(id),
  },
}))

beforeEach(() => {
  removeMock.mockClear()
})

async function renderPage() {
  const { VideosPage } = await import('./VideosPage')
  render(
    <MemoryRouter>
      <VideosPage />
    </MemoryRouter>,
  )
}

describe('VideosPage — eliminar video (ConfirmDialog)', () => {
  it('cancelar el modal NO borra el video', async () => {
    const user = userEvent.setup()
    await renderPage()

    await user.click(await screen.findByRole('button', { name: 'Eliminar' }))
    expect(screen.getByText('¿Eliminar el video "[TEST] Video a borrar"?')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Conservarlo' }))

    expect(removeMock).not.toHaveBeenCalled()
    expect(screen.getByText('[TEST] Video a borrar')).toBeInTheDocument()
  })

  it('confirmar borra el video y lo quita de la lista', async () => {
    const user = userEvent.setup()
    await renderPage()

    await user.click(await screen.findByRole('button', { name: 'Eliminar' }))
    await user.click(screen.getByRole('button', { name: 'Eliminar video' }))

    expect(removeMock).toHaveBeenCalledWith('v1')
    expect(screen.queryByText('[TEST] Video a borrar')).toBeNull()
  })
})
