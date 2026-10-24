import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreatePlanItem, DailyPlan } from '../types'

/**
 * Servicio del planner. Los GET devuelven 204 (sin cuerpo) cuando no hay plan;
 * axios entrega `data` vacío, así que se normaliza a `null`.
 */
export const plansService = {
  getToday: async (): Promise<DailyPlan | null> => {
    const res = await axiosClient.get<DailyPlan | ''>('/plans/today')
    return res.status === 204 || !res.data ? null : (res.data as DailyPlan)
  },

  getByDate: async (date: string): Promise<DailyPlan | null> => {
    const res = await axiosClient.get<DailyPlan | ''>('/plans', { params: { date } })
    return res.status === 204 || !res.data ? null : (res.data as DailyPlan)
  },

  create: async (date: string, items: CreatePlanItem[]): Promise<DailyPlan> => {
    const res = await axiosClient.post<DailyPlan>('/plans', { date, items })
    return res.data
  },

  update: async (id: string, items: CreatePlanItem[]): Promise<DailyPlan> => {
    const res = await axiosClient.put<DailyPlan>(`/plans/${id}`, { items })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/plans/${id}`)
  },
}
// La clave "AAAA-MM-DD" del día local vive ahora en shared/dates (localDateKey):
// un único punto de verdad para fechas (polish-ui-and-ux, design D2).
