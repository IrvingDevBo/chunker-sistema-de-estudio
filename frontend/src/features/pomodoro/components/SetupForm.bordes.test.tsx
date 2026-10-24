// Casos borde de SetupForm (change polish-ui-and-ux, grupo 6, D13): atajos marcados y creación de tema.
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const createTopicMock = vi.fn()
const getTopicsMock = vi.fn()

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: {
    getAll: vi.fn(() =>
      Promise.resolve([
        { id: 's1', name: '[TEST] Algoritmos', type: 'Estudio' },
        { id: 's2', name: '[TEST] Redes', type: 'Estudio' },
      ]),
    ),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getHardStart: vi.fn(() =>
      Promise.resolve([
        { topicId: 't1', topicName: 'Árboles AVL', subjectId: 's1', subjectName: '[TEST] Algoritmos', difficulty: 3, notes: 1 },
        { topicId: 't3', topicName: 'Enrutamiento', subjectId: 's2', subjectName: '[TEST] Redes', difficulty: 2, notes: 1 },
      ]),
    ),
  },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: (...a: unknown[]) => getTopicsMock(...a),
    create: (...a: unknown[]) => createTopicMock(...a),
  },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: vi.fn(() => Promise.resolve([])) },
}))

const TEMAS: Record<string, { id: string; name: string }[]> = {
  s1: [{ id: 't1', name: 'Árboles AVL' }, { id: 't2', name: 'Grafos' }],
  s2: [{ id: 't3', name: 'Enrutamiento' }],
}

beforeEach(() => {
  createTopicMock.mockReset()
  getTopicsMock.mockReset()
  getTopicsMock.mockImplementation((id: string) => Promise.resolve(TEMAS[id] ?? []))
  localStorage.clear()
})

async function renderForm() {
  const { SetupForm } = await import('./SetupForm')
  render(
    <MemoryRouter>
      <SetupForm onEmpezar={vi.fn()} />
    </MemoryRouter>,
  )
}

