// Casos borde de renombrar/borrar un tema (pasada independiente del tester, modo B;
// change polish-header-and-vocabulary, D10).
// QUÉ: nombre solo con espacios, con espacios alrededor, muy largo, error del PUT, conteo singular/plural/cero
// en la confirmación de borrado, error del DELETE y tema que desaparece entre la carga y el guardado.
// POR QUÉ: renombrar usa un PUT de reemplazo total (trampa #13): cualquier camino raro puede borrar datos.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

const materia: Subject = {
  id: 'materia-1', name: '[TEST] Álgebra', description: null, color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z', type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'aTiempo',
}
const tema = { id: 't1', subjectId: 'materia-1', name: 'Arboles', difficulty: 4, createdAt: '2026-01-01T00:00:00Z', estimatedTimeMin: 30, cardsInPractice: 0 }

// Estado que cada test ajusta antes de renderizar.
let notas: { cards: number }[] = []
const getBySubjectMock = vi.fn()
const updateMock = vi.fn((..._args: unknown[]) => Promise.resolve({}))
const removeMock = vi.fn((_id: string) => Promise.resolve())

vi.mock('../services/subjectsService', () => ({
  subjectsService: { getById: vi.fn(() => Promise.resolve(materia)), remove: vi.fn() },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: (...a: unknown[]) => getBySubjectMock(...a),
    update: (...a: unknown[]) => updateMock(...a),
    remove: (id: string) => removeMock(id),
  },
}))
vi.mock('../../notes/services/notesService', () => ({
  notesService: { getByTopic: vi.fn(() => Promise.resolve(notas)) },
}))
vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn(() => Promise.reject(new Error('x'))) } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn(() => Promise.resolve([])) } }))

beforeEach(() => {
  notas = [{ cards: 5 }]
  getBySubjectMock.mockReset()
  getBySubjectMock.mockImplementation(() => Promise.resolve([tema]))
  updateMock.mockReset()
  updateMock.mockImplementation(() => Promise.resolve({}))
  removeMock.mockReset()
  removeMock.mockImplementation(() => Promise.resolve())
})

async function renderPage() {
  const { SubjectPage } = await import('./SubjectPage')
  render(
    <MemoryRouter initialEntries={['/materia/materia-1']}>
      <Routes><Route path="/materia/:id" element={<SubjectPage />} /></Routes>
    </MemoryRouter>,
  )
  await screen.findByText('Arboles')
}

async function abrirRenombrar(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole('button', { name: 'Renombrar' }))
  const input = screen.getByRole('textbox', { name: /nombre del tema/i })
  await user.clear(input)
  return input
}

