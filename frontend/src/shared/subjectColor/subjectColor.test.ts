import { describe, expect, it } from 'vitest'
import { SUBJECT_PRESETS, DEFAULT_SUBJECT_COLOR, nearestPreset } from './subjectColor'

// Escenarios de la spec "Colores existentes mapeados al preset más cercano".
describe('nearestPreset', () => {
  it('tiene los 7 presets Okabe-Ito', () => {
    expect(SUBJECT_PRESETS.map((p) => p.hex)).toEqual([
      '#E69F00', '#56B4E9', '#009E73', '#F0E442', '#0072B2', '#D55E00', '#CC79A7',
    ])
  })

  it('un color igual a un preset devuelve ese preset (sin importar mayúsculas)', () => {
    expect(nearestPreset('#009e73')).toBe('#009E73')
    expect(nearestPreset('#CC79A7')).toBe('#CC79A7')
  })

  it('un hex arbitrario devuelve el preset más cercano en RGB', () => {
    expect(nearestPreset('#ff0000')).toBe('#D55E00') // rojo puro -> bermellón
    expect(nearestPreset('#0000ff')).toBe('#0072B2') // azul puro -> azul
    expect(nearestPreset('#7c3aed')).toBe('#CC79A7') // violeta viejo por defecto -> rosa
  })

  it('acepta hex corto', () => {
    expect(nearestPreset('#0f0')).toBe('#009E73')
  })

  it('null, undefined o inválido devuelven el color por defecto', () => {
    expect(nearestPreset(null)).toBe(DEFAULT_SUBJECT_COLOR)
    expect(nearestPreset(undefined)).toBe(DEFAULT_SUBJECT_COLOR)
    expect(nearestPreset('azul')).toBe(DEFAULT_SUBJECT_COLOR)
    expect(nearestPreset('#12')).toBe(DEFAULT_SUBJECT_COLOR)
  })

  it('hex corto en mayúsculas y con espacios alrededor se interpreta', () => {
    expect(nearestPreset('#0F0')).toBe('#009E73')
    expect(nearestPreset('  #009E73  ')).toBe('#009E73')
  })

  it('inválidos varios devuelven el defecto', () => {
    for (const c of ['', '009E73', '#abcd', '#abcde', '#ggg', '#gggggg', '#009E73FF']) {
      expect(nearestPreset(c)).toBe(DEFAULT_SUBJECT_COLOR)
    }
  })

  it('negro y blanco mapean a algún preset válido', () => {
    const hexes = SUBJECT_PRESETS.map((p) => p.hex)
    expect(hexes).toContain(nearestPreset('#000'))
    expect(hexes).toContain(nearestPreset('#fff'))
  })
})
