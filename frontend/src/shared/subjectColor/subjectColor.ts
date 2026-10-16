import type React from 'react'
// Identidad de materia: presets Okabe-Ito + mapeo al preset más cercano.
//
// QUÉ: 7 colores fijos (paleta Okabe-Ito, pensada para ser distinguible con
// daltonismo; el negro queda fuera porque se pierde sobre fondo oscuro) y una
// función pura que lleva cualquier color guardado al preset más cercano en RGB.
// POR QUÉ: distinguir materias "de un vistazo" (señal visual estable ayuda a
// recordar el contexto) sin chocar con los colores de estado. El mapeo vive en
// el render, sin migrar la BD: las materias viejas con hex libre se ven bien
// y el cambio es reversible.

export interface SubjectPreset {
  hex: string
  name: string
}

export const SUBJECT_PRESETS: readonly SubjectPreset[] = [
  { hex: '#E69F00', name: 'Naranja' },
  { hex: '#56B4E9', name: 'Celeste' },
  { hex: '#009E73', name: 'Verde' },
  { hex: '#F0E442', name: 'Amarillo' },
  { hex: '#0072B2', name: 'Azul' },
  { hex: '#D55E00', name: 'Bermellón' },
  { hex: '#CC79A7', name: 'Rosa' },
]

// Color por defecto: materia sin color o con un valor ilegible.
export const DEFAULT_SUBJECT_COLOR = SUBJECT_PRESETS[2].hex

// Convierte "#rgb" o "#rrggbb" a [r, g, b]; null si no es un hex válido.
function parseHex(hex: string): [number, number, number] | null {
  const m = /^#([0-9a-f]{3}|[0-9a-f]{6})$/i.exec(hex.trim())
  if (!m) return null
  const h = m[1].length === 3 ? m[1].split('').map((c) => c + c).join('') : m[1]
  return [0, 2, 4].map((i) => parseInt(h.slice(i, i + 2), 16)) as [number, number, number]
}

export function nearestPreset(color: string | null | undefined): string {
  const rgb = color ? parseHex(color) : null
  if (!rgb) return DEFAULT_SUBJECT_COLOR
  let best = DEFAULT_SUBJECT_COLOR
  let bestDist = Infinity
  for (const preset of SUBJECT_PRESETS) {
    const p = parseHex(preset.hex)!
    const dist = (p[0] - rgb[0]) ** 2 + (p[1] - rgb[1]) ** 2 + (p[2] - rgb[2]) ** 2
    if (dist < bestDist) {
      bestDist = dist
      best = preset.hex
    }
  }
  return best
}

// Estilo inline que expone el color (ya mapeado a preset) como variable CSS.
// POR QUÉ: la clase .subject-tint (index.css) lo usa para filete y tinte, así
// una sola regla sirve a todas las pantallas y a ambos temas.
export function subjectColorStyle(color: string | null | undefined): React.CSSProperties {
  return { '--subject-color': nearestPreset(color) } as React.CSSProperties
}