describe('SubjectPage: renombrar tema — bordes', () => {
  it('un nombre solo con espacios se rechaza como vacío y no llama al PUT', async () => {
    const user = userEvent.setup()
    await renderPage()
    const input = await abrirRenombrar(user)
    await user.type(input, '    ')
    await user.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(updateMock).not.toHaveBeenCalled()
    expect(screen.getByText(/necesita un nombre/i)).toBeInTheDocument()
    // Sigue en modo edición: el usuario puede corregir.
    expect(screen.getByRole('textbox', { name: /nombre del tema/i })).toBeInTheDocument()
  })

  it('recorta los espacios de los extremos antes de enviar y de mostrar', async () => {
    const user = userEvent.setup()
    await renderPage()
    const input = await abrirRenombrar(user)
    await user.type(input, '   Grafos   {Enter}')
    expect(updateMock.mock.calls[0]).toEqual(['t1', 'Grafos', 4, 30])
    expect(await screen.findByText('Grafos')).toBeInTheDocument()
  })

  it('un nombre muy largo se limita a 100 caracteres (maxLength) y se envía recortado, sin romper', async () => {
    const user = userEvent.setup()
    await renderPage()
    const input = await abrirRenombrar(user)
    await user.type(input, 'x'.repeat(250))
    await user.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(updateMock).toHaveBeenCalledTimes(1)
    expect((updateMock.mock.calls[0][1] as string).length).toBe(100)
  })

  it('Escape tras escribir cancela sin llamar al PUT y restaura el nombre original', async () => {
    const user = userEvent.setup()
    await renderPage()
    const input = await abrirRenombrar(user)
    await user.type(input, 'Otro{Escape}')
    expect(updateMock).not.toHaveBeenCalled()
    expect(screen.getByText('Arboles')).toBeInTheDocument()
    // Al reabrir, el campo parte del nombre actual (no del borrador cancelado).
    await user.click(screen.getByRole('button', { name: 'Renombrar' }))
    expect(screen.getByRole('textbox', { name: /nombre del tema/i })).toHaveValue('Arboles')
  })

  it('Cancelar tras un error de validación limpia el aviso', async () => {
    const user = userEvent.setup()
    await renderPage()
    await abrirRenombrar(user)
    await user.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(screen.getByText(/necesita un nombre/i)).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Cancelar' }))
    expect(screen.queryByText(/necesita un nombre/i)).toBeNull()
  })

  it('si el PUT falla muestra el error, conserva el nombre viejo en la lista y sigue en edición', async () => {
    updateMock.mockImplementationOnce(() => Promise.reject(new Error('Fallo del servidor')))
    const user = userEvent.setup()
    await renderPage()
    const input = await abrirRenombrar(user)
    await user.type(input, 'Nuevo{Enter}')
    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: /nombre del tema/i })).toHaveValue('Nuevo')
    await user.keyboard('{Escape}')
    expect(screen.getByText('Arboles')).toBeInTheDocument()
    expect(screen.queryByText('Nuevo')).toBeNull()
  })

  // Si el tema ya no existe al guardar (borrado en otro dispositivo), NO se envía el PUT de reemplazo
  // total (trampa #13: borraría dificultad y estimación) y se avisa al usuario.
  it('si el tema ya no existe al guardar, NO envía el PUT y avisa', async () => {
    const user = userEvent.setup()
    await renderPage()
    getBySubjectMock.mockImplementation(() => Promise.resolve([]))
    const input = await abrirRenombrar(user)
    await user.type(input, 'Nuevo{Enter}')
    expect(await screen.findByText('Ese tema ya no existe. Recarga la página.')).toBeInTheDocument()
    expect(updateMock).not.toHaveBeenCalled()
  })
})

describe('SubjectPage: borrar tema — bordes', () => {
  it('con 0 notas y 0 tarjetas la confirmación dice "0 notas y 0 tarjetas"', async () => {
    notas = []
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    expect(screen.getByText(/0 notas y 0 tarjetas/)).toBeInTheDocument()
  })

  it('con 1 nota y 1 tarjeta usa el singular', async () => {
    notas = [{ cards: 1 }]
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    expect(screen.getByText(/1 nota y 1 tarjeta,/)).toBeInTheDocument()
  })

  it('con 1 nota y 0 tarjetas mezcla singular y plural', async () => {
    notas = [{ cards: 0 }]
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    expect(screen.getByText(/1 nota y 0 tarjetas/)).toBeInTheDocument()
  })

  it('con 2 notas y 1 tarjeta en total: "2 notas y 1 tarjeta"', async () => {
    notas = [{ cards: 1 }, { cards: 0 }]
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    expect(screen.getByText(/2 notas y 1 tarjeta,/)).toBeInTheDocument()
  })

  it('si el DELETE falla el tema se conserva en la lista y se muestra el error', async () => {
    removeMock.mockImplementationOnce(() => Promise.reject(new Error('No se pudo borrar')))
    const user = userEvent.setup()
    await renderPage()
    await user.click(screen.getByRole('button', { name: 'Borrar' }))
    await user.click(screen.getByRole('button', { name: 'Borrar tema' }))
    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(screen.getByText('Arboles')).toBeInTheDocument()
  })
})
