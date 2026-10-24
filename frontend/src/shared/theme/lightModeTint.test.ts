/// <reference types="node" />
// Tipos de Node sólo para este test (leer el archivo fuente). El tsconfig de la app
// declara types: ["vite/client"], así que los pedimos explícitamente aquí.
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

// Regresión de la spec visual-theme (requisito "Fondo derivado del acento con escalera
// de luz"): en modo claro las superficies deben conservar el tinte del acento y NO
// derivarse mezclando hacia blanco puro.
//
// QUÉ: test de "intención" sobre el CSS fuente. jsdom no computa color-mix, así que
// no podemos medir el color resuelto; en cambio leemos index.css y verificamos cómo
// se DERIVA cada variable.
// POR QUÉ: si alguien vuelve a mezclar --surface/--surface-2 hacia `white`, la caja
// interna se lava a casi blanca (la regresión original). Este test lo corta en CI.

const css = readFileSync(resolve(__dirname, '../../index.css'), 'utf-8')

// Extrae el cuerpo de un bloque CSS que empieza en `marker` (una at-rule o un
// selector). Cuenta llaves para soportar anidamiento (la media query contiene un
// selector :root:not(...) adentro).
function extractBlock(source: string, marker: string): string {
  const start = source.indexOf(marker)
  if (start === -1) throw new Error(`No se encontró el bloque: ${marker}`)
  const open = source.indexOf('{', start)
  let depth = 0
  for (let i = open; i < source.length; i++) {
    if (source[i] === '{') depth++
    else if (source[i] === '}') {
      depth--
      if (depth === 0) return source.slice(open + 1, i)
    }
  }
  throw new Error(`Bloque sin cerrar: ${marker}`)
}

// Valor de una declaración dentro de un bloque, con los espacios colapsados para no
// depender del formato del CSS (saltos de línea, espacios extra antes de los dos puntos).
function declarationValue(block: string, property: string): string | undefined {
  const match = new RegExp(`${property}:\\s*([^;]+);`).exec(block)
  return match ? match[1].replace(/\s+/g, ' ').trim() : undefined
}

// Los dos bloques de modo claro que duplican los valores (ver comentario en index.css).
const lightBlocks = {
  'media prefers-color-scheme: light': extractBlock(css, '@media (prefers-color-scheme: light)'),
  "selector :root[data-theme='light']": extractBlock(css, ":root[data-theme='light']"),
}

describe('tinte de superficies en modo claro', () => {
  for (const [name, block] of Object.entries(lightBlocks)) {
    describe(`bloque ${name}`, () => {
      it('ninguna superficie se deriva mezclando hacia blanco puro', () => {
        // Regex: --surface o --surface-2 cuya declaración de color-mix menciona `white`.
        // Antes del fix había 4 coincidencias (2 variables x 2 bloques): el lavado a blanco.
        const mixedWithWhite = block.match(/--surface(-2)?:\s*color-mix\([^;]*white/g) ?? []
        expect(mixedWithWhite).toHaveLength(0)
      })

      it('--surface-2 mezcla el acento con una base clara (conserva el tinte teal)', () => {
        // Una coincidencia por bloque: la caja interna se deriva de var(--accent),
        // no de un gris neutro que se lava con blanco.
        const mixedWithAccent = block.match(/--surface-2:\s*color-mix\([^;]*var\(--accent\)/g) ?? []
        expect(mixedWithAccent).toHaveLength(1)
      })

      it('--bg también mezcla el acento (la página conserva el tinte, no sólo las tarjetas)', () => {
        const value = declarationValue(block, '--bg')
        expect(value).toBeDefined()
        expect(value).toMatch(/^color-mix\(.*var\(--accent\)/)
      })
    })
  }
})

const lightValueProperties = ['--bg', '--surface', '--surface-2', '--border']

describe('los dos bloques de modo claro declaran los mismos valores de luz', () => {
  it('--bg, --surface, --surface-2 y --border coinciden entre el media query y el selector [data-theme]', () => {
    const mediaBlock = lightBlocks['media prefers-color-scheme: light']
    const attributeBlock = lightBlocks["selector :root[data-theme='light']"]
    for (const property of lightValueProperties) {
      expect(declarationValue(mediaBlock, property), property).toBeDefined()
      expect(declarationValue(mediaBlock, property), property).toBe(
        declarationValue(attributeBlock, property),
      )
    }
  })
})

// Luminancia relativa (WCAG) de un color hex sRGB.
function relativeLuminance(hex: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255
    return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4)
  })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}

