/**
 * Niveles del mapa de tarjetas (D4, flujos-diarios-completos). Orden = el de los grupos en la vista por tema, de más
 * a menos falladas. Los textos son LITERALES de `design.md` ("Textos del mapa de tarjetas"): no se reformulan.
 * Cada nivel se distingue por su marca de forma además del color (se lee en escala de grises); solo `Remembered`
 * usa verde, y ningún nivel se llama "dominada" ni lleva ✓.
 */
export interface CardLevelInfo {
  level: string
  mark: string
  label: string
  /** Explicación de una frase, al pasar el puntero o tocar la marca. */
  explanation: string
  /** Clase CSS del color del nivel. */
  tone: string
}

export const CARD_LEVELS: CardLevelInfo[] = [
  { level: 'Failed3', mark: '!!!', label: 'Fallada 3+', tone: 'nivel-fallada3', explanation: 'Fallaste 3 o más veces desde que la editaste. Puede estar mal formulada.' },
  { level: 'Failed2', mark: '!!', label: 'Fallada 2', tone: 'nivel-fallada2', explanation: 'Fallaste 2 veces desde que la editaste.' },
  { level: 'Failed1', mark: '!', label: 'Fallada 1', tone: 'nivel-fallada1', explanation: 'Fallaste 1 vez desde que la editaste.' },
  { level: 'Due', mark: '~', label: 'Toca repasar', tone: 'nivel-vencida', explanation: 'Aprobada y le toca repasar hoy: el repaso espaciado te la pide.' },
  { level: 'Unpracticed', mark: '?', label: 'Sin practicar', tone: 'nivel-sin-practicar', explanation: 'Todavía no la intentaste desde que la creaste o la editaste.' },
  { level: 'InProgress', mark: '.', label: 'En camino', tone: 'nivel-en-camino', explanation: 'Tiene aciertos, pero pocos o muy recientes para contar como recuerdo.' },
  { level: 'Remembered', mark: '+', label: 'La recuerdas', tone: 'nivel-recordada', explanation: '3 aciertos en 2 días distintos, el último hace más de un día. Se pierde si fallas, si la editas o cuando le toca repasar.' },
]

/** Nivel de una tarjeta; si el servidor no lo trae (versión vieja), se trata como "Sin practicar". */
export function infoDeNivel(level?: string | null): CardLevelInfo {
  return CARD_LEVELS.find((l) => l.level === level) ?? CARD_LEVELS[4]
}

export const CONSEJO_PRACTICA =
  'Practicar es intentar recordar antes de ver. Empieza por las que fallas: releer lo que ya sabes se siente bien, pero no fija.'

export const EXPLICACION_NIVELES =
  'Los niveles describen lo que pasó, no prometen lo que recordarás. Por eso el verde se gana con aciertos espaciados y se pierde con el tiempo.'
