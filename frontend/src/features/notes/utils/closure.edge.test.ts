// Pasada independiente (modo B): bordes del parser del lote y del estado de cierre.
import { describe, expect, it } from 'vitest'
import { noteStages, parseCardLines, topicClosureLabel } from './closure'

describe('parseCardLines — casos borde', () => {
  it('texto vacío o solo espacios/saltos no produce tarjetas ni inválidas', () => {
    expect(parseCardLines('')).toEqual({ cards: [], invalid: [] })
    expect(parseCardLines('   \n\t\n  ')).toEqual({ cards: [], invalid: [] })
  })

  it('una línea que es solo "::" es inválida', () => {
    const r = parseCardLines('::')
    expect(r.cards).toEqual([])
    expect(r.invalid).toEqual([{ line: 1, text: '::' }])
  })

  it('respuesta vacía o solo espacios es inválida, aunque tenga ::', () => {
    const r = parseCardLines('¿P? ::\n¿Q? ::    ')
    expect(r.cards).toEqual([])
    expect(r.invalid.map((i) => i.line)).toEqual([1, 2])
  })

  it('múltiples :: parten en el primero y conservan el resto en la respuesta', () => {
    const r = parseCardLines('¿Operador? :: std::vector :: otro')
    expect(r.cards).toEqual([{ question: '¿Operador?', answer: 'std::vector :: otro' }])
  })

  it('"::" pegado sin espacios y con espacios/tabs alrededor se recorta', () => {
    const r = parseCardLines('a::b\n\t  c   ::   d  \t')
    expect(r.cards).toEqual([
      { question: 'a', answer: 'b' },
      { question: 'c', answer: 'd' },
    ])
  })

  it('numera las inválidas por la línea real del texto (con blancos intercalados)', () => {
    const r = parseCardLines('ok :: sí\n\n\nmala\n   \notra mala')
    expect(r.cards).toHaveLength(1)
    expect(r.invalid).toEqual([
      { line: 4, text: 'mala' },
      { line: 6, text: 'otra mala' },
    ])
  })

  it('acepta saltos CRLF sin dejar \\r en los textos', () => {
    const r = parseCardLines('a :: b\r\nc :: d\r\n')
    expect(r.cards).toEqual([
      { question: 'a', answer: 'b' },
      { question: 'c', answer: 'd' },
    ])
  })

  it('un solo ":" no cuenta como separador', () => {
    const r = parseCardLines('a : b')
    expect(r.cards).toEqual([])
    expect(r.invalid).toHaveLength(1)
  })

  it('mezcla válidas e inválidas: las válidas se crean y las inválidas se reportan aparte', () => {
    const r = parseCardLines('a :: b\nx\nc :: d')
    expect(r.cards.map((c) => c.question)).toEqual(['a', 'c'])
    expect(r.invalid).toEqual([{ line: 2, text: 'x' }])
  })
})

describe('noteStages / topicClosureLabel — casos borde', () => {
  it('el rótulo de tarjetas cambia entre "pendientes" y "tarjetas"', () => {
    expect(noteStages({ cards: 0 }).at(-1)?.label).toBe('tarjetas pendientes')
    expect(noteStages({ cards: 1 }).at(-1)?.label).toBe('tarjetas')
  })

  it('el conteo por tema nunca incluye % ni se vuelve negativo/NaN', () => {
    const l = topicClosureLabel([{ cards: 0 }, { cards: 0 }])
    expect(l).toBe('2 notas · 2 sin cerrar')
    expect(l).not.toMatch(/%|NaN|-\d/)
  })

  it('todas con tarjetas: "0 sin cerrar" (no desaparece)', () => {
    expect(topicClosureLabel([{ cards: 4 }, { cards: 1 }])).toBe('2 notas · 0 sin cerrar')
  })
})
