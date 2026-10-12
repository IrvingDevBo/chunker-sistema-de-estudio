/** Espejos de los DTOs del puente con Google Calendar (Fase 9). */

export interface EstadoGoogle {
  /** ¿Hay credenciales de OAuth puestas en el servidor? Si no, la integración no está disponible. */
  configurado: boolean
  /** ¿Ya autorizaste una cuenta? */
  conectado: boolean
  email: string | null
  /** Casilla del envío automático nocturno (por defecto apagada). */
  envioNocturno: boolean
}

export interface ResumenSincronizacion {
  creados: number
  actualizados: number
  borrados: number
}
