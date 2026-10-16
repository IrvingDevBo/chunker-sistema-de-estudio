import { describe, expect, it } from 'vitest'
import { resolveInitialTheme } from './theme'

// Escenarios de la spec "Tema inicial según la preferencia del sistema" y
// "Cambiar y recordar el tema": la preferencia guardada manda; sin ella, el sistema.
describe('resolveInitialTheme', () => {
  it('sin preferencia guardada y sistema en claro devuelve claro', () => {
    expect(resolveInitialTheme(null, true)).toBe('light')
  })

  it('sin preferencia guardada y sistema en oscuro devuelve oscuro', () => {
    expect(resolveInitialTheme(null, false)).toBe('dark')
  })

  it('con preferencia guardada la respeta aunque el sistema diga lo contrario', () => {
    expect(resolveInitialTheme('dark', true)).toBe('dark')
    expect(resolveInitialTheme('light', false)).toBe('light')
  })

  it('ignora un valor guardado inválido y cae al sistema', () => {
    expect(resolveInitialTheme('violeta', true)).toBe('light')
  })

  it('trata cadena vacía y mayúsculas como inválidos (cae al sistema)', () => {
    expect(resolveInitialTheme('', true)).toBe('light')
    expect(resolveInitialTheme('', false)).toBe('dark')
    expect(resolveInitialTheme('DARK', true)).toBe('light')
    expect(resolveInitialTheme('Light', false)).toBe('dark')
  })
})
