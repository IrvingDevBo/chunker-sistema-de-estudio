// quitar-fricciones-diarias (spec study-session-setup): el formulario llega con materia y
// tema ya elegidos desde un enlace, sin arrancar solo; un tema ajeno a la materia se ignora.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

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
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: {
    getBySubject: vi.fn((subjectId: string) =>
      Promise.resolve(
        subjectId === 's1'
          ? [{ id: 't1', name: 'Árboles AVL' }, { id: 't2', name: 'Grafos' }]
          : [{ id: 't3', name: 'Enrutamiento' }],
      ),
    ),
  },
}))
vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: vi.fn(() => Promise.resolve([])) },
}))

beforeEach(() => localStorage.clear())

async function renderForm(props: { subjectIdInicial?: string; topicIdInitial?: string }) {
  const { SetupForm } = await import('./SetupForm')
  const onEmpezar = vi.fn()
  render(
    <MemoryRouter>
      <SetupForm onEmpezar={onEmpezar} {...props} />
    </MemoryRouter>,
  )
  return onEmpezar
}

describe('SetupForm — prellenado desde un enlace', () => {
  it('con materia y tema válidos muestra los dos elegidos y no arranca', async () => {
    const onEmpezar = await renderForm({ subjectIdInicial: 's1', topicIdInitial: 't2' })

    await vi.waitFor(() => expect(screen.getByLabelText(/^Tema/)).toHaveValue('t2'))
    expect(screen.getByLabelText(/^Materia/)).toHaveValue('s1')
    expect(onEmpezar).not.toHaveBeenCalled()
  })

  it('con un tema que no es de la materia, deja la materia y el tema vacío', async () => {
    await renderForm({ subjectIdInicial: 's1', topicIdInitial: 't3' })

    expect(await screen.findByRole('option', { name: 'Grafos' })).toBeInTheDocument()
    expect(screen.getByLabelText(/^Materia/)).toHaveValue('s1')
    expect(screen.getByLabelText(/^Tema/)).toHaveValue('')
  })
})
