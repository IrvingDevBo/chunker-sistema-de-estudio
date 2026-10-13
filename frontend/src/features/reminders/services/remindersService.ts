import { axiosClient } from '../../../shared/api/axiosClient'
import type { Reminder, ReminderType } from '../types'

export const remindersService = {
  getAll: async (): Promise<Reminder[]> => {
    const res = await axiosClient.get<Reminder[]>('/reminders')
    return res.data
  },

  create: async (type: ReminderType, time: string, isActive: boolean): Promise<Reminder> => {
    const res = await axiosClient.post<Reminder>('/reminders', { type, time, isActive })
    return res.data
  },

  update: async (id: string, time: string, isActive: boolean): Promise<Reminder> => {
    const res = await axiosClient.put<Reminder>(`/reminders/${id}`, { time, isActive })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/reminders/${id}`)
  },
}
