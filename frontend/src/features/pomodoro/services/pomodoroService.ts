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

  /**
   * Tarea 3.9: pausa SUAVE de un ciclo en curso (distinta de cancelar: el
   * ciclo sigue vivo). El DTO que vuelve ya trae `status: "Pausado"`.
   */
  pause: async (id: string): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>(`/pomodoros/${id}/pause`)
    return res.data
  },

  /**
   * Reanuda un ciclo pausado. Si venció el límite de pausa en el servidor, el
   * DTO vuelve con `status: "PendienteDeCierre"` en vez de "EnCurso": quien
   * llama debe mirar ese campo para decidir si retoma el timer o manda al
   * usuario a resolver el pendiente (ver `evaluarReanudacion` en pendingFlow.ts).
   */
  resume: async (id: string): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>(`/pomodoros/${id}/resume`)
    return res.data
  },

  /**
   * Salida de EMERGENCIA: termina el ciclo YA (desde EnCurso o Pausado) sin
   * perder el foco ya hecho. El bloque queda `PendienteDeCierre`.
   */
  terminate: async (id: string): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>(`/pomodoros/${id}/terminate`)
    return res.data
  },

  /**
   * G4: cancelar el foco lo cierra en el servidor (estado `Cancelado`, no
   * reanudable). Solo desde EnCurso o Pausado; cualquier otro estado da 409.
   */
  cancel: async (id: string): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>(`/pomodoros/${id}/cancel`)
    return res.data
  },

  /**
   * El ciclo activo más reciente del usuario (EnCurso/Pausado/PendienteDeCierre),
   * o `null` si no hay ninguno. El backend responde 204 sin cuerpo en ese caso:
   * con axios eso puede llegar como `res.data` vacío (`''`/`undefined`) en vez
   * de `null`, así que se normaliza explícitamente para que quien llama solo
   * tenga que chequear `=== null`.
   */
  getPendiente: async (): Promise<PomodoroSession | null> => {
    const res = await axiosClient.get<PomodoroSession>('/pomodoros/pendiente')
    if (res.status === 204 || !res.data) return null
    return res.data
  },

  /**
   * Resuelve un `PendienteDeCierre` SIN crear nota: el bloque queda
   * `Incompleto`. El camino "con nota" reusa `complete` (ya acepta resolver
   * un pendiente, no solo el cierre normal desde EnCurso).
   */
  closeWithoutNote: async (id: string): Promise<PomodoroSession> => {
    const res = await axiosClient.post<PomodoroSession>(`/pomodoros/${id}/close-without-note`)
    return res.data
  },
}
