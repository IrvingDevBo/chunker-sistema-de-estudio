// Señal de enfoque en la fase de notas: escribir de memoria es recuperación activa.
import { render, screen } from '@testing-library/react'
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

describe('NotesPhase — señal de enfoque', () => {
  it('muestra la señal de enfoque mientras se escribe la nota', () => {
    render(<NotesPhase estado={estado} msTranscurridos={0} onNotaGuardada={() => {}} onDescansar={() => {}} />)
    expect(screen.getByText(/Recupera de memoria/)).toBeInTheDocument()
  })
})
