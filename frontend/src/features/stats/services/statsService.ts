import { axiosClient } from '../../../shared/api/axiosClient'

export interface SubjectStats {
  subject: string
  color: string | null
  pomodoros: number
}

/** Espejo de StatsDto: el seguimiento del PRD §5.7. */
export interface Stats {
  streakDays: number
  pomodorosToday: number
  pomodorosThisWeek: number
  totalNotes: number
  totalCards: number
  pendingReviews: number
  reviewsDoneToday: number
  bySubject: SubjectStats[]
}

export const statsService = {
  get: async (): Promise<Stats> => {
    const res = await axiosClient.get<Stats>('/stats')
    return res.data
  },
}