describe('SetupForm: bordes', () => {
  it('el atajo de la materia YA elegida cambia el tema sin recargar la materia', async () => {
    const user = userEvent.setup()
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    await user.selectOptions(screen.getByLabelText(/^Tema/), 't2')

    const avl = screen.getByRole('button', { name: /Árboles AVL/ })
    await user.click(avl)

    expect(screen.getByLabelText(/^Tema/)).toHaveValue('t1')
    expect(avl).toHaveAttribute('aria-pressed', 'true')
    expect(getTopicsMock).toHaveBeenCalledTimes(1) // mismo subjectId: no hay recarga
  })

  it('saltar de un atajo a otro de OTRA materia deja marcado solo el último', async () => {
    const user = userEvent.setup()
    await renderForm()
    const avl = await screen.findByRole('button', { name: /Árboles AVL/ })
    const redes = await screen.findByRole('button', { name: /Enrutamiento/ })

    await user.click(avl)
    await screen.findByRole('option', { name: 'Grafos' })
    await user.click(redes)
    await screen.findByRole('option', { name: 'Enrutamiento', selected: true })

    expect(redes).toHaveAttribute('aria-pressed', 'true')
    expect(avl).toHaveAttribute('aria-pressed', 'false')
  })

  it('cambiar de materia por el selector desmarca el atajo y limpia el tema', async () => {
    const user = userEvent.setup()
    await renderForm()
    const avl = await screen.findByRole('button', { name: /Árboles AVL/ })
    await user.click(avl)
    await screen.findByRole('option', { name: 'Grafos' })
    expect(avl).toHaveAttribute('aria-pressed', 'true')

    await user.selectOptions(screen.getByLabelText(/^Materia/), 's2')
    await screen.findByRole('option', { name: 'Enrutamiento' })

    expect(avl).toHaveAttribute('aria-pressed', 'false')
    expect(screen.getByLabelText(/^Tema/)).toHaveValue('')
  })

  it('elegir "Crear tema nuevo" desmarca el atajo y deshabilita Empezar', async () => {
    const user = userEvent.setup()
    await renderForm()
    const avl = await screen.findByRole('button', { name: /Árboles AVL/ })
    await user.click(avl)
    await screen.findByRole('option', { name: 'Grafos' })

    await user.selectOptions(screen.getByLabelText(/^Tema/), screen.getByRole('option', { name: /Crear tema nuevo/ }))

    expect(avl).toHaveAttribute('aria-pressed', 'false')
    expect(screen.getByRole('button', { name: /Elige tema para empezar/ })).toBeDisabled()
  })

  it('crear tema con nombre vacío o solo espacios: el botón está deshabilitado y no llama a la API', async () => {
    const user = userEvent.setup()
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    await user.selectOptions(screen.getByLabelText(/^Tema/), screen.getByRole('option', { name: /Crear tema nuevo/ }))

    const boton = screen.getByRole('button', { name: /Escribe un nombre para crear/ })
    expect(boton).toBeDisabled()
    await user.type(screen.getByPlaceholderText(/tema nuevo/i), '   ')
    expect(screen.getByRole('button', { name: /Escribe un nombre para crear/ })).toBeDisabled()
    await user.click(screen.getByRole('button', { name: /Escribe un nombre para crear/ }))
    expect(createTopicMock).not.toHaveBeenCalled()
  })

  it('crear tema recorta los espacios del nombre y lo deja elegido', async () => {
    const user = userEvent.setup()
    createTopicMock.mockResolvedValue({ id: 't9', name: 'Heaps' })
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    await user.selectOptions(screen.getByLabelText(/^Tema/), screen.getByRole('option', { name: /Crear tema nuevo/ }))
    await user.type(screen.getByPlaceholderText(/tema nuevo/i), '  Heaps  ')
    await user.click(screen.getByRole('button', { name: /Crear tema/ }))

    expect(createTopicMock).toHaveBeenCalledWith('s1', { name: 'Heaps' })
    expect(await screen.findByLabelText(/^Tema/)).toHaveValue('t9')
  })

  it('si crear el tema falla, se muestra el error y sigue abierto el campo para reintentar', async () => {
    const user = userEvent.setup()
    createTopicMock.mockRejectedValue(new Error('boom'))
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    await user.selectOptions(screen.getByLabelText(/^Tema/), screen.getByRole('option', { name: /Crear tema nuevo/ }))
    await user.type(screen.getByPlaceholderText(/tema nuevo/i), 'Heaps')
    await user.click(screen.getByRole('button', { name: /Crear tema/ }))

    expect(await screen.findByText(/\S/, { selector: '.error' })).toBeInTheDocument()
    expect(screen.getByPlaceholderText(/tema nuevo/i)).toHaveValue('Heaps')
  })

  it('cambiar de materia mientras se está creando un tema cierra el campo de creación', async () => {
    const user = userEvent.setup()
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    await user.selectOptions(screen.getByLabelText(/^Tema/), screen.getByRole('option', { name: /Crear tema nuevo/ }))
    expect(screen.getByPlaceholderText(/tema nuevo/i)).toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText(/^Materia/), 's2')
    expect(screen.queryByPlaceholderText(/tema nuevo/i)).not.toBeInTheDocument()
  })

  // BUG DOCUMENTADO: la carga de temas por materia no descarta respuestas viejas. Si se cambia de
  // materia mientras vuela la petición de la anterior, la tardía pisa la lista de temas de la actual
  // (el selector muestra temas de OTRA materia y se podría empezar una sesión con un tema ajeno).
  // `it.fails` pasa a rojo cuando se corrija (entonces cambiarlo a `it`).
  it.fails('BUG: la respuesta tardía de temas de la materia anterior no debería pisar los de la actual', async () => {
    const user = userEvent.setup()
    let resolverLenta!: (v: { id: string; name: string }[]) => void
    getTopicsMock.mockImplementation((id: string) =>
      id === 's1' ? new Promise((r) => { resolverLenta = r }) : Promise.resolve(TEMAS[id]))
    await renderForm()

    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await user.selectOptions(screen.getByLabelText(/^Materia/), 's2')
    await screen.findByRole('option', { name: 'Enrutamiento' })

    await act(async () => { resolverLenta(TEMAS.s1) })
    expect(screen.queryByRole('option', { name: 'Grafos' })).toBeNull()
  })
})
