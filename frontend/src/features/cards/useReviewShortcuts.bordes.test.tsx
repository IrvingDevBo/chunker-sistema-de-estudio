// Casos borde de los atajos del repaso (change polish-ui-and-ux, grupo 3, design D5).
import { fireEvent, renderHook } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { useReviewShortcuts } from './useReviewShortcuts'

function montar(revealed: boolean) {
  const onReveal = vi.fn()
  const onGrade = vi.fn()
  const r = renderHook((p: { revealed: boolean }) => useReviewShortcuts({ revealed: p.revealed, onReveal, onGrade }), {
    initialProps: { revealed },
  })
  return { onReveal, onGrade, ...r }
}

describe('useReviewShortcuts: bordes', () => {
  it('al desmontar el hook se quita el listener (no queda ningún atajo vivo)', async () => {
    const { onReveal, onGrade, unmount } = montar(true)
    unmount()
    await userEvent.keyboard('1 ')
    expect(onGrade).not.toHaveBeenCalled()
    expect(onReveal).not.toHaveBeenCalled()
  })

  it('al remontar con la respuesta ya revelada, 1-4 califican y solo una vez por tecla', async () => {
    const primero = montar(true)
    primero.unmount()
    const { onGrade } = montar(true)
    await userEvent.keyboard('3')
    expect(onGrade).toHaveBeenCalledTimes(1)
    expect(onGrade).toHaveBeenCalledWith('bien')
  })

  it('rerenderizar (revealed false -> true) no duplica listeners: una tecla, un disparo', async () => {
    const { onGrade, onReveal, rerender } = montar(false)
    await userEvent.keyboard(' ')
    rerender({ revealed: true })
    rerender({ revealed: true })
    await userEvent.keyboard('2')
    expect(onReveal).toHaveBeenCalledTimes(1)
    expect(onGrade).toHaveBeenCalledTimes(1)
    expect(onGrade).toHaveBeenCalledWith('dificil')
  })

  it('el teclado numérico (key "1" con code Numpad1) también califica', () => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: '1', code: 'Numpad1' })
    expect(onGrade).toHaveBeenCalledWith('otraVez')
  })

  it('Shift+1 produce "!" y no califica; teclas fuera de 1-4 (0, 5, a) tampoco', () => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: '!', shiftKey: true })
    for (const key of ['0', '5', 'a', 'A', 'Escape']) fireEvent.keyDown(window, { key })
    expect(onGrade).not.toHaveBeenCalled()
  })

  it.each(['TEXTAREA', 'SELECT', 'INPUT'])('no se dispara con el foco en un %s', (tag) => {
    const { onGrade, onReveal } = montar(false)
    const el = document.createElement(tag)
    document.body.appendChild(el)
    fireEvent.keyDown(el, { key: ' ' })
    fireEvent.keyDown(el, { key: 'Enter' })
    expect(onReveal).not.toHaveBeenCalled()
    expect(onGrade).not.toHaveBeenCalled()
    el.remove()
  })

  it('no se dispara en un elemento contentEditable', () => {
    const { onGrade, onReveal } = montar(true)
    const div = document.createElement('div')
    // jsdom no implementa isContentEditable: se define a mano para recorrer esa rama.
    Object.defineProperty(div, 'isContentEditable', { value: true })
    document.body.appendChild(div)
    fireEvent.keyDown(div, { key: '1' })
    fireEvent.keyDown(div, { key: ' ' })
    expect(onGrade).not.toHaveBeenCalled()
    expect(onReveal).not.toHaveBeenCalled()
    div.remove()
  })

  it('Enter sobre un botón enfocado lo deja a su activación nativa: el hook no revela ni cancela (no hay doble revelado)', () => {
    const { onReveal } = montar(false)
    const boton = document.createElement('button')
    document.body.appendChild(boton)
    boton.focus()
    const evento = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true })
    boton.dispatchEvent(evento)
    expect(onReveal).not.toHaveBeenCalled()
    expect(evento.defaultPrevented).toBe(false)
    boton.remove()
  })

  it.each([['summary', undefined], ['div', 'button'], ['div', 'link']])('ignora <%s role=%s>', (tag, role) => {
    const { onReveal } = montar(false)
    const el = document.createElement(tag)
    if (role) el.setAttribute('role', role)
    document.body.appendChild(el)
    fireEvent.keyDown(el, { key: 'Enter' })
    fireEvent.keyDown(el, { key: ' ' })
    expect(onReveal).not.toHaveBeenCalled()
    el.remove()
  })

  // BUG DOCUMENTADO (accesibilidad): con la respuesta oculta, Enter/Espacio se interceptan en
  // CUALQUIER elemento fuera de campos de texto, incluidos enlaces y botones ajenos al repaso
  // (la barra global, "Volver al tablero" cuando la cola está vacía). El usuario de teclado que
  // enfoca el enlace "Biblioteca" y pulsa Enter revela la tarjeta en vez de navegar.
  // CORREGIDO (polish-ui-and-ux): el hook ignora enlaces, botones, summary y role=button/link.
  it('Enter sobre un enlace ajeno NO revela ni cancela su activación', () => {
    const { onReveal } = montar(false)
    const enlace = document.createElement('a')
    enlace.href = '/biblioteca'
    document.body.appendChild(enlace)
    const evento = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true })
    enlace.dispatchEvent(evento)
    expect(onReveal).not.toHaveBeenCalled()
    expect(evento.defaultPrevented).toBe(false)
    enlace.remove()
  })

  // Repetición de tecla (mantener pulsada): hoy el hook no distingue event.repeat. Con la respuesta
  // revelada, mantener "3" dispara onGrade varias veces hasta que el padre re-renderiza; ReviewPage
  // lo protege con `enviando`, pero el hook por sí solo no. Se caracteriza el comportamiento actual.
  it('CARACTERIZACIÓN: una tecla mantenida (repeat) vuelve a llamar a onGrade mientras siga revelada', () => {
    const { onGrade } = montar(true)
    fireEvent.keyDown(window, { key: '3' })
    fireEvent.keyDown(window, { key: '3', repeat: true })
    expect(onGrade).toHaveBeenCalledTimes(2)
  })
})
