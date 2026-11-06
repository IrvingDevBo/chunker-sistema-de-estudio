// quitar-fricciones-diarias (spec study-session-setup, "Hay un pomodoro pendiente"):
// con parámetros en la URL, un pendiente de cierre tiene prioridad sobre el formulario.
// (Caracterización: el comportamiento ya existía.)
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../services/pomodoroService', () => ({
  pomodoroService: {
    start: vi.fn(),
    getDescanso: vi.fn(),
    getPendiente: vi.fn(() =>
      Promise.resolve({ id: 'p1', subjectId: 'sub1', topicId: 'top1', status: 'PendienteDeCierre' }),
    ),
  },
}))
vi.mock('../components/PendingClosurePhase', () => ({
  PendingClosurePhase: () => <p>Resolución del pendiente</p>,
}))
vi.mock('../components/SetupForm', () => ({
  SetupForm: () => <p>Formulario de sesión</p>,
}))

beforeEach(() => localStorage.clear())

describe('StudyPage — pendiente de cierre con parámetros en la URL', () => {
  it('muestra la resolución del pendiente, no el formulario', async () => {
    const { StudyPage } = await import('./StudyPage')
    render(
      <MemoryRouter initialEntries={['/estudiar?subject=sub1&topic=top1']}>
        <Routes>
          <Route path="/estudiar" element={<StudyPage />} />
        </Routes>
      </MemoryRouter>,
    )

    expect(await screen.findByText('Resolución del pendiente')).toBeInTheDocument()
    expect(screen.queryByText('Formulario de sesión')).toBeNull()
  })
})
