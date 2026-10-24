// Pasada independiente del tester (modo B, confirmacion-feedback-y-pausa-pomodoro):
// NotesPhase.focus.test.tsx solo cubre la señal de enfoque; el flujo de
// confirmación de "Descansar sin nota" (descartar el borrador) no tenía test
// propio. Cubre: SIN borrador sale directo (sin modal); CON borrador pide
// confirmación; cancelar deja el borrador; confirmar descarta y sale.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { PomodoroState } from '../types'
import { NotesPhase } from './NotesPhase'

vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))
vi.mock('../../notes/services/notesService', () => ({ notesService: { create: vi.fn() } }))

const estado = {
  sessionId: 's', subjectId: 'm', subjectName: 'M', topicId: 't', topicName: 'T',
  focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
  phase: 'notas', phaseStartMs: 0, completed: 0, notesSaved: 0,
} as PomodoroState

describe('NotesPhase — Descansar sin nota (ConfirmDialog condicional al borrador)', () => {
  it('sin texto escrito, sale directo sin pedir confirmación', async () => {
    const onDescansar = vi.fn()
    const user = userEvent.setup()
    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={onDescansar} />)

    await user.click(screen.getByRole('button', { name: 'Descansar sin nota' }))

    expect(screen.queryByRole('dialog')).toBeNull()
    expect(onDescansar).toHaveBeenCalledTimes(1)
  })

  it('con borrador (título o cuerpo escrito), pide confirmación antes de descartar', async () => {
    const onDescansar = vi.fn()
    const user = userEvent.setup()
    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={onDescansar} />)

    await user.type(screen.getByLabelText(/Título de la nota/), 'Un título')
    await user.click(screen.getByRole('button', { name: 'Descansar sin nota' }))

    expect(screen.getByText(/Hay texto sin guardar/)).toBeInTheDocument()
    expect(onDescansar).not.toHaveBeenCalled()
  })

  it('cancelar el modal conserva el borrador (no sale)', async () => {
    const onDescansar = vi.fn()
    const user = userEvent.setup()
    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={onDescansar} />)

    await user.type(screen.getByLabelText(/Título de la nota/), 'Un título')
    await user.click(screen.getByRole('button', { name: 'Descansar sin nota' }))
    await user.click(screen.getByRole('button', { name: 'Seguir escribiendo' }))

    expect(onDescansar).not.toHaveBeenCalled()
    expect(screen.getByLabelText(/Título de la nota/)).toHaveValue('Un título')
  })

  it('confirmar descarta el borrador y sale', async () => {
    const onDescansar = vi.fn()
    const user = userEvent.setup()
    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={onDescansar} />)

    await user.type(screen.getByLabelText(/Título de la nota/), 'Un título')
    await user.click(screen.getByRole('button', { name: 'Descansar sin nota' }))
    await user.click(screen.getByRole('button', { name: 'Descansar sin guardar' }))

    expect(onDescansar).toHaveBeenCalledTimes(1)
  })
})
