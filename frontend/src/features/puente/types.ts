/** Espejos del contrato del puente (Fase 10). Ver CONTRATO-PUENTE.md. */

export type TipoSugerencia = 'repaso' | 'temaDificil' | 'pendiente' | 'estimadoSinConsumir'
export type UrgenciaSugerencia = 'vencido' | 'aTiempo' | 'opcional'

export interface EvidenciaMateria {
  materiaId: string
  materia: string
  tipoMateria: 'Estudio' | 'Trabajo'
  bloques: number
  minutosFocoReal: number
  /** Solo en materias de tipo Trabajo; null en Estudio. */
  bloquesLogrados: number | null
  objetivo: string | null
}

export interface Evidencia {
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
  porMateria: EvidenciaMateria[]
}

/** De dónde salió el tiempo por tarjeta: `derivado` de tu historial o `respaldo` genérico. */
export interface VelocidadRepaso {
  segundosPorTarjeta: number
  muestras: number
  origen: 'derivado' | 'respaldo'
}

export interface SugerenciaItem {
  tipo: TipoSugerencia
  titulo: string
  materiaId: string | null
  materia: string | null
  tipoMateria: string | null
  temaId: string | null
  tema: string | null
  minutosEstimados: number | null
  urgencia: UrgenciaSugerencia
  descartable: boolean
  tecnica: string
  /** Texto ya redactado: se MUESTRA tal cual, no se interpreta. */
  motivo: string
}

export interface Sugerencias {
  fecha: string
  minutosTotales: number
  velocidadRepaso: VelocidadRepaso
  items: SugerenciaItem[]
}

export interface Puente {
  generadoEn: string
  version: string
  evidencia: Evidencia | null
  sugerencias: Sugerencias | null
}
