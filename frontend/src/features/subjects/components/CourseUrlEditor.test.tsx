// Tests del editor de URL del curso de la materia (change add-vault-export, tarea 6.2).
// Verifican que la URL se muestra, se guarda enviando el resto de la materia intacto y que
// vaciarla envía cadena vacía (el backend la interpreta como "borrar").
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

const update = vi.fn()

vi.mock('../services/subjectsService', () => ({
  subjectsService: { update: (...a: unknown[]) => update(...a) },
}))

const materia: Subject = {
  id: 's1', name: '[TEST] Materia', description: 'desc', color: '#123456', createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional', courseUrl: 'https://curso.test/previa',
}

beforeEach(() => {
  update.mockReset()
})

describe('CourseUrlEditor (6.2)', () => {
  it('muestra la URL actual de la materia', async () => {
    const { CourseUrlEditor } = await import('./CourseUrlEditor')
    render(<CourseUrlEditor materia={materia} onCambio={vi.fn()} />)
    expect(screen.getByLabelText('URL del curso')).toHaveValue('https://curso.test/previa')
  })

  it('guardar envía la nueva URL y conserva nombre, descripción, color y tipo', async () => {
    const { CourseUrlEditor } = await import('./CourseUrlEditor')
    const user = userEvent.setup()
    const actualizada = { ...materia, courseUrl: 'https://curso.test/nueva' }
    update.mockResolvedValue(actualizada)
    const onCambio = vi.fn()
    render(<CourseUrlEditor materia={materia} onCambio={onCambio} />)

    const campo = screen.getByLabelText('URL del curso')
    await user.clear(campo)
    await user.type(campo, 'https://curso.test/nueva')
    await user.click(screen.getByRole('button', { name: 'Guardar URL del curso' }))

    expect(update).toHaveBeenCalledWith('s1', {
      name: '[TEST] Materia', description: 'desc', color: '#123456', type: 'Estudio',
      courseUrl: 'https://curso.test/nueva',
    })
    expect(onCambio).toHaveBeenCalledWith(actualizada)
  })

  it('vaciar el campo envía cadena vacía para borrar la URL', async () => {
    const { CourseUrlEditor } = await import('./CourseUrlEditor')
    const user = userEvent.setup()
    update.mockResolvedValue({ ...materia, courseUrl: null })
    render(<CourseUrlEditor materia={materia} onCambio={vi.fn()} />)

    await user.clear(screen.getByLabelText('URL del curso'))
    await user.click(screen.getByRole('button', { name: 'Guardar URL del curso' }))

    expect(update).toHaveBeenCalledWith('s1', expect.objectContaining({ courseUrl: '' }))
  })
})
