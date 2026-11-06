// Barra de navegación en el repaso espaciado (change polish-header-and-vocabulary, D5, spec
// app-navigation "Sin navegación durante una sesión de repaso"): oculta mientras hay tarjeta en
// curso, visible al terminar, y con una salida propia a mitad de sesión que conserva lo calificado.
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppLayout } from '../../../shared/navigation/AppLayout'
import type { DueCard } from '../types'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../../subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))

const card = (id: string): DueCard => ({
  cardId: id, question: `Pregunta ${id}`, answer: `Respuesta ${id}`, noteTitle: 'Nota', topicName: 'Tema',
  subjectName: 'Materia', subjectColor: null, competenceIllusion: false, metaphor: null, isNew: false,
  intervalPreview: null,
})

let queue: DueCard[] = []
const reviewMock = vi.fn((_id: string, _grade: string) => Promise.resolve({ nextReview: '2026-10-25T12:00:00Z' }))
vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve(queue)),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: (id: string, grade: string) => reviewMock(id, grade),
    getNext: vi.fn(() => Promise.resolve(null)),
    getDueCount: vi.fn(() => Promise.resolve(0)),
  },
}))

async function renderPage() {
  const { ReviewPage } = await import('./ReviewPage')
  render(
    <MemoryRouter initialEntries={['/repaso-espaciado']}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/" element={<p>Pantalla del tablero</p>} />
          <Route path="/repaso-espaciado" element={<ReviewPage />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

const barra = () => screen.queryByRole('navigation', { name: /principal/i })

describe('ReviewPage — barra de navegación', () => {
  beforeEach(() => reviewMock.mockClear())

  it('se oculta mientras hay una tarjeta en curso', async () => {
    queue = [card('a'), card('b')]
    await renderPage()
    await screen.findByText('Pregunta a')
    // QUÉ/POR QUÉ: se ESPERA a que la barra desaparezca, no se comprueba al instante. La oculta
    // un efecto (useHideAppNavigation) que corre DESPUÉS del render de la tarjeta; con la suite
    // completa en paralelo el efecto llegaba tarde y la aserción síncrona fallaba a veces.
    await waitFor(() => expect(barra()).not.toBeInTheDocument())
  })

  it('reaparece al terminar la cola', async () => {
    queue = [card('a')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard(' 3')
    await screen.findByText(/Cola completada/)
    expect(barra()).toBeInTheDocument()
  })

  // Recurso (A2a, spec note-resource): el Recurso de la nota NO se lee en el repaso, ni antes ni
  // después de revelar. Guard: la tarjeta trae el texto a propósito para que un descuido se note.
  it('no muestra el Recurso de la nota, ni antes ni después de revelar la respuesta', async () => {
    queue = [{ ...card('a'), resource: '[TEST] Fuente secreta de la nota' } as DueCard]
    await renderPage()
    await screen.findByText('Pregunta a')
    expect(screen.queryByText(/Fuente secreta/)).toBeNull()

    await userEvent.click(screen.getByRole('button', { name: 'Mostrar respuesta' }))
    expect(screen.queryByText(/Fuente secreta/)).toBeNull()
  })

  // F3 (spec visual-theme, "Salir de la sesión es una acción terciaria"): botón terciario, chico y
  // centrado bajo la tarjeta. Sin el estilo primario/secundario que compite con recordar.
  it('"Salir de la sesión" es terciario (ghost pequeno) y va en un contenedor centrado', async () => {
    queue = [card('a')]
    await renderPage()
    await screen.findByText('Pregunta a')
    const salir = screen.getByRole('link', { name: /Salir de la sesión/ })
    expect(salir).toHaveClass('boton-link', 'ghost', 'pequeno')
    expect(salir).not.toHaveClass('secundario')
    expect(salir.parentElement).toHaveClass('salida-sesion')
  })

  it('"Salir de la sesión" lleva al tablero con la barra visible y conserva lo ya calificado', async () => {
    queue = [card('a'), card('b')]
    await renderPage()
    await screen.findByText('Pregunta a')
    await userEvent.keyboard(' 3')
    await screen.findByText('Pregunta b')
    // La calificación se guardó al calificar, antes de salir.
    expect(reviewMock).toHaveBeenCalledWith('a', 'bien')

    await userEvent.click(screen.getByRole('link', { name: /Salir de la sesión/ }))
    expect(await screen.findByText('Pantalla del tablero')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
    expect(reviewMock).toHaveBeenCalledTimes(1)
  })
})
