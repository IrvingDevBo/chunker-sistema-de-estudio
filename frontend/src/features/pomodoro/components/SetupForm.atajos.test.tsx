// polish-ui-and-ux, grupo 6 (spec study-session-setup): atajos con su materia, atajo elegido
// marcado (derivado, sin estado propio) y crear tema como opción del selector.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const createTopicMock = vi.fn()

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
    getBySubject: vi.fn((subjectId: string) =>
      Promise.resolve(
        subjectId === 's1'
          ? [
              { id: 't1', name: 'Árboles AVL' },
              { id: 't2', name: 'Grafos' },
            ]
          : [{ id: 't3', name: 'Enrutamiento' }],
      ),
    ),
    create: (...args: unknown[]) => createTopicMock(...args),
  },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: vi.fn(() => Promise.resolve([])) },
}))

beforeEach(() => {
  createTopicMock.mockReset()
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

describe('SetupForm — atajos y creación de tema (study-session-setup)', () => {
  it('[TEST] cada atajo muestra el nombre de su materia', async () => {
    await renderForm()
    const avl = await screen.findByRole('button', { name: /Árboles AVL/ })
    const redes = await screen.findByRole('button', { name: /Enrutamiento/ })
    expect(avl).toHaveTextContent('[TEST] Algoritmos')
    expect(redes).toHaveTextContent('[TEST] Redes')
  })

  it('[TEST] el atajo elegido queda marcado y se desmarca al cambiar el tema por el selector', async () => {
    const user = userEvent.setup()
    await renderForm()
    const avl = await screen.findByRole('button', { name: /Árboles AVL/ })
    expect(avl).toHaveAttribute('aria-pressed', 'false')
    await user.click(avl)
    expect(await screen.findByRole('option', { name: 'Grafos' })).toBeInTheDocument()
    expect(avl).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByLabelText(/^Tema/)).toHaveValue('t1')

    await user.selectOptions(screen.getByLabelText(/^Tema/), 't2')
    expect(avl).toHaveAttribute('aria-pressed', 'false')
  })

  it('[TEST] sin intención de crear no hay campo de nombre de tema', async () => {
    const user = userEvent.setup()
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    expect(screen.queryByPlaceholderText(/tema nuevo/i)).not.toBeInTheDocument()
  })

  it('[TEST] crear tema es una opción del selector y deja el tema elegido', async () => {
    const user = userEvent.setup()
    createTopicMock.mockResolvedValue({ id: 't9', name: 'Heaps' })
    await renderForm()
    await user.selectOptions(await screen.findByLabelText(/^Materia/), 's1')
    await screen.findByRole('option', { name: 'Grafos' })
    await user.selectOptions(screen.getByLabelText(/^Tema/), screen.getByRole('option', { name: /Crear tema nuevo/ }))
    // Gramática: "Nombre del tema nuevo", no "Nombre de el tema nuevo".
    const campo = screen.getByPlaceholderText(/tema nuevo/i)
    expect(campo).toHaveAttribute('placeholder', 'Nombre del tema nuevo')
    await user.type(campo, 'Heaps')
    await user.click(screen.getByRole('button', { name: /Crear tema/ }))

    expect(createTopicMock).toHaveBeenCalledWith('s1', { name: 'Heaps' })
    expect(await screen.findByLabelText(/^Tema/)).toHaveValue('t9')
    expect(screen.queryByPlaceholderText(/tema nuevo/i)).not.toBeInTheDocument()
  })
})
