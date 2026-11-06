// Change flujos-diarios-completos, tarea 4.7 (D8): `completeCycle` envía al servidor el mismo cuerpo que enviaba
// StudyPage al terminar el descanso: duraciones reales y, en Trabajo, el cierre capturado.
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { PomodoroState } from '../types'

const complete = vi.fn((..._a: unknown[]) => Promise.resolve({}))
vi.mock('../services/pomodoroService', () => ({ pomodoroService: { complete: (...a: unknown[]) => complete(...a) } }))

const estado = {
  sessionId: 's1', subjectId: 'm', subjectName: 'M', topicId: 't', topicName: 'T', focusMin: 25, notesMin: 5,
  offScreenMin: 3, sound: false, mode: 'Temporizador', phase: 'sinPantalla', phaseStartMs: 0, completed: 0,
  notesSaved: 1, isWork: true, actualFocusSec: 1500, actualNotesSec: 300, achieved: true, journal: 'Avancé el login',
} as PomodoroState

beforeEach(() => complete.mockClear())

describe('completeCycle (D8)', () => {
  it('manda el mismo cuerpo que enviaba StudyPage', async () => {
    const { completeCycle } = await import('./completeCycle')
    await completeCycle(estado)
    expect(complete).toHaveBeenCalledWith('s1', {
      actualFocusSec: 1500, actualNotesSec: 300, achieved: true, journal: 'Avancé el login',
    })
  })
})
