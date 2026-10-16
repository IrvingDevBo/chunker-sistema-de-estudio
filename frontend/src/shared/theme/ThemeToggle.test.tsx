import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ThemeProvider } from './ThemeContext'
import { ThemeToggle } from './ThemeToggle'
import { THEME_STORAGE_KEY } from './theme'

// Escenario "Cambiar y recordar el tema": el alternador cambia data-theme y persiste.
describe('ThemeToggle', () => {
  beforeEach(() => {
    localStorage.clear()
    document.documentElement.removeAttribute('data-theme')
    // jsdom no trae matchMedia: sistema en oscuro por defecto.
    window.matchMedia = ((query: string) => ({ matches: false, media: query })) as unknown as typeof window.matchMedia
  })

  it('alterna data-theme de oscuro a claro y lo guarda en localStorage', async () => {
    render(<ThemeProvider><ThemeToggle /></ThemeProvider>)
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark')

    await userEvent.click(screen.getByRole('button'))

    expect(document.documentElement.getAttribute('data-theme')).toBe('light')
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe('light')
  })

  it('vuelve a oscuro al alternar de nuevo', async () => {
    localStorage.setItem(THEME_STORAGE_KEY, 'light')
    render(<ThemeProvider><ThemeToggle /></ThemeProvider>)
    expect(document.documentElement.getAttribute('data-theme')).toBe('light')

    await userEvent.click(screen.getByRole('button'))

    expect(document.documentElement.getAttribute('data-theme')).toBe('dark')
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe('dark')
  })

  describe('localStorage inválido o no disponible', () => {
    afterEach(() => vi.restoreAllMocks())

    it('valor guardado inválido cae al sistema (claro)', () => {
      localStorage.setItem(THEME_STORAGE_KEY, 'violeta')
      window.matchMedia = ((q: string) => ({ matches: true, media: q })) as unknown as typeof window.matchMedia
      render(<ThemeProvider><ThemeToggle /></ThemeProvider>)
      expect(document.documentElement.getAttribute('data-theme')).toBe('light')
    })

    it('si getItem lanza, no rompe y usa el sistema', () => {
      vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('bloqueado') })
      render(<ThemeProvider><ThemeToggle /></ThemeProvider>)
      expect(document.documentElement.getAttribute('data-theme')).toBe('dark')
    })

    it('si setItem lanza, el cambio igual se aplica en la sesión', async () => {
      vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('cuota') })
      render(<ThemeProvider><ThemeToggle /></ThemeProvider>)
      await userEvent.click(screen.getByRole('button'))
      expect(document.documentElement.getAttribute('data-theme')).toBe('light')
    })

    it('sin matchMedia usa oscuro', () => {
      ;(window as unknown as { matchMedia: unknown }).matchMedia = undefined
      render(<ThemeProvider><ThemeToggle /></ThemeProvider>)
      expect(document.documentElement.getAttribute('data-theme')).toBe('dark')
    })
  })
})
