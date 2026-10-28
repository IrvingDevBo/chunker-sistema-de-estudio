// Pasada independiente (modo B): bordes de "+ Nueva nota" (título vacío, error de red, cancelar).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { NewNoteForm } from './NewNoteForm'
import { notesService } from '../services/notesService'

// El rechazo se declara en la fábrica (no con mockRejectedValue) para no dejar una promesa rechazada sin manejar.
let fallar = false
vi.mock('../services/notesService', () => ({
  notesService: { create: vi.fn((d: unknown) => (fallar ? Promise.reject(new Error('network')) : Promise.resolve({ id: 'n', ...(d as object) }))) },
}))

beforeEach(() => {
  fallar = false
  vi.mocked(notesService.create).mockClear()
})

async function abrir(onCreada = vi.fn()) {
  const user = userEvent.setup()
  render(<NewNoteForm topicId="t1" onCreada={onCreada} />)
  await user.click(screen.getByRole('button', { name: '+ Nueva nota' }))
  return { user, onCreada }
}

describe('NewNoteForm — bordes', () => {
  it('con título vacío o solo espacios, "Crear nota" está deshabilitado y no llama al servicio', async () => {
    const { user } = await abrir()
    const crear = screen.getByRole('button', { name: 'Crear nota' })
    expect(crear).toBeDisabled()
    await user.type(screen.getByLabelText('Texto'), 'Cuerpo')
    expect(crear).toBeDisabled()
    await user.type(screen.getByLabelText('Título'), '   ')
    expect(crear).toBeDisabled()
    await user.click(crear)
    expect(notesService.create).not.toHaveBeenCalled()
  })

  it('con texto vacío o solo espacios tampoco permite crear', async () => {
    const { user } = await abrir()
    await user.type(screen.getByLabelText('Título'), 'Algo')
    await user.type(screen.getByLabelText('Texto'), '  ')
    expect(screen.getByRole('button', { name: 'Crear nota' })).toBeDisabled()
  })

  it('recorta espacios de título y texto antes de enviar', async () => {
    const { user, onCreada } = await abrir()
    await user.type(screen.getByLabelText('Título'), '  Mi nota  ')
    await user.type(screen.getByLabelText('Texto'), '  cuerpo  ')
    await user.click(screen.getByRole('button', { name: 'Crear nota' }))
    expect(notesService.create).toHaveBeenCalledWith({ topicId: 't1', title: 'Mi nota', body: 'cuerpo' })
    expect(onCreada).toHaveBeenCalledTimes(1)
    // Tras crear vuelve a colapsarse.
    expect(screen.getByRole('button', { name: '+ Nueva nota' })).toBeInTheDocument()
  })

  it('ante un error de red muestra el mensaje, NO avisa onCreada y conserva lo escrito', async () => {
    fallar = true
    const { user, onCreada } = await abrir()
    await user.type(screen.getByLabelText('Título'), 'Mi nota')
    await user.type(screen.getByLabelText('Texto'), 'Cuerpo')
    await user.click(screen.getByRole('button', { name: 'Crear nota' }))
    expect(await screen.findByText(/No se pudo conectar con el servidor/)).toBeInTheDocument()
    expect(onCreada).not.toHaveBeenCalled()
    expect(screen.getByLabelText('Título')).toHaveValue('Mi nota')
    expect(screen.getByLabelText('Texto')).toHaveValue('Cuerpo')
    // Se puede reintentar: el botón vuelve a estar habilitado.
    expect(screen.getByRole('button', { name: 'Crear nota' })).toBeEnabled()
  })

  // Spec note-origin, "Crear una nota a mano en la Biblioteca": esta vía NO debe mandar
  // pomodoroSessionId (ni siquiera null); CreateNote.pomodoroSessionId es opcional y solo lo
  // manda NotesPhase. Se revisan las claves del objeto llamado, no solo un deep-equal, para que
  // el test falle si algún día se agrega la propiedad con cualquier valor (incluido null/undefined).
  it('crear una nota a mano NUNCA manda pomodoroSessionId al servicio', async () => {
    const { user } = await abrir()
    await user.type(screen.getByLabelText('Título'), 'Mi nota')
    await user.type(screen.getByLabelText('Texto'), 'Cuerpo')
    await user.click(screen.getByRole('button', { name: 'Crear nota' }))
    const [payload] = vi.mocked(notesService.create).mock.calls[0]
    expect(Object.keys(payload as object)).not.toContain('pomodoroSessionId')
  })

  it('Cancelar colapsa sin llamar al servicio', async () => {
    const { user, onCreada } = await abrir()
    await user.type(screen.getByLabelText('Título'), 'x')
    await user.click(screen.getByRole('button', { name: 'Cancelar' }))
    expect(screen.queryByLabelText('Título')).toBeNull()
    expect(notesService.create).not.toHaveBeenCalled()
    expect(onCreada).not.toHaveBeenCalled()
  })
})
