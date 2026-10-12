import { axiosClient } from '../../../shared/api/axiosClient'

export interface MateriaStats {
  materia: string
  color: string | null
  pomodoros: number
}

/** Espejo de StatsDto: el seguimiento del PRD §5.7. */
export interface Stats {
  rachaDias: number
  pomodorosHoy: number
  pomodorosSemana: number
  totalNotas: number
  totalTarjetas: number
  repasosPendientes: number
  repasosHechosHoy: number
  porMateria: MateriaStats[]
}

export const statsService = {
  get: async (): Promise<Stats> => {
    const res = await axiosClient.get<Stats>('/stats')
    return res.data
  },
}
