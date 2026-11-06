// Change flujos-diarios-completos, tarea 9.3 (spec pomodoro, "La pestaña indica que hay un foco en marcha", D15):
// en foco el título es "Foco · Chunker" con un ícono propio; en pausa, "En pausa · Chunker" con un ícono atenuado. El
// título nunca lleva números. Al terminar o desmontar se restauran el título y el ícono originales.
import { renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { useTabIndicator } from './useTabIndicator'

const TITULO = 'Chunker — estudia como aprende tu cerebro'

function icono(): string | null {
  return document.querySelector<HTMLLinkElement>('link[rel~="icon"]')?.getAttribute('href') ?? null
}

beforeEach(() => {
  document.head.innerHTML = '<link rel="icon" type="image/svg+xml" href="/favicon.svg" />'
  document.title = TITULO
})
afterEach(() => {
  document.head.innerHTML = ''
})

describe('useTabIndicator (D15)', () => {
  it('en foco: título "Foco · Chunker" e ícono de foco', () => {
    renderHook(() => useTabIndicator('foco'))
    expect(document.title).toBe('Foco · Chunker')
    expect(icono()).toBe('/favicon-focus.svg')
  })

  it('en pausa: título "En pausa · Chunker" e ícono atenuado', () => {
    renderHook(() => useTabIndicator('pausado'))
    expect(document.title).toBe('En pausa · Chunker')
    expect(icono()).toBe('/favicon-paused.svg')
  })

  it('el título nunca contiene dígitos', () => {
    const { rerender } = renderHook(({ fase }) => useTabIndicator(fase), { initialProps: { fase: 'foco' } })
    expect(document.title).not.toMatch(/\d/)
    rerender({ fase: 'pausado' })
    expect(document.title).not.toMatch(/\d/)
  })

  it('pasar de foco a pausa cambia título e ícono', () => {
    const { rerender } = renderHook(({ fase }) => useTabIndicator(fase), { initialProps: { fase: 'foco' } })
    rerender({ fase: 'pausado' })
    expect(document.title).toBe('En pausa · Chunker')
    expect(icono()).toBe('/favicon-paused.svg')
  })

  it('al pasar a "terminado" restaura el título y el ícono originales', () => {
    const { rerender } = renderHook(({ fase }) => useTabIndicator(fase), { initialProps: { fase: 'foco' } })
    rerender({ fase: 'terminado' })
    expect(document.title).toBe(TITULO)
    expect(icono()).toBe('/favicon.svg')
  })

  it('al desmontar restaura el título y el ícono originales', () => {
    const { unmount } = renderHook(() => useTabIndicator('foco'))
    unmount()
    expect(document.title).toBe(TITULO)
    expect(icono()).toBe('/favicon.svg')
  })

  it('en otras fases (notas, descanso) no toca la pestaña', () => {
    renderHook(() => useTabIndicator('notas'))
    expect(document.title).toBe(TITULO)
    expect(icono()).toBe('/favicon.svg')
  })

  it('sin fase (null) no toca la pestaña', () => {
    renderHook(() => useTabIndicator(null))
    expect(document.title).toBe(TITULO)
  })
})
