/** Espejos del contrato del puente (Fase 10). Ver CONTRATO-PUENTE.md. */

export type SuggestionType = 'repaso' | 'temaDificil' | 'pendiente' | 'estimadoSinConsumir'
export type SuggestionUrgency = 'vencido' | 'aTiempo' | 'opcional'

export interface EvidenceSubject {
  materiaId: string
  materia: string
  tipoMateria: 'Estudio' | 'Trabajo'
  bloques: number
  minutosFocoReal: number
  /** Solo en materias de tipo Trabajo; null en Estudio. */
  bloquesLogrados: number | null
  objetivo: string | null
}

export interface Evidence {
  fecha: string
  pomodorosCompletados: number
  pomodorosAbandonados: number
  minutosFocoReal: number
  minutosNotasReal: number
  tarjetasRepasadas: number
  porCalificacion: Record<string, number>
  pendientesResueltos: number
  pendientesAbiertos: number
  rondasCerradas: number
  porMateria: EvidenceSubject[]
}

/** De dónde salió el tiempo por tarjeta: `derivado` de tu historial o `respaldo` genérico. */
export interface ReviewSpeed {
  segundosPorTarjeta: number
  muestras: number
  origen: 'derivado' | 'respaldo'
}

export interface SuggestionItem {
  tipo: SuggestionType
  titulo: string
  materiaId: string | null
  materia: string | null
  tipoMateria: string | null
  temaId: string | null
  tema: string | null
  minutosEstimados: number | null
  urgencia: SuggestionUrgency
  descartable: boolean
  tecnica: string
  /** Texto ya redactado: se MUESTRA tal cual, no se interpreta. */
  motivo: string
}

export interface Suggestions {
  fecha: string
  minutosTotales: number
  velocidadRepaso: ReviewSpeed
  items: SuggestionItem[]
}

export interface Bridge {
  generadoEn: string
  version: string
  evidencia: Evidence | null
  sugerencias: Suggestions | null
}
