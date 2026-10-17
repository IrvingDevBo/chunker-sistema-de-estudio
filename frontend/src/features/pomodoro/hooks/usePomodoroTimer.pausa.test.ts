// Tests (ROJO antes del código) de pausar()/reanudar() — tarea 3.9.
// CONCEPTO: el timer es "basado en timestamps" (ver cabecera de usePomodoroTimer.ts):
// pausar y reanudar deben manipular `phaseStartMs` con cuidado para no perder ni
// duplicar el tiempo de foco ya transcurrido. Se prueba con el hook real (no una
// función pura) porque la lógica vive repartida entre dos callbacks que comparten
// estado — pero sin montar ningún componente visual.
import { act, renderHook } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { usePomodoroTimer } from './usePomodoroTimer'

function estadoBase() {
  return {
    sessionId: 's1',
    subjectId: 'sub1',
    subjectName: '[TEST] Materia',
    topicId: 'top1',
    topicName: '[TEST] Tema',
    focusMin: 25,
    notesMin: 5,
    offScreenMin: 5,
    sound: false,
    mode: 'Temporizador' as const,
    isWork: false,
  }
}

describe('usePomodoroTimer — pausar/reanudar', () => {
  beforeEach(() => {
    localStorage.clear()
    vi.useRealTimers()
  })

  it('pausar() cambia la fase a "pausado" y guarda el foco acumulado hasta ese instante', () => {
    vi.useFakeTimers()
    const { result } = renderHook(() => usePomodoroTimer())
    act(() => result.current.iniciar(estadoBase()))

    const inicioMs = result.current.estado!.phaseStartMs
    vi.setSystemTime(inicioMs + 2000) // 2s de foco antes de pausar

    act(() => result.current.pausar())

    expect(result.current.estado?.phase).toBe('pausado')
    expect(result.current.estado?.focoAcumuladoSec).toBeGreaterThanOrEqual(2)
    vi.useRealTimers()
  })

  it('reanudar() vuelve a "foco" sin perder ni duplicar el tiempo acumulado antes de pausar', () => {
    vi.useFakeTimers()
    const { result } = renderHook(() => usePomodoroTimer())
    act(() => result.current.iniciar(estadoBase()))

    const inicioMs = result.current.estado!.phaseStartMs
    vi.setSystemTime(inicioMs + 5000) // 5s de foco antes de pausar
    act(() => result.current.pausar())

    vi.setSystemTime(inicioMs + 5000 + 60_000) // pasan 60s MIENTRAS está pausado
    act(() => result.current.reanudar())

    expect(result.current.estado?.phase).toBe('foco')
    // phaseStartMs debe quedar ~5s atrás de "ahora" (lo pausado NO cuenta como foco).
    const ahora = inicioMs + 5000 + 60_000
    expect(ahora - result.current.estado!.phaseStartMs).toBeCloseTo(5000, -2)
    expect(result.current.estado?.focoAcumuladoSec).toBeUndefined()
    vi.useRealTimers()
  })
})
