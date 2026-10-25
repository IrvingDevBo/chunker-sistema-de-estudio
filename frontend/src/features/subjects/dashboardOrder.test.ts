// Tarea 10.5 (B3, spec subject-study-ui, "Orden del hub por urgencia"): una opcional con reviewsDue > 0
// se ordena junto a las aTiempo, y una pausada va al final. Función pura.
import { describe, expect, it } from 'vitest'
import { ordenarPorUrgencia, rangoDeOrden } from './dashboardOrder'
import type { Subject } from './types'

function materia(parcial: Partial<Subject> & { id: string }): Subject {
  return {
    name: parcial.id, description: null, color: null, createdAt: '2026-01-01T00:00:00Z', type: 'Estudio',
    reviewsDue: 0, nextReview: null, reviewUrgency: 'aTiempo', ...parcial,
  } as Subject
}

describe('dashboardOrder (10.5)', () => {
  it('ordena vencido antes que aTiempo antes que opcional', () => {
    const items = [
      materia({ id: 'opc', reviewUrgency: 'opcional' }),
      materia({ id: 'venc', reviewUrgency: 'vencido' }),
      materia({ id: 'ok', reviewUrgency: 'aTiempo' }),
    ]
    expect(ordenarPorUrgencia(items).map((s) => s.id)).toEqual(['venc', 'ok', 'opc'])
  })

  it('una opcional con repasos para hoy se ordena como aTiempo (no al final)', () => {
    const opcionalConHoy = materia({ id: 'opc-hoy', reviewUrgency: 'opcional', reviewsDue: 3 })
    const opcionalSinHoy = materia({ id: 'opc-no', reviewUrgency: 'opcional', reviewsDue: 0 })
    const aTiempo = materia({ id: 'ok', reviewUrgency: 'aTiempo' })

    const orden = ordenarPorUrgencia([opcionalSinHoy, aTiempo, opcionalConHoy]).map((s) => s.id)

    // La opcional con repasos hoy queda junto a la aTiempo, antes de la opcional sin repasos.
    expect(orden.indexOf('opc-hoy')).toBeLessThan(orden.indexOf('opc-no'))
    expect(rangoDeOrden(opcionalConHoy)).toBe(rangoDeOrden(aTiempo))
  })

  it('una materia en pausa va al final, aunque su urgencia sea vencido', () => {
    const pausada = materia({ id: 'pausa', reviewUrgency: 'vencido', reviewsDue: 5, pausedAt: '2026-11-01T00:00:00Z' })
    const activa = materia({ id: 'activa', reviewUrgency: 'opcional', reviewsDue: 0 })

    expect(ordenarPorUrgencia([pausada, activa]).map((s) => s.id)).toEqual(['activa', 'pausa'])
  })
})
