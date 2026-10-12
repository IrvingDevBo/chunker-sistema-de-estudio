/** Espejo de ReminderDto (Fase 5.2). */
export type TipoRecordatorio = 'RepasoNocturno' | 'SesionDiaria'

export interface Reminder {
  id: string
  tipo: TipoRecordatorio
  hora: string // "HH:mm"
  activo: boolean
}
