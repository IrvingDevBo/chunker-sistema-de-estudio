// Change flujos-diarios-completos, tarea 10.1 (spec app-navigation, D10): el parámetro `returnTo` solo acepta rutas
// internas. Cualquier otra cosa (URL externa, protocolo, vacío, ausente) lleva al tablero.
import { describe, expect, it } from 'vitest'
import { safeReturnPath } from './safeReturnPath'

describe('safeReturnPath (D10)', () => {
  it('acepta una ruta interna', () => {
    expect(safeReturnPath('/estudiar')).toBe('/estudiar')
  })

  it('acepta una ruta interna con parámetros', () => {
    expect(safeReturnPath('/biblioteca?note=1')).toBe('/biblioteca?note=1')
  })

  it.each([
    ['URL externa', 'https://ejemplo.com'],
    ['protocolo relativo', '//ejemplo.com'],
    ['barra invertida', '/\\ejemplo.com'],
    ['javascript:', 'javascript:alert(1)'],
    ['cadena vacía', ''],
    ['solo espacios', '   '],
    ['sin barra inicial', 'estudiar'],
    ['con salto de línea', '/estudiar\n//ejemplo.com'],
    ['con tabulador', '/\t/ejemplo.com'],
  ])('rechaza %s y lleva al tablero', (_nombre, valor) => {
    expect(safeReturnPath(valor)).toBe('/')
  })

  it('rechaza null y undefined', () => {
    expect(safeReturnPath(null)).toBe('/')
    expect(safeReturnPath(undefined)).toBe('/')
  })
})
