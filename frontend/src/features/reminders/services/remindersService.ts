import { axiosClient } from '../../../shared/api/axiosClient'
import type { Reminder, TipoRecordatorio } from '../types'

export const remindersService = {
  getAll: async (): Promise<Reminder[]> => {
    const res = await axiosClient.get<Reminder[]>('/reminders')
    return res.data
  },

  create: async (tipo: TipoRecordatorio, hora: string, activo: boolean): Promise<Reminder> => {
    const res = await axiosClient.post<Reminder>('/reminders', { tipo, hora, activo })
    return res.data
  },

  update: async (id: string, hora: string, activo: boolean): Promise<Reminder> => {
    const res = await axiosClient.put<Reminder>(`/reminders/${id}`, { hora, activo })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/reminders/${id}`)
  },
}
