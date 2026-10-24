// Atajos de teclado del repaso (change polish-ui-and-ux, spec review-session, design D5).
import { renderHook } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { useReviewShortcuts } from './useReviewShortcuts'

function setup(revealed: boolean) {
  const onReveal = vi.fn()
  const onGrade = vi.fn()
  renderHook(() => useReviewShortcuts({ revealed, onReveal, onGrade }))
  return { onReveal, onGrade }
}

describe('useReviewShortcuts', () => {
  it('Espacio revela la respuesta cuando está oculta', async () => {
    const { onReveal } = setup(false)
    await userEvent.keyboard(' ')
    expect(onReveal).toHaveBeenCalledTimes(1)
  })

  it('Enter revela la respuesta cuando está oculta', async () => {
    const { onReveal } = setup(false)
    await userEvent.keyboard('{Enter}')
    expect(onReveal).toHaveBeenCalledTimes(1)
  })

  it('Espacio no hace scroll de la página (preventDefault)', () => {
    setup(false)
    const event = new KeyboardEvent('keydown', { key: ' ', cancelable: true })
    window.dispatchEvent(event)
    expect(event.defaultPrevented).toBe(true)
  })

  it('con la respuesta revelada, 1–4 califican como otraVez, dificil, bien y facil', async () => {
    const { onGrade, onReveal } = setup(true)
    await userEvent.keyboard('1234')
    expect(onGrade.mock.calls.map((c) => c[0])).toEqual(['otraVez', 'dificil', 'bien', 'facil'])
    expect(onReveal).not.toHaveBeenCalled()
  })

  it('antes de revelar, 1–4 no califican', async () => {
    const { onGrade } = setup(false)
    await userEvent.keyboard('1234')
    expect(onGrade).not.toHaveBeenCalled()
  })

  it('con la respuesta revelada, Espacio/Enter no vuelven a revelar', async () => {
    const { onReveal } = setup(true)
    await userEvent.keyboard(' {Enter}')
    expect(onReveal).not.toHaveBeenCalled()
  })

  it('no se dispara con el foco en un campo de texto', async () => {
    const { onGrade, onReveal } = setup(true)
    const input = document.createElement('input')
    document.body.appendChild(input)
    input.focus()
    await userEvent.keyboard('1 ')
    expect(onGrade).not.toHaveBeenCalled()
    expect(onReveal).not.toHaveBeenCalled()
    input.remove()
  })

  it('no se dispara con modificadores (Ctrl, Alt, Meta)', async () => {
    const { onGrade, onReveal } = setup(true)
    await userEvent.keyboard('{Control>}1{/Control}{Alt>}2{/Alt}{Meta>}3{/Meta}')
    expect(onGrade).not.toHaveBeenCalled()
    expect(onReveal).not.toHaveBeenCalled()
  })
})

// change polish-header-and-vocabulary, tarea 6.4 (D9): la repetición de una tecla mantenida se ignora.
describe('useReviewShortcuts: tecla mantenida', () => {
  it('mantener la tecla 3 con la respuesta revelada califica una sola vez', () => {
    const { onGrade } = setup(true)
    window.dispatchEvent(new KeyboardEvent('keydown', { key: '3' }))
    window.dispatchEvent(new KeyboardEvent('keydown', { key: '3', repeat: true }))
    window.dispatchEvent(new KeyboardEvent('keydown', { key: '3', repeat: true }))
    expect(onGrade).toHaveBeenCalledTimes(1)
  })

  it('mantener Espacio sin revelar revela una sola vez', () => {
    const { onReveal } = setup(false)
    window.dispatchEvent(new KeyboardEvent('keydown', { key: ' ' }))
    window.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', repeat: true }))
    expect(onReveal).toHaveBeenCalledTimes(1)
  })
})
