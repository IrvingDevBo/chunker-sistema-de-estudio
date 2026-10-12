/** Espejo de los DTOs del planner (Fase 5.3). */
export interface PlanItem {
  id: string
  texto: string
  subjectId: string | null
  subjectNombre: string | null
  topicId: string | null
  topicNombre: string | null
}

export interface PlanDiario {
  id: string
  fecha: string // "YYYY-MM-DD"
  items: PlanItem[]
}

/** Entrada de un ítem al crear/editar (solo ids, sin nombres). */
export interface CreatePlanItem {
  texto: string
  subjectId: string | null
  topicId: string | null
}
