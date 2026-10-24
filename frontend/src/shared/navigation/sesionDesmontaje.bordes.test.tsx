// Pasada independiente del tester (modo B), change polish-header-and-vocabulary, D5.
// QUÉ: si el usuario sale de una sesión SIN usar su botón de salida (botón "atrás" del navegador,
// que se simula navegando por programa), la barra global debe volver y no quedar `hidden` pegada
// en el contexto. También: StudyPage con fase desconocida y después con una fase válida.
// POR QUÉ: la barra oculta es la única salida visible; si quedara oculta tras salir de la sesión,
// la app quedaría sin navegación hasta recargar.
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useEffect } from 'react'
import { MemoryRouter, Route, Routes, useNavigate } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppLayout } from './AppLayout'

vi.mock('../../features/auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../../features/stats/services/statsService', () => ({
  statsService: { get: vi.fn(() => Promise.resolve({ streakDays: 0, pomodorosToday: 0 })) },
}))
vi.mock('../../features/subjects/hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, reload: vi.fn() }),
}))
vi.mock('../../features/notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

// --- Repaso espaciado
vi.mock('../../features/cards/services/cardsService', () => ({
  cardsService: {
    getDue: vi.fn(() => Promise.resolve([{
      cardId: 'a', question: 'Pregunta repaso', answer: 'R', noteTitle: 'N', topicName: 'T', subjectName: 'M',
      subjectColor: null, competenceIllusion: false, metaphor: null, isNew: false, intervalPreview: null,
    }])),
    getDeliberate: vi.fn(() => Promise.resolve([])),
    review: vi.fn(() => Promise.resolve({ nextReview: '2026-10-25T12:00:00Z' })),
  },
}))
// --- Intercalado
vi.mock('../../features/study/services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() => Promise.resolve([])),
    getInterleaved: vi.fn(() => Promise.resolve({
      topics: ['Tema'],
      cards: [{ cardId: 'c1', question: 'Pregunta intercalada', answer: 'R', noteTitle: 'N', topicName: 'T', subjectName: 'M', subjectColor: null, competenceIllusion: false, metaphor: null }],
    })),
  },
}))
// --- Rondas
const ronda = {
  id: 'r1', date: '2026-01-01', mode: 'Turbo', createdAt: '2026-01-01', closedAt: null, topics: ['Tema'],
  items: [{
    answerId: 'a1', order: 1, cardId: 'c1', question: 'Pregunta ronda', answer: 'R', topicName: 'T', subjectName: 'M',
    subjectColor: null, myAnswer: null, result: null, metaphor: null, questionFlagged: false, metaphorFlagged: false,
    remark: null, marker: null,
  }],
}
vi.mock('../../features/rounds/services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.resolve(ronda)),
    saveAnswer: vi.fn(() => Promise.resolve()),
    close: vi.fn(),
  },
}))
// --- Estudio: la fase se controla desde el test
const fase = { actual: 'faseInventada' as string }
vi.mock('../../features/pomodoro/services/pomodoroService', () => ({
  pomodoroService: { getPendiente: vi.fn(() => Promise.resolve(null)) },
}))
vi.mock('../../features/pomodoro/hooks/usePomodoroTimer', async (importOriginal) => ({
  ...(await importOriginal<object>()),
  usePomodoroTimer: () => ({
    estado: {
      sessionId: 's1', subjectId: 'sub1', subjectName: 'Materia', topicId: 'top1', topicName: 'Tema',
      focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
      phase: fase.actual, phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false,
    },
    faseTerminada: false,
    salir: vi.fn(),
    empezar: vi.fn(),
  }),
}))

// Navega por programa (equivale al botón "atrás"), porque la barra está oculta y no hay enlace.
function Escucha() {
  const navigate = useNavigate()
  useEffect(() => {
    const ir = (e: Event) => navigate((e as CustomEvent<string>).detail)
    window.addEventListener('ir-a', ir)
    return () => window.removeEventListener('ir-a', ir)
  }, [navigate])
  return null
}
const irA = (ruta: string) => act(() => { window.dispatchEvent(new CustomEvent('ir-a', { detail: ruta })) })
const barra = () => screen.queryByRole('navigation', { name: /principal/i })

async function arbol(ruta: string) {
  const { ReviewPage } = await import('../../features/cards/pages/ReviewPage')
  const { InterleavePage } = await import('../../features/study/pages/InterleavePage')
  const { RoundsPage } = await import('../../features/rounds/pages/RoundsPage')
  const { StudyPage } = await import('../../features/pomodoro/pages/StudyPage')
  return (
    <MemoryRouter initialEntries={[ruta]}>
      <Routes>
        <Route element={<><Escucha /><AppLayout /></>}>
          <Route path="/" element={<p>Pantalla del tablero</p>} />
          <Route path="/repaso-espaciado" element={<ReviewPage />} />
          <Route path="/intercalar" element={<InterleavePage />} />
          <Route path="/rondas" element={<RoundsPage />} />
          <Route path="/estudiar" element={<StudyPage />} />
        </Route>
      </Routes>
    </MemoryRouter>
  )
}

describe('barra global — desmontaje en mitad de la sesión', () => {
  beforeEach(() => localStorage.clear())

  it('ReviewPage: salir por programa en mitad del repaso devuelve la barra', async () => {
    render(await arbol('/repaso-espaciado'))
    await screen.findByText('Pregunta repaso')
    await vi.waitFor(() => expect(barra()).not.toBeInTheDocument())
    irA('/')
    expect(await screen.findByText('Pantalla del tablero')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })

  it('InterleavePage: salir por programa en mitad de la sesión devuelve la barra', async () => {
    render(await arbol('/intercalar'))
    await userEvent.click(await screen.findByRole('button', { name: /Sugerir automáticamente/ }))
    await screen.findByText('Pregunta intercalada')
    expect(barra()).not.toBeInTheDocument()
    irA('/')
    expect(await screen.findByText('Pantalla del tablero')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })

  it('RoundsPage: salir por programa con la ronda abierta devuelve la barra', async () => {
    render(await arbol('/rondas'))
    await userEvent.click(await screen.findByRole('button', { name: /Retomar ronda/ }))
    await screen.findByText('Pregunta ronda')
    expect(barra()).not.toBeInTheDocument()
    irA('/')
    expect(await screen.findByText('Pantalla del tablero')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })

  it('StudyPage: fase desconocida muestra la barra; al pasar a una fase válida se oculta; al desmontar vuelve', async () => {
    fase.actual = 'faseInventada'
    const { rerender } = render(await arbol('/estudiar'))
    await vi.waitFor(() => expect(barra()).toBeInTheDocument())

    fase.actual = 'foco'
    rerender(await arbol('/estudiar'))
    await vi.waitFor(() => expect(barra()).not.toBeInTheDocument())

    // Y al revés: si la fase pasa a una desconocida, la barra no queda oculta.
    fase.actual = 'otraFaseRara'
    rerender(await arbol('/estudiar'))
    await vi.waitFor(() => expect(barra()).toBeInTheDocument())

    fase.actual = 'foco'
    rerender(await arbol('/estudiar'))
    await vi.waitFor(() => expect(barra()).not.toBeInTheDocument())
    irA('/')
    expect(await screen.findByText('Pantalla del tablero')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })
})
