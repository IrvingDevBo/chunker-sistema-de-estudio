// Tecla mantenida en los atajos del repaso (pasada independiente del tester, modo B;
// change polish-header-and-vocabulary, D9).
// QUÉ: `repeat` con cada tecla de calificación (1-4), con Enter, con repeat sin keydown previo,
// y la secuencia soltar-y-volver-a-pulsar.
// POR QUÉ: el filtro debe ser por evento (event.repeat), no por tecla ni con memoria: una segunda
// pulsación real (nueva) siempre debe contar; una repetición automática nunca.
import { fireEvent, renderHook } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { useReviewShortcuts } from './useReviewShortcuts'

function montar(revealed: boolean) {
  const onReveal = vi.fn()
  const onGrade = vi.fn()
  renderHook(() => useReviewShortcuts({ revealed, onReveal, onGrade }))
  return { onReveal, onGrade }
}

describe('useReviewShortcuts: repeat', () => {
  it.each(['1', '2', '3', '4'])('mantener la tecla %s califica una sola vez', (tecla) => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: tecla })
    fireEvent.keyDown(window, { key: tecla, repeat: true })
    fireEvent.keyDown(window, { key: tecla, repeat: true })
    expect(onGrade).toHaveBeenCalledTimes(1)
  })

  it('mantener Enter sin revelar revela una sola vez', () => {
    const { onReveal } = montar(false)
    fireEvent.keyDown(window, { key: 'Enter' })
    fireEvent.keyDown(window, { key: 'Enter', repeat: true })
    expect(onReveal).toHaveBeenCalledTimes(1)
  })

  it('soltar y volver a pulsar (nuevo keydown con repeat=false) cuenta como otra calificación', () => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: '3' })
    fireEvent.keyDown(window, { key: '3', repeat: true })
    fireEvent.keyUp(window, { key: '3' })
    fireEvent.keyDown(window, { key: '3' })
    expect(onGrade).toHaveBeenCalledTimes(2)
  })

  it('un keydown con repeat=true sin pulsación previa se ignora (no hay memoria de la tecla)', () => {
    const { onGrade, onReveal } = montar(true)
    fireEvent.keyDown(window, { key: '2', repeat: true })
    fireEvent.keyDown(window, { key: ' ', repeat: true })
    expect(onGrade).not.toHaveBeenCalled()
    expect(onReveal).not.toHaveBeenCalled()
  })

  it('el repeat de una tecla no bloquea una tecla distinta pulsada de verdad entre medias', () => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: '3' })
    fireEvent.keyDown(window, { key: '3', repeat: true })
    fireEvent.keyDown(window, { key: '4' })
    expect(onGrade.mock.calls.map((c) => c[0])).toEqual(['bien', 'facil'])
  })

  it('repeat con Ctrl pulsado tampoco hace nada (ambos filtros conviven)', () => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: '3', ctrlKey: true, repeat: true })
    expect(onGrade).not.toHaveBeenCalled()
  })
})
