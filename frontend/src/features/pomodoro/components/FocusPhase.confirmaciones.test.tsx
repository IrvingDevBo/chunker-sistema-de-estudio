// Pasada independiente del tester (modo B, confirmacion-feedback-y-pausa-pomodoro):
// FocusPhase no tenía NINGÚN test. Cubre los dos ConfirmDialog de esta fase
// ("Cancelar sesión" e "Interrumpir"): cancelar el modal no dispara el
// callback; confirmar sí lo dispara, y cada modal es independiente del otro.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { PomodoroState } from '../types'
import { FocusPhase } from './FocusPhase'

vi.mock('../services/pomodoroService', () => ({
  pomodoroService: { addDistraction: vi.fn() },
}))

const estado = {
  sessionId: 's1', subjectId: 'm1', subjectName: 'Materia', topicId: 't1', topicName: 'Tema',
  focusMin: 25, notesMin: 5, offScreenMin: 3, sound: false, mode: 'Temporizador',
  phase: 'foco', phaseStartMs: 0, completed: 0, notesSaved: 0,
} as PomodoroState

function renderFase(overrides: Partial<Parameters<typeof FocusPhase>[0]> = {}) {
  return render(
    <FocusPhase
      estado={estado}
      msRestantes={60000}
      msTranscurridos={0}
      onCancelar={vi.fn()}
      onTerminarFoco={vi.fn()}
      onPausar={vi.fn()}
      onTerminarEmergencia={vi.fn()}
      {...overrides}
    />,
  )
}

describe('FocusPhase — Cancelar sesión (ConfirmDialog destructivo)', () => {
  // Spec confirmation-dialog (verbos que nombran la acción): ningún botón dice solo
  // "Cancelar"/"Confirmar" y el foco inicial queda en el botón seguro.
  it('ofrece "Seguir estudiando" (con foco) y "Sí, cancelar sesión", sin "Cancelar"/"Confirmar" sueltos', async () => {
    const user = userEvent.setup()
    renderFase()

    await user.click(screen.getByRole('button', { name: 'Cancelar sesión' }))

    expect(screen.getByRole('button', { name: 'Seguir estudiando' })).toHaveFocus()
    expect(screen.getByRole('button', { name: 'Sí, cancelar sesión' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Cancelar' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Confirmar' })).toBeNull()
  })

  it('cancelar el modal NO dispara onCancelar', async () => {
    const onCancelar = vi.fn()
    const user = userEvent.setup()
    renderFase({ onCancelar })

    await user.click(screen.getByRole('button', { name: 'Cancelar sesión' }))
    expect(screen.getByText(/¿Cancelar la sesión\?/)).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Seguir estudiando' }))

    expect(onCancelar).not.toHaveBeenCalled()
  })

  it('confirmar dispara onCancelar', async () => {
    const onCancelar = vi.fn()
    const user = userEvent.setup()
    renderFase({ onCancelar })

    await user.click(screen.getByRole('button', { name: 'Cancelar sesión' }))
    await user.click(screen.getByRole('button', { name: 'Sí, cancelar sesión' }))

    expect(onCancelar).toHaveBeenCalledTimes(1)
  })
})

describe('FocusPhase — Interrumpir (ConfirmDialog no destructivo)', () => {
  it('cancelar el modal NO dispara onTerminarEmergencia', async () => {
    const onTerminarEmergencia = vi.fn()
    const user = userEvent.setup()
    renderFase({ onTerminarEmergencia })

    await user.click(screen.getByRole('button', { name: 'Interrumpir' }))
    await user.click(screen.getByRole('button', { name: 'Seguir enfocado' }))

    expect(onTerminarEmergencia).not.toHaveBeenCalled()
  })

  it('confirmar dispara onTerminarEmergencia, con el botón de confirmar rotulado "Sí, interrumpir"', async () => {
    const onTerminarEmergencia = vi.fn()
    const user = userEvent.setup()
    renderFase({ onTerminarEmergencia })

    await user.click(screen.getByRole('button', { name: 'Interrumpir' }))
    await user.click(screen.getByRole('button', { name: 'Sí, interrumpir' }))

    expect(onTerminarEmergencia).toHaveBeenCalledTimes(1)
  })
})

describe('FocusPhase — "Interrumpir" no se confunde con "Terminar foco" (spec pomodoro)', () => {
  it('en cronómetro hay "Terminar foco" e "Interrumpir", y solo un control contiene "Terminar"', () => {
    renderFase({ estado: { ...estado, mode: 'Cronometro' } })

    expect(screen.getByRole('button', { name: /Terminar foco/ })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Interrumpir' })).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: /Terminar/ })).toHaveLength(1)
  })
})
