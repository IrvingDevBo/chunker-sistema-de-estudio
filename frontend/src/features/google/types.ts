/** Espejos de los DTOs del puente con Google Calendar (Fase 9). */

export interface GoogleStatus {
  /** ¿Hay credenciales de OAuth puestas en el servidor? Si no, la integración no está disponible. */
  configured: boolean
  /** ¿Ya autorizaste una cuenta? */
  connected: boolean
  email: string | null
  /** Casilla del envío automático nocturno (por defecto apagada). */
  nightlyDispatch: boolean
}

export interface SyncSummary {
  created: number
  updated: number
  deleted: number
}
