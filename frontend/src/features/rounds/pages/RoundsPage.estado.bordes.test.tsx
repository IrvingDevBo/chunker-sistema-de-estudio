// Casos borde del aviso de tamaño de ronda y del estado del tema en Practicar
// (change polish-ui-and-ux, grupo 6, D14).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

const tema = (id: string, nombre: string, extra: Record<string, unknown>) => ({
  topicId: id, topicName: nombre, subjectId: 's1', subjectName: 'Mat', difficulty: null, notes: 1, ...extra,
})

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
        tema('t0', 'Vacío', { cards: 0, cardsInPractice: 0 }),
        tema('t1', 'Una', { cards: 1, cardsInPractice: 1 }),
        tema('t10', 'Diez', { cards: 10, cardsInPractice: 0 }),
        tema('t15', 'Quince', { cards: 15, cardsInPractice: 0 }),
        tema('t16', 'Dieciséis', { cards: 16, cardsInPractice: 0 }),
        tema('t9', 'Nueve', { cards: 9, cardsInPractice: 9 }),
        tema('tx', 'SinDato', {}), // backend viejo / DTO sin los campos nuevos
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

const aviso = () => screen.queryByText(/la ronda tendrá/i)

describe('RoundsPage: aviso de tamaño y estado del tema (bordes)', () => {
  it('un tema con 0 tarjetas no muestra chip de estado ni aviso', async () => {
    const user = userEvent.setup()
    await renderPage()
    const li = (await screen.findByText('Vacío')).closest('li')!
    expect(li.querySelector('.chip')).toBeNull()
    await user.click(screen.getByLabelText(/Vacío/))
    expect(aviso()).toBeNull()
  })

  it('un tema sin los campos cards/cardsInPractice no afirma estado ni avisa', async () => {
    const user = userEvent.setup()
    await renderPage()
    const li = (await screen.findByText('SinDato')).closest('li')!
    expect(li.querySelector('.chip')).toBeNull()
    await user.click(screen.getByLabelText(/SinDato/))
    expect(aviso()).toBeNull()
  })

  it('con 1 tarjeta usa el singular "1 pregunta"', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Una/))
    expect(screen.getByText(/la ronda tendrá 1 pregunta\./i)).toBeInTheDocument()
    // El plural también aplica a "tarjeta": "hay 1 tarjetas" se veía roto en pantalla.
    expect(screen.getByText(/hay 1 tarjeta:/i)).toBeInTheDocument()
  })

  it('tamaño igual al disponible (15 y 15) no avisa; con 16 tampoco', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Quince/))
    expect(aviso()).toBeNull()
    await user.click(screen.getByLabelText(/Quince/)) // deselecciona
    await user.click(screen.getByLabelText(/Dieciséis/))
    expect(aviso()).toBeNull()
  })

  it('cambiar el tamaño a 10 con 10 tarjetas no avisa, y con 9 sí (9 < 10)', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.selectOptions(await screen.findByRole('combobox'), '10')
    await user.click(screen.getByLabelText(/Diez/))
    expect(aviso()).toBeNull()
    await user.click(screen.getByLabelText(/Diez/))
    await user.click(screen.getByLabelText(/Nueve/))
    expect(screen.getByText(/la ronda tendrá 9 preguntas/i)).toBeInTheDocument()
  })

  it('deseleccionar el tema quita el aviso', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Nueve/))
    expect(aviso()).toBeInTheDocument()
    await user.click(screen.getByLabelText(/Nueve/))
    expect(aviso()).toBeNull()
  })

  it('activar y desactivar Turbo oculta y vuelve a mostrar el aviso', async () => {
    const user = userEvent.setup()
    await renderPage()
    await user.click(await screen.findByLabelText(/Nueve/))
    await user.click(screen.getByLabelText(/Turbo/))
    expect(aviso()).toBeNull()
    await user.click(screen.getByLabelText(/Turbo/))
    expect(aviso()).toBeInTheDocument()
  })

  it('sin ningún tema elegido no hay aviso', async () => {
    await renderPage()
    await screen.findByText('Nueve')
    expect(aviso()).toBeNull()
  })

  it('"N en práctica" y "aprobado" se muestran según los conteos (9 en práctica de 9; 0 de 10)', async () => {
    await renderPage()
    expect((await screen.findByText('Nueve')).closest('li')).toHaveTextContent('9 en práctica')
    expect(screen.getByText('Diez').closest('li')).toHaveTextContent('aprobado')
  })
})
