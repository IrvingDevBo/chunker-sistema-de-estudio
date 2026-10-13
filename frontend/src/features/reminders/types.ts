/** Espejo de ReminderDto (Fase 5.2). */
export type ReminderType = 'RepasoNocturno' | 'SesionDiaria'

export interface Reminder {
  id: string
  type: ReminderType
  time: string // "HH:mm"
  isActive: boolean
}