// Luminosidad perceptual L* (CIELAB): la usamos para medir cuánto se separa un nivel del siguiente.
function lightnessOf(hex: string): number {
  return 116 * Math.cbrt(relativeLuminance(hex)) - 16
}

// Contraste WCAG entre dos colores hex.
function contrastRatio(a: string, b: string): number {
  const [hi, lo] = [relativeLuminance(a), relativeLuminance(b)].sort((x, y) => y - x)
  return (hi + 0.05) / (lo + 0.05)
}

// Resuelve color-mix(in srgb, var(--accent) P%, #base) a hex, sin depender del navegador.
function resolveColorMix(value: string, accentHex: string): string {
  const match = /^color-mix\(in srgb, var\(--accent\) (\d+)%, (#[0-9a-f]{6})\)$/i.exec(value)
  if (!match) throw new Error(`Valor no soportado por el test: ${value}`)
  const percent = Number(match[1]) / 100
  const accent = [1, 3, 5].map((i) => parseInt(accentHex.slice(i, i + 2), 16))
  const base = [1, 3, 5].map((i) => parseInt(match[2].slice(i, i + 2), 16))
  return (
    '#' +
    accent
      .map((c, i) => Math.round(percent * c + (1 - percent) * base[i]).toString(16).padStart(2, '0'))
      .join('')
  )
}

describe('escalera de luz en modo claro (niveles separados y texto legible)', () => {
  for (const [name, block] of Object.entries(lightBlocks)) {
    describe(`bloque ${name}`, () => {
      const accent = declarationValue(block, '--accent')!
      const levelOf = (property: string) => resolveColorMix(declarationValue(block, property)!, accent)

      it('cada nivel se separa del anterior por al menos 3.5 de L* (página < tarjeta < caja)', () => {
        const page = lightnessOf(levelOf('--bg'))
        const card = lightnessOf(levelOf('--surface'))
        const inner = lightnessOf(levelOf('--surface-2'))
        expect(card - page).toBeGreaterThanOrEqual(3.5)
        expect(inner - card).toBeGreaterThanOrEqual(3.5)
      })

      it('el texto secundario (--muted) conserva contraste AA de 4.5 sobre la página', () => {
        expect(contrastRatio(declarationValue(block, '--muted')!, levelOf('--bg'))).toBeGreaterThanOrEqual(4.5)
      })
    })
  }
})

describe('modo oscuro intacto (no se toca en este cambio)', () => {
  // El primer `:root {` del archivo es el tema oscuro. Si se reordena el CSS, este test
  // se rompe a propósito: hay que revisar que siga apuntando al bloque correcto.
  const darkBlock = extractBlock(css, ':root {')

  it('--bg, --surface y --surface-2 siguen declarados en el :root oscuro', () => {
    for (const property of ['--bg', '--surface', '--surface-2']) {
      expect(declarationValue(darkBlock, property), property).toBeDefined()
    }
  })

  it('el --bg oscuro sigue derivado del acento y no usa la base clara del modo claro', () => {
    const darkBg = declarationValue(darkBlock, '--bg')
    expect(darkBg).toMatch(/^color-mix\(.*var\(--accent\)/)
    expect(darkBg).not.toContain('#e1e7e7')
  })
})
