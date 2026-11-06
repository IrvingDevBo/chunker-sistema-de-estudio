// Cierre guiado de estudio: al terminar un pomodoro de estudio se ofrece crear las
// tarjetas de la nota recién escrita, sin quitar ni obligar las otras salidas.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { PomodoroState } from '../types'

vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 1 })) },
}))
vi.mock('../services/pomodoroService', () => ({
  pomodoroService: {
    start: vi.fn(),
    complete: vi.fn(() => Promise.resolve()),
    getDescanso: vi.fn(),
    // Tarea 3.9: StudyPage consulta el pendiente del servidor al montar. Sin
    // ningún ciclo activo en el servidor, el estado local (fase 'terminado',
    // guardado en localStorage por estos tests) sigue siendo la fuente de la UI.
    getPendiente: vi.fn(() => Promise.resolve(null)),
  },
}))

function guardarEstado(parcial: Partial<PomodoroState>) {
  const base: PomodoroState = {
    sessionId: 's1', subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
    focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
    phase: 'terminado', phaseStartMs: Date.now(), completed: 1, notesSaved: 1, isWork: false,
    ...parcial,
  }
  localStorage.setItem('chunker_pomodoro', JSON.stringify(base))
}

async function renderizar() {
  const { StudyPage } = await import('./StudyPage')
  render(<MemoryRouter><StudyPage /></MemoryRouter>)
}

describe('StudyPage — cierre guiado de estudio', () => {
  beforeEach(() => localStorage.clear())

  it('ofrece "Crear las tarjetas de esta nota" y conserva otro pomodoro y terminar', async () => {
    guardarEstado({ lastNoteId: 'n1' })
    await renderizar()

    const accion = await screen.findByRole('link', { name: /Crear las tarjetas de esta nota/ })
    // Lleva a la ruta existente de la nota (Biblioteca con ?note=).
    expect(accion).toHaveAttribute('href', '/biblioteca?subject=sub1&topic=top1&note=n1&returnTo=%2Festudiar')
    expect(screen.getByRole('button', { name: /Otro pomodoro/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Terminar por hoy/ })).toBeInTheDocument()
  })

  // D10 (C5): el enlace a la nota NO limpia el ciclo guardado, para que /estudiar restaure la pantalla final al volver.
  it('al ir a crear las tarjetas conserva el estado guardado (terminado) para poder volver', async () => {
    guardarEstado({ lastNoteId: 'n1' })
    await renderizar()

    const accion = await screen.findByRole('link', { name: /Crear las tarjetas de esta nota/ })
    await userEvent.click(accion)

    expect(JSON.parse(localStorage.getItem('chunker_pomodoro')!).phase).toBe('terminado')
  })

  it('no ofrece la acción si el pomodoro no dejó nota', async () => {
    guardarEstado({ lastNoteId: undefined, notesSaved: 0 })
    await renderizar()

    await screen.findByRole('button', { name: /Otro pomodoro/ })
    expect(screen.queryByText(/Crear las tarjetas de esta nota/)).not.toBeInTheDocument()
  })

  it('no la ofrece en un bloque de trabajo', async () => {
    guardarEstado({ lastNoteId: 'n1', isWork: true })
    await renderizar()

    await screen.findByRole('button', { name: /Otro bloque/ })
    expect(screen.queryByText(/Crear las tarjetas de esta nota/)).not.toBeInTheDocument()
  })
})
