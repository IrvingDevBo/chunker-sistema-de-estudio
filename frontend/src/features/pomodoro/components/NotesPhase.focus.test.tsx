// Señal de enfoque en la fase de notas: escribir de memoria es recuperación activa.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { PomodoroState } from '../types'
import { NotesPhase } from './NotesPhase'
import { notesService } from '../../notes/services/notesService'

vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))
vi.mock('../../notes/services/notesService', () => ({ notesService: { create: vi.fn() } }))

const estado = {
  sessionId: 's', subjectId: 'm', subjectName: 'M', topicId: 't', topicName: 'T',
  focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
  phase: 'notas', phaseStartMs: 0, completed: 0, notesSaved: 0,
} as PomodoroState

describe('NotesPhase — señal de enfoque', () => {
  it('muestra la señal de enfoque mientras se escribe la nota', () => {
    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={() => {}} />)
    expect(screen.getByText(/Recupera de memoria/)).toBeInTheDocument()
  })
})

// Origen de la nota (change note-pomodoro-origin): toda nota guardada desde la fase de notas
// nace DENTRO de un pomodoro, así que debe quedar asociada a esa sesión concreta.
describe('NotesPhase — origen de pomodoro', () => {
  it('al guardar la nota, notesService.create recibe el sessionId del pomodoro en curso', async () => {
    const createMock = vi.mocked(notesService.create)
    createMock.mockResolvedValue({ id: 'n1' } as never)
    const user = userEvent.setup()

    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={() => {}} />)
    await user.type(screen.getByLabelText(/Título de la nota/), '[TEST] Nota')
    await user.type(screen.getByLabelText(/Lo que recuerdas/), 'Cuerpo de la nota')
    await user.click(screen.getByRole('button', { name: /Guardar nota y descansar/ }))

    expect(createMock).toHaveBeenCalledWith(expect.objectContaining({ pomodoroSessionId: 's' }))
  })
})
