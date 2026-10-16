/**
 * Lógica PURA del cierre de notas y del lote de tarjetas (grupos 8 y 9).
 *
 * CONCEPTO (LHTL / SDD): el estado de cierre se expresa como ETAPAS de lo que
 * falta cerrar, nunca como barra ni porcentaje. POR QUÉ: un % de avance premia
 * "llenar la barra" (ilusión de competencia, ficha 14); decir "pendiente" solo
 * señala el siguiente paso real: crear las tarjetas para recuperar de memoria.
 */

export interface NoteStage {
  key: 'estudiada' | 'nota' | 'tarjetas'
  label: string
  done: boolean
}

/**
 * Etapas de una nota. Toda nota existente nace de un estudio (o fue cargada a
 * mano, que equivale a estudio offline) y tiene texto; lo único que varía es si
 * ya tiene tarjetas. Recibe solo lo que necesita (`cards`) para ser trivial de probar.
 */
export function noteStages(note: { cards: number }): NoteStage[] {
  return [
    { key: 'estudiada', label: 'estudiada', done: true },
    { key: 'nota', label: 'nota', done: true },
    { key: 'tarjetas', label: note.cards > 0 ? 'tarjetas' : 'tarjetas pendientes', done: note.cards > 0 },
  ]
}

/** "N notas · M sin cerrar" para un tema; null si no tiene notas. Sin % ni barra. */
export function topicClosureLabel(notes: { cards: number }[]): string | null {
  if (notes.length === 0) return null
  const sinCerrar = notes.filter((n) => n.cards === 0).length
  return `${notes.length} ${notes.length === 1 ? 'nota' : 'notas'} · ${sinCerrar} sin cerrar`
}

export interface ParsedCardLines {
  cards: { question: string; answer: string }[]
  invalid: { line: number; text: string }[]
}

/**
 * Parser del lote `pregunta :: respuesta` (una por línea). Parte en el PRIMER
 * `::` (las respuestas técnicas pueden contener `std::vector`). Las líneas sin
 * separador o con un lado vacío se devuelven como inválidas y NO se crean.
 * POR QUÉ el preview: revisar antes de guardar es un chequeo de calidad de las
 * tarjetas (ficha de autoría de preguntas) y evita crear basura sin querer.
 */
export function parseCardLines(text: string): ParsedCardLines {
  const cards: ParsedCardLines['cards'] = []
  const invalid: ParsedCardLines['invalid'] = []
  text.split(/\r?\n/).forEach((raw, i) => {
    const line = raw.trim()
    if (line === '') return
    const at = line.indexOf('::')
    const question = at >= 0 ? line.slice(0, at).trim() : ''
    const answer = at >= 0 ? line.slice(at + 2).trim() : ''
    if (at < 0 || !question || !answer) invalid.push({ line: i + 1, text: line })
    else cards.push({ question, answer })
  })
  return { cards, invalid }
}
