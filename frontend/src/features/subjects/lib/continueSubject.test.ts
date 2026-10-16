// Tarea 5.1 (ROJO): lógica pura de la "materia a continuar" del hub.
import { describe, expect, it } from 'vitest'
import type { Subject } from '../types'
import { pickContinueSubject } from './continueSubject'

const base: Subject = {
  id: 'x', name: 'X', description: null, color: null, createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional',
}

describe('pickContinueSubject', () => {
  it('devuelve la materia con lastActivity más reciente', () => {
    const a = { ...base, id: 'a', lastActivity: '2026-10-01T10:00:00Z' }
    const b = { ...base, id: 'b', lastActivity: '2026-10-10T10:00:00Z' }
    const c = { ...base, id: 'c', lastActivity: null }
    expect(pickContinueSubject([a, b, c])).toEqual({ kind: 'continue', subject: b })
  })

  it('si ninguna tiene actividad, devuelve el estado "elegir materia"', () => {
    expect(pickContinueSubject([{ ...base, id: 'a' }, { ...base, id: 'b', lastActivity: null }])).toEqual({ kind: 'choose' })
    expect(pickContinueSubject([])).toEqual({ kind: 'choose' })
  })
})
