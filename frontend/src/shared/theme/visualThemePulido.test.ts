// Pulido visual (change study-core-ai-tutor-loop-and-pause, grupo 2; spec visual-theme).
//
// QUÉ: tests de "intención" sobre index.css para el texto de los botones (F1) y la flecha de los
// combos (F7). Leen la regla desde el CSS fuente, igual que buttonHierarchy.test.ts.
// POR QUÉ: jsdom no computa el ajuste de línea ni pinta la flecha; medir el CSS fuente evita que un
// retoque vuelva a cortar el texto del botón principal o a perder la flecha propia.
import { describe, expect, it } from 'vitest'
import { css } from './cssTokens'

const cssNoComments = css.replace(/\/\*[\s\S]*?\*\//g, '')

// Divide una lista de selectores por comas de nivel superior (no las de :is(a, b)).
function splitTop(list: string): string[] {
  const out: string[] = []
  let depth = 0
  let cur = ''
  for (const ch of list) {
    if (ch === '(') depth++
    if (ch === ')') depth--
    if (ch === ',' && depth === 0) {
      out.push(cur.replace(/\s+/g, ' ').trim())
      cur = ''
    } else cur += ch
  }
  out.push(cur.replace(/\s+/g, ' ').trim())
  return out
}

const rules = [...cssNoComments.matchAll(/([^{}]+)\{([^{}]*)\}/g)].map((m) => ({
  selectors: splitTop(m[1]),
  body: m[2],
}))

// Cuerpo(s) de las reglas cuya lista de selectores incluye `selector` exacto.
function body(selector: string): string {
  const all = rules.filter((r) => r.selectors.includes(selector)).map((r) => r.body)
  if (all.length === 0) throw new Error(`No se encontró la regla: ${selector}`)
  return all.join('\n')
}

describe('F1 · el texto de un botón no se sale de su caja', () => {
  it('.boton-link no fuerza una sola línea (sin white-space: nowrap)', () => {
    expect(body('.boton-link')).not.toMatch(/white-space\s*:\s*nowrap/)
  })

  it('.boton-link deja bajar de línea y corta palabras largas dentro de la caja', () => {
    expect(body('.boton-link')).toMatch(/overflow-wrap\s*:\s*(anywhere|break-word)/)
  })

  it('.boton-link centra el texto de las líneas que baja', () => {
    expect(body('.boton-link')).toMatch(/text-align\s*:\s*center/)
  })
})

describe('F7 · flecha propia de los combos', () => {
  it('select quita la flecha nativa (appearance: none)', () => {
    expect(body('select')).toMatch(/appearance\s*:\s*none/)
  })

  it('select dibuja su flecha a 12 px del borde derecho', () => {
    expect(body('select')).toMatch(/background-position\s*:\s*right\s+12px\s+center/)
  })

  it('select usa un token de flecha que cada tema define con su color de texto', () => {
    expect(body('select')).toMatch(/background-image\s*:\s*var\(--select-chevron\)/)
    // Tres bloques de tema (oscuro por defecto, claro por sistema y claro forzado): cada uno declara su flecha.
    expect((css.match(/--select-chevron\s*:/g) ?? []).length).toBeGreaterThanOrEqual(3)
  })
})
