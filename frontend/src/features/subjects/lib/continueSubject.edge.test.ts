// Pasada independiente (modo B): bordes de pickContinueSubject (empates, fechas nulas/vacías).
import { describe, expect, it } from 'vitest'
import type { Subject } from '../types'
import { pickContinueSubject } from './continueSubject'

const base: Subject = {
  id: 'x', name: 'X', description: null, color: null, createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional',
}

describe('pickContinueSubject — casos borde', () => {
  it('con empate exacto de lastActivity conserva la primera (orden estable)', () => {
    const a = { ...base, id: 'a', lastActivity: '2026-10-10T10:00:00Z' }
    const b = { ...base, id: 'b', lastActivity: '2026-10-10T10:00:00Z' }
    expect(pickContinueSubject([a, b])).toEqual({ kind: 'continue', subject: a })
    expect(pickContinueSubject([b, a])).toEqual({ kind: 'continue', subject: b })
  })

  it('una única materia con actividad se elige aunque sea la última de la lista', () => {
    const sin = { ...base, id: 'sin', lastActivity: null }
    const con = { ...base, id: 'con', lastActivity: '2020-01-01T00:00:00Z' }
    expect(pickContinueSubject([sin, sin, con])).toEqual({ kind: 'continue', subject: con })
  })

  it('lastActivity vacío o undefined cuenta como "sin actividad"', () => {
    const vacia = { ...base, id: 'v', lastActivity: '' }
    const undef = { ...base, id: 'u' }
    expect(pickContinueSubject([vacia, undef])).toEqual({ kind: 'choose' })
  })

  it('compara por instante, no por texto (distinto huso en el ISO)', () => {
    // 10:00-03:00 == 13:00Z, posterior a 12:00Z aunque el texto "10:00" sea menor.
    const a = { ...base, id: 'a', lastActivity: '2026-10-10T12:00:00Z' }
    const b = { ...base, id: 'b', lastActivity: '2026-10-10T10:00:00-03:00' }
    expect(pickContinueSubject([a, b])).toEqual({ kind: 'continue', subject: b })
  })

  it('no muta la lista recibida', () => {
    const lista = [
      { ...base, id: 'a', lastActivity: '2026-10-01T00:00:00Z' },
      { ...base, id: 'b', lastActivity: '2026-10-02T00:00:00Z' },
    ]
    const copia = structuredClone(lista)
    pickContinueSubject(lista)
    expect(lista).toEqual(copia)
  })
})
