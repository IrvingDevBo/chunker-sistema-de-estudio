// Tarea 7.4 (spec practice-card-selection): elegir materia → nota → tarjeta, con atajos "solo falladas",
// "toda la nota" y "limpiar", mostrando los estados sin la respuesta.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { PracticeCardState } from '../../cards/types'

const getAll = vi.fn()
const getBySubject = vi.fn()
const getPracticeState = vi.fn()

vi.mock('../../subjects/services/subjectsService', () => ({ subjectsService: { getAll: () => getAll() } }))
vi.mock('../../notes/services/notesService', () => ({ notesService: { getBySubject: (id: string) => getBySubject(id) } }))
vi.mock('../../cards/services/cardsService', () => ({ cardsService: { getPracticeState: (id: string) => getPracticeState(id) } }))

const estados: PracticeCardState[] = [
  { cardId: 'c1', question: 'Pregunta fallada', approved: true, failsSinceEdit: 2, reviewRequested: true, reported: false },
  { cardId: 'c2', question: 'Pregunta limpia', approved: false, failsSinceEdit: 0, reviewRequested: false, reported: false },
]

beforeEach(() => {
  getAll.mockResolvedValue([{ id: 's1', name: 'Materia', type: 'Estudio', color: null, courseUrl: null }])
  getBySubject.mockResolvedValue([{ id: 'n1', title: 'Nota', topicId: 't1' }])
  getPracticeState.mockResolvedValue(estados)
})

async function montar(onConfirm = vi.fn()) {
  const { CardPicker } = await import('./CardPicker')
  render(<MemoryRouter><CardPicker onConfirm={onConfirm} /></MemoryRouter>)
  const user = userEvent.setup()
  await user.selectOptions(await screen.findByLabelText('Materia'), 's1')
  await user.selectOptions(await screen.findByLabelText('Nota'), 'n1')
  await screen.findByText('Pregunta fallada')
  return user
}

describe('CardPicker (7.4)', () => {
  it('muestra los estados de cada tarjeta y no muestra la respuesta', async () => {
    await montar()
    expect(screen.getByText('aprobada')).toBeInTheDocument()
    expect(screen.getByText('fallada 2 veces')).toBeInTheDocument()
    expect(screen.getByText('marcada para revisar')).toBeInTheDocument()
    // Ninguna respuesta se pidió ni se muestra (el DTO no la trae).
    expect(screen.queryByText(/respuesta/i)).not.toBeInTheDocument()
  })

  it('"solo falladas" elige solo las que tienen fallas y confirma esos ids', async () => {
    const onConfirm = vi.fn()
    const user = await montar(onConfirm)
    await user.click(screen.getByRole('button', { name: 'Solo falladas' }))
    await user.click(screen.getByRole('button', { name: /Empezar/ }))
    expect(onConfirm).toHaveBeenCalledWith(['c1'])
  })

  it('"toda la nota" elige todas y "limpiar" las quita', async () => {
    const onConfirm = vi.fn()
    const user = await montar(onConfirm)
    await user.click(screen.getByRole('button', { name: 'Toda la nota' }))
    expect(screen.getByRole('button', { name: /Empezar \(2 tarjetas\)/ })).toBeEnabled()
    await user.click(screen.getByRole('button', { name: 'Limpiar' }))
    expect(screen.getByRole('button', { name: /Empezar \(0 tarjetas\)/ })).toBeDisabled()
  })
})
