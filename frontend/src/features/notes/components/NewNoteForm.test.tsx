// Test de "+ Nueva nota" directo en un tema (9.3): POST /notes vía notesService.create.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

const createMock = vi.fn((d: { topicId: string; title: string; body: string }) =>
  Promise.resolve({ id: 'nueva', ...d, cards: 0 }))
vi.mock('../services/notesService', () => ({ notesService: { create: (d: never) => createMock(d) } }))

describe('NewNoteForm — nueva nota fuera del pomodoro (9.3)', () => {
  it('crea la nota en el tema y avisa para poder crear sus tarjetas', async () => {
    const { NewNoteForm } = await import('./NewNoteForm')
    const onCreada = vi.fn()
    const user = userEvent.setup()
    render(<NewNoteForm topicId="t1" onCreada={onCreada} />)
    expect(screen.queryByLabelText('Título')).toBeNull() // colapsado
    await user.click(screen.getByRole('button', { name: '+ Nueva nota' }))
    await user.type(screen.getByLabelText('Título'), 'TEST Mi nota')
    await user.type(screen.getByLabelText('Texto'), 'Cuerpo')
    await user.click(screen.getByRole('button', { name: 'Crear nota' }))
    expect(createMock).toHaveBeenCalledWith({ topicId: 't1', title: 'TEST Mi nota', body: 'Cuerpo' })
    expect(onCreada).toHaveBeenCalledWith(expect.objectContaining({ id: 'nueva' }))
  })
})
