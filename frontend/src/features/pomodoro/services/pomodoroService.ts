import { axiosClient } from '../../../shared/api/axiosClient'
import type { BreakSuggestion, Distraction, PomodoroSession, StartPomodoro } from './../types'

export const pomodoroService = {
  start: async (data: StartPomodoro): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>('/pomodoros', data)
    return res.data
  },

  /**
   * Cierra el ciclo. Fase 7.3: manda las duraciones REALES medidas (segundos).
   * El cuerpo es opcional en el backend, así que mandarlas no rompe nada.
   */
  complete: async (
    id: string,
    // Fase 8.2: en modo trabajo viajan también el cierre (logrado + bitácora).
    reales?: { actualFocusSec?: number; actualNotesSec?: number; achieved?: boolean; journal?: string },
  ): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>(`/pomodoros/${id}/complete`, reales ?? {})
    return res.data
  },

  /**
   * Fase 7.4: cuánto descanso toca por lo trabajado (tabla Flowtime).
   * Se CONSULTA al backend en vez de duplicar la tabla en el frontend: así
   * existe una sola vez (en CalculadoraDescanso).
   */
  getDescanso: async (workedSec: number): Promise<BreakSuggestion> => {
    const res = await axiosClient.get<BreakSuggestion>('/pomodoros/descanso', {
      params: { workedSec },
    })
    return res.data
  },

  addDistraction: async (sessionId: string, text: string): Promise<Distraction> => {
    const res = await axiosClient.post<Distraction>(
      `/pomodoros/${sessionId}/distractions`,
      { text },
    )
    return res.data
  },
}
