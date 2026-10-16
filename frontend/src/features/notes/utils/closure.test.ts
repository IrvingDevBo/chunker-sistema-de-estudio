// Tests (change ui-hub-jerarquia-y-cierre-guiado, grupos 8 y 9): lógica pura de
// cierre por nota, conteo por tema y parser del lote `pregunta :: respuesta`.
import { describe, expect, it } from 'vitest'
import { noteStages, topicClosureLabel, parseCardLines } from './closure'

describe('noteStages — pipeline por nota (8.3)', () => {
  it('una nota sin tarjetas deja la etapa de tarjetas pendiente', () => {
    const etapas = noteStages({ cards: 0 })
    expect(etapas.map((e) => e.key)).toEqual(['estudiada', 'nota', 'tarjetas'])
    expect(etapas.find((e) => e.key === 'tarjetas')?.done).toBe(false)
    expect(etapas.find((e) => e.key === 'nota')?.done).toBe(true)
  })

  it('una nota con tarjetas tiene todas las etapas hechas', () => {
    expect(noteStages({ cards: 3 }).every((e) => e.done)).toBe(true)
  })
})

describe('topicClosureLabel — conteo por tema (8.3)', () => {
  it('cuenta notas y las sin cerrar', () => {
    expect(topicClosureLabel([{ cards: 0 }, { cards: 2 }, { cards: 0 }])).toBe('3 notas · 2 sin cerrar')
  })
  it('singular y sin pendientes', () => {
    expect(topicClosureLabel([{ cards: 1 }])).toBe('1 nota · 0 sin cerrar')
  })
  it('tema sin notas devuelve null (nada que mostrar)', () => {
    expect(topicClosureLabel([])).toBeNull()
  })
})

describe('parseCardLines — lote pregunta :: respuesta (9.1)', () => {
  it('interpreta cada línea válida', () => {
    const r = parseCardLines('¿Qué es X? :: Una cosa\n¿Y Z? :: Otra')
    expect(r.cards).toEqual([
      { question: '¿Qué es X?', answer: 'Una cosa' },
      { question: '¿Y Z?', answer: 'Otra' },
    ])
    expect(r.invalid).toEqual([])
  })
  it('señala inválida la línea sin :: y no la crea', () => {
    const r = parseCardLines('bien :: ok\nsin separador')
    expect(r.cards).toHaveLength(1)
    expect(r.invalid).toEqual([{ line: 2, text: 'sin separador' }])
  })
  it('señala inválida la línea con pregunta o respuesta vacía', () => {
    const r = parseCardLines(' :: algo\npreg :: ')
    expect(r.cards).toEqual([])
    expect(r.invalid.map((i) => i.line)).toEqual([1, 2])
  })
  it('ignora líneas en blanco y parte en el primer ::', () => {
    const r = parseCardLines('\nstd :: vector :: x\n\n')
    expect(r.cards).toEqual([{ question: 'std', answer: 'vector :: x' }])
  })
})
