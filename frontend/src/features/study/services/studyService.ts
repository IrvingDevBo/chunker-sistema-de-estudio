import { axiosClient } from '../../../shared/api/axiosClient'
import type {
  HardStartTopic,
  InterleavedSession,
  NotasSinTarjetas,
  TarjetaReportada,
} from '../types'

export const studyService = {
  /** Temas ordenados por dificultad desc (hard-start, 5.4b). */
  getHardStart: async (): Promise<HardStartTopic[]> => {
    const res = await axiosClient.get<HardStartTopic[]>('/study/hard-start')
    return res.data
  },

  /** Sesión intercalada (5.4c). Sin temas → el backend sugiere. */
  getInterleaved: async (temaIds: string[]): Promise<InterleavedSession> => {
    const res = await axiosClient.get<InterleavedSession>('/study/interleaved', {
      params: temaIds.length > 0 ? { topics: temaIds.join(',') } : undefined,
    })
    return res.data
  },

  /** 11.1: notas que se escribieron y nunca se convirtieron en tarjetas. */
  getNotasSinTarjetas: async (): Promise<NotasSinTarjetas> => {
    const res = await axiosClient.get<NotasSinTarjetas>('/study/notas-sin-tarjetas')
    return res.data
  },

  /** 11.3: tarjetas marcadas como problemáticas y todavía sin editar. */
  getTarjetasReportadas: async (): Promise<TarjetaReportada[]> => {
    const res = await axiosClient.get<TarjetaReportada[]>('/study/tarjetas-reportadas')
    return res.data
  },
}
