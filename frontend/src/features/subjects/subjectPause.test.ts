// Tarea 11.6 (spec subject-pause, "Aviso para retomar"): desde la fecha de fin el tablero pregunta
// "¿Retomas {materia}?"; sin fecha y a los 30 días, un aviso suave. Función pura.
import { describe, expect, it } from 'vitest'
import { avisoPausa } from './subjectPause'
import type { Subject } from './types'

function materia(parcial: Partial<Subject>): Subject {
  return {
    id: 's1', name: 'C#', description: null, color: null, createdAt: '2026-01-01T00:00:00Z', type: 'Estudio',
    reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional', ...parcial,
  } as Subject
}

describe('avisoPausa (11.6)', () => {
  it('no hay aviso si la materia no está en pausa', () => {
    expect(avisoPausa(materia({}), new Date('2026-11-10'))).toBeNull()
  })

  it('desde la fecha de fin pregunta "¿Retomas {materia}?"', () => {
    const s = materia({ pausedAt: '2026-10-01T00:00:00Z', pauseUntil: '2026-11-05T00:00:00Z' })
    expect(avisoPausa(s, new Date('2026-11-05T00:00:00Z'))).toBe('¿Retomas C#?')
    // Antes de la fecha, sin aviso.
    expect(avisoPausa(s, new Date('2026-11-04T00:00:00Z'))).toBeNull()
  })

  it('sin fecha, a los 31 días avisa que la pausa se alarga', () => {
    const s = materia({ pausedAt: '2026-10-01T00:00:00Z' })
    expect(avisoPausa(s, new Date('2026-11-01T00:00:00Z'))).toMatch(/más de 30 días/)
    // A los 10 días, sin aviso.
    expect(avisoPausa(s, new Date('2026-10-11T00:00:00Z'))).toBeNull()
  })
})
