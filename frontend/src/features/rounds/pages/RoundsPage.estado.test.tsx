// polish-ui-and-ux, grupo 6 (delta study-phases): Practicar muestra el estado de cada tema
// ("aprobado" / "N en práctica") y avisa cuando la ronda pedida supera las tarjetas disponibles.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.reject(new Error('sin ronda'))),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() =>
      Promise.resolve([
        { topicId: 't1', topicName: 'Aprobado', subjectId: 's1', subjectName: 'Mat', difficulty: null, notes: 2, cards: 5, cardsInPractice: 0 },
        { topicId: 't2', topicName: 'Practicando', subjectId: 's1', subjectName: 'Mat', difficulty: null, notes: 1, cards: 3, cardsInPractice: 2 },
      ]),
    ),
  },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

async function renderPage() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
}

describe('RoundsPage — estado del tema y tamaño real de la ronda', () => {
  it('[TEST] muestra "aprobado" y "2 en práctica" por tema', async () => {
    await renderPage()
    const aprobado = (await screen.findByText('Aprobado')).closest('li')!
    const practicando = screen.getByText('Practicando').closest('li')!
    expect(aprobado).toHaveTextContent('aprobado')
    expect(practicando).toHaveTextContent('2 en práctica')
  })

  it('[TEST] avisa "la ronda tendrá 3 preguntas" al pedir 15 con 3 tarjetas', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Practicando/))
    expect(screen.getByText(/la ronda tendrá 3 preguntas/i)).toBeInTheDocument()
  })

  it('[TEST] suma las tarjetas de varios temas elegidos', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Aprobado/))
    await user.click(screen.getByLabelText(/Practicando/))
    expect(screen.getByText(/la ronda tendrá 8 preguntas/i)).toBeInTheDocument()
  })

  it('[TEST] en Turbo (todas las tarjetas) no avisa del tamaño', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Practicando/))
    await user.click(screen.getByLabelText(/Turbo/))
    expect(screen.queryByText(/la ronda tendrá/i)).not.toBeInTheDocument()
  })
})
