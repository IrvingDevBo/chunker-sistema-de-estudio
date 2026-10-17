// Tests (ROJO antes del código) de las decisiones puras de la tarea 3.9:
// qué pantalla mostrar según lo que devuelve el servidor en /pendiente y en /resume.
// Por qué funciones puras: estas son las ramas de decisión con más lógica de esta
// tarea; probarlas sin React ni red es más barato y más confiable que un test de UI.
import { describe, expect, it } from 'vitest'
import { evaluarPendienteServidor, evaluarReanudacion } from './pendingFlow'
import type { PomodoroSession } from './types'

function sesion(parcial: Partial<PomodoroSession>): PomodoroSession {
  return {
    id: 'sesion-servidor-1',
    subjectId: 'materia-1',
    topicId: 'tema-1',
    focusPhaseMin: 25,
    notesPhaseMin: 5,
    offScreenPhaseMin: 3,
    startedAt: new Date().toISOString(),
    completedAt: null,
    mode: 'Temporizador',
    actualFocusSec: null,
    actualNotesSec: null,
    suggestedBreakMin: null,
    status: 'EnCurso',
    pausedAt: null,
    ...parcial,
  }
}

describe('evaluarPendienteServidor', () => {
  it('devuelve "nada" cuando el servidor no tiene ningún ciclo activo', () => {
    expect(evaluarPendienteServidor(null, 'sesion-local-1')).toEqual({ tipo: 'nada' })
  })

  it('devuelve "pendienteDeCierre" si el servidor tiene un PendienteDeCierre, aunque el local sea otro', () => {
    const servidor = sesion({ status: 'PendienteDeCierre' })
    expect(evaluarPendienteServidor(servidor, 'otra-sesion-local')).toEqual({
      tipo: 'pendienteDeCierre',
      sesion: servidor,
    })
  })

  it('devuelve "coincide" si el servidor está EnCurso y el sessionId local es el mismo', () => {
    const servidor = sesion({ status: 'EnCurso', id: 'sesion-local-1' })
    expect(evaluarPendienteServidor(servidor, 'sesion-local-1')).toEqual({ tipo: 'coincide' })
  })

  it('devuelve "coincide" si el servidor está Pausado y el sessionId local es el mismo', () => {
    const servidor = sesion({ status: 'Pausado', id: 'sesion-local-1' })
    expect(evaluarPendienteServidor(servidor, 'sesion-local-1')).toEqual({ tipo: 'coincide' })
  })

  it('devuelve "conflicto" si el servidor está EnCurso pero el sessionId local es distinto', () => {
    const servidor = sesion({ status: 'EnCurso', id: 'sesion-servidor-1' })
    expect(evaluarPendienteServidor(servidor, 'otra-sesion-local')).toEqual({
      tipo: 'conflicto',
      sesion: servidor,
    })
  })

  it('devuelve "conflicto" si el servidor está EnCurso y no hay NADA en localStorage', () => {
    const servidor = sesion({ status: 'EnCurso' })
    expect(evaluarPendienteServidor(servidor, undefined)).toEqual({
      tipo: 'conflicto',
      sesion: servidor,
    })
  })
})

describe('evaluarReanudacion', () => {
  it('devuelve "reanudado" cuando /resume responde EnCurso (no venció el límite)', () => {
    expect(evaluarReanudacion(sesion({ status: 'EnCurso' }))).toBe('reanudado')
  })

  it('devuelve "pendienteDeCierre" cuando /resume responde PendienteDeCierre (venció el límite)', () => {
    expect(evaluarReanudacion(sesion({ status: 'PendienteDeCierre' }))).toBe('pendienteDeCierre')
  })
})
