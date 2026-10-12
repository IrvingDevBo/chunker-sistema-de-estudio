import { axiosClient } from '../../../shared/api/axiosClient'
import type { CardLoteItem, CardLoteResult, CreateCardLote, SenalesDominio } from '../types'

/** Servicio de bancos de preguntas y señal de dominio (Fase 6.1 / 6.4). */
export const bancosService = {
  /** Carga masiva: crea la nota contenedora + sus tarjetas en el tema. */
  crearLote: async (topicId: string, dto: CreateCardLote): Promise<CardLoteResult> => {
    const res = await axiosClient.post<CardLoteResult>(`/topics/${topicId}/cards/lote`, dto)
    return res.data
  },

  /** Señal de rotación: temas dominados + tarjetas atascadas. */
  getDominio: async (): Promise<SenalesDominio> => {
    const res = await axiosClient.get<SenalesDominio>('/study/dominio')
    return res.data
  },
}

/**
 * Parsea el texto pegado al formato de tarjetas (Fase 6.1 + 7.5). Separadores:
 *   pregunta  ---  respuesta  [---  metáfora]  ===  siguiente…
 *
 * El TERCER segmento (metáfora) es OPCIONAL: dos segmentos siguen significando
 * "sin metáfora", así que todo lo pegado antes de la Fase 7 sigue funcionando.
 *
 * ⚠️ Por qué "---" y no "::" (que es lo que sugería el PRD): "::" es el
 * separador del formato de Obsidian y está PROHIBIDO en las preguntas (D-25);
 * además las respuestas técnicas sí lo contienen (`std::vector`, `Console::Write`),
 * así que usarlo aquí partiría mal cualquier respuesta con código C++/C#.
 *
 * El parseo ocurre en el FRONTEND (el backend recibe ya estructurado).
 */
export function parseBanco(texto: string): { tarjetas: CardLoteItem[]; errores: string[] } {
  const bloques = texto
    .split(/^===\s*$/m)
    .map((b) => b.trim())
    .filter((b) => b.length > 0)

  const tarjetas: CardLoteItem[] = []
  const errores: string[] = []

  bloques.forEach((bloque, i) => {
    const partes = bloque.split(/^---\s*$/m)
    if (partes.length < 2 || partes.length > 3) {
      errores.push(
        partes.length < 2
          ? `Tarjeta ${i + 1}: falta el separador "---" entre pregunta y respuesta.`
          : `Tarjeta ${i + 1}: demasiados separadores "---" (máximo: pregunta, respuesta y metáfora).`,
      )
      return
    }
    const pregunta = partes[0].trim()
    const respuesta = partes[1].trim()
    const metafora = partes[2]?.trim() || null
    if (!pregunta || !respuesta) {
      errores.push(`Tarjeta ${i + 1}: la pregunta o la respuesta está vacía.`)
      return
    }
    if (pregunta.includes('::')) {
      errores.push(`Tarjeta ${i + 1}: la pregunta no puede contener "::" (rompe el formato Obsidian).`)
      return
    }
    tarjetas.push({ pregunta, respuesta, metafora })
  })

  return { tarjetas, errores }
}

/**
 * Prompt listo para pegar a Claude en el chat: le pide devolver los sets ya en
 * el formato que este parser entiende. Mismo espíritu que el prompt Feynman
 * (5.1c): no se persiste, es un puente hacia la herramienta externa.
 */
export const PROMPT_BANCO =
  'Genérame un banco de preguntas de entrevista sobre el tema que te indique. ' +
  'Devuélvelo EXACTAMENTE en este formato de texto plano, sin numerar y sin markdown extra:\n\n' +
  'pregunta 1\n---\nrespuesta 1\n---\nmetáfora 1\n===\npregunta 2\n---\nrespuesta 2\n===\n\n' +
  'Reglas del formato:\n' +
  '- "---" separa pregunta / respuesta / metáfora; "===" separa una tarjeta de la siguiente.\n' +
  '- La METÁFORA es el tercer segmento y es OPCIONAL: si no aportas una buena, omítela ' +
  '(deja solo pregunta --- respuesta ===).\n' +
  '- La respuesta puede tener varias líneas e incluir bloques de código con ```csharp.\n' +
  '- No pongas "::" en las preguntas.\n\n' +
  'Para la metáfora: ancla el concepto a algo cotidiano y concreto, y explica el MECANISMO, ' +
  'no solo el nombre. Si la analogía tiene un límite donde deja de aplicar, dilo en media línea.'
