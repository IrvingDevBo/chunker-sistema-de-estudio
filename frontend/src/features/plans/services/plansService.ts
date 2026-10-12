import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreatePlanItem, PlanDiario } from '../types'

/**
 * Servicio del planner. Los GET devuelven 204 (sin cuerpo) cuando no hay plan;
 * axios entrega `data` vacío, así que se normaliza a `null`.
 */
export const plansService = {
  getToday: async (): Promise<PlanDiario | null> => {
    const res = await axiosClient.get<PlanDiario | ''>('/plans/today')
    return res.status === 204 || !res.data ? null : (res.data as PlanDiario)
  },

  getByFecha: async (fecha: string): Promise<PlanDiario | null> => {
    const res = await axiosClient.get<PlanDiario | ''>('/plans', { params: { fecha } })
    return res.status === 204 || !res.data ? null : (res.data as PlanDiario)
  },

  create: async (fecha: string, items: CreatePlanItem[]): Promise<PlanDiario> => {
    const res = await axiosClient.post<PlanDiario>('/plans', { fecha, items })
    return res.data
  },

  update: async (id: string, items: CreatePlanItem[]): Promise<PlanDiario> => {
    const res = await axiosClient.put<PlanDiario>(`/plans/${id}`, { items })
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/plans/${id}`)
  },
}

/** Fecha local "YYYY-MM-DD" desplazada `dias` (0 = hoy, 1 = mañana). */
export function fechaLocal(dias = 0): string {
  const d = new Date()
  d.setDate(d.getDate() + dias)
  // toLocaleDateString con formato ISO manual para evitar el corrimiento de
  // zona horaria que introduce toISOString() (que trabaja en UTC).
  const y = d.getFullYear()
  const m = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${y}-${m}-${day}`
}
