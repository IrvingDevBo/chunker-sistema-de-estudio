// Barra de navegación en la sesión intercalada (change polish-header-and-vocabulary, D5): oculta
// mientras la sesión existe, visible al elegir temas y al terminar, y con salida propia a mitad.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))

const carta = (n: number) => ({
  cardId: `c${n}`, question: `Pregunta ${n}`, answer: `Respuesta ${n}`, noteTitle: 'N',
  topicName: 'Tema', subjectName: 'Materia', subjectColor: null, competenceIllusion: false, metaphor: null,
})
vi.mock('../services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() => Promise.resolve([])),
    getInterleaved: vi.fn(() => Promise.resolve({ topics: ['Tema'], cards: [carta(1)] })),
  },
}))

async function renderPage() {
  const { InterleavePage } = await import('./InterleavePage')
  render(
    <MemoryRouter initialEntries={['/intercalar']}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/" element={<p>Pantalla del tablero</p>} />
          <Route path="/intercalar" element={<InterleavePage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

const barra = () => screen.queryByRole('navigation', { name: /principal/i })
const empezar = () => userEvent.click(screen.getByRole('button', { name: /Sugerir automáticamente/ }))

describe('InterleavePage — barra de navegación', () => {
  it('se muestra al elegir temas y se oculta durante la sesión', async () => {
    await renderPage()
    expect(barra()).toBeInTheDocument()
    await empezar()
    await screen.findByText('Pregunta 1')
    expect(barra()).not.toBeInTheDocument()
  })

  it('reaparece al terminar la sesión', async () => {
    await renderPage()
    await empezar()
    await screen.findByText('Pregunta 1')
    await userEvent.click(screen.getByRole('button', { name: /Mostrar respuesta/ }))
    await userEvent.click(screen.getByRole('button', { name: /Terminar/ }))
    expect(await screen.findByRole('heading', { name: /Sesión intercalada/ })).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })

  // F3 (spec visual-theme, "Salir de la sesión es una acción terciaria"): mismo estilo terciario,
  // chico y centrado que en el repaso.
  it('"Salir de la sesión" es terciario (ghost pequeno) y va en un contenedor centrado', async () => {
    await renderPage()
    await empezar()
    await screen.findByText('Pregunta 1')
    const salir = screen.getByRole('link', { name: /Salir de la sesión/ })
    expect(salir).toHaveClass('boton-link', 'ghost', 'pequeno')
    expect(salir).not.toHaveClass('secundario')
    expect(salir.parentElement).toHaveClass('salida-sesion')
  })

  it('"Salir de la sesión" lleva al tablero con la barra visible', async () => {
    await renderPage()
    await empezar()
    await screen.findByText('Pregunta 1')
    await userEvent.click(screen.getByRole('link', { name: /Salir de la sesión/ }))
    expect(await screen.findByText('Pantalla del tablero')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })
})
