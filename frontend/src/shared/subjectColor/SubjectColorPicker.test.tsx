import { describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { SubjectColorPicker } from './SubjectColorPicker'
import { SUBJECT_PRESETS } from './subjectColor'

// Escenario "Elegir el color de una materia": solo los 7 presets, sin hex libre.
describe('SubjectColorPicker', () => {
  it('ofrece exactamente 7 botones y ningún input de color libre', () => {
    const { container } = render(<SubjectColorPicker value="#009E73" onChange={() => {}} />)
    expect(screen.getAllByRole('button')).toHaveLength(7)
    expect(container.querySelector('input[type="color"]')).toBeNull()
  })

  it('marca como presionado solo el preset elegido', () => {
    render(<SubjectColorPicker value="#0072B2" onChange={() => {}} />)
    expect(screen.getByRole('button', { name: /Azul/ })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('button', { name: /Rosa/ })).toHaveAttribute('aria-pressed', 'false')
  })

  it('al hacer clic llama onChange con el hex del preset', async () => {
    const onChange = vi.fn()
    render(<SubjectColorPicker value="#009E73" onChange={onChange} />)
    await userEvent.click(screen.getByRole('button', { name: /Rosa/ }))
    expect(onChange).toHaveBeenCalledWith(SUBJECT_PRESETS[6].hex)
  })

  it('marca el preset aunque el value venga en minúsculas', () => {
    render(<SubjectColorPicker value="#0072b2" onChange={() => {}} />)
    expect(screen.getByRole('button', { name: /Azul/ })).toHaveAttribute('aria-pressed', 'true')
  })

  it('con un value fuera de los presets ninguno queda presionado', () => {
    render(<SubjectColorPicker value="#123456" onChange={() => {}} />)
    const pressed = screen.getAllByRole('button').filter((b) => b.getAttribute('aria-pressed') === 'true')
    expect(pressed).toHaveLength(0)
  })

  it('hacer clic en el preset ya elegido vuelve a llamar onChange con ese hex', async () => {
    const onChange = vi.fn()
    render(<SubjectColorPicker value="#009E73" onChange={onChange} />)
    await userEvent.click(screen.getByRole('button', { name: /Verde/ }))
    expect(onChange).toHaveBeenCalledWith('#009E73')
  })
})
