/** Espejo de los DTOs del planner (Fase 5.3). */
export interface PlanItem {
  id: string
  text: string
  subjectId: string | null
  subjectName: string | null
  topicId: string | null
  topicName: string | null
}

export interface DailyPlan {
  id: string
  date: string // "YYYY-MM-DD"
  items: PlanItem[]
}

/** Entrada de un ítem al crear/editar (solo ids, sin nombres). */
export interface CreatePlanItem {
  text: string
  subjectId: string | null
  topicId: string | null
}
