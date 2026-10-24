// Utilidades de PRUEBA para resolver los tokens de color de index.css sin navegador.
//
// QUÉ: parsea los bloques de tema (oscuro, claro por media query y claro por atributo),
// resuelve var() y color-mix(in srgb, ...) a RGB y calcula contraste WCAG.
// POR QUÉ: jsdom no computa color-mix, y el contraste (spec visual-theme, D9 de
// polish-ui-and-ux) debe ser verificable desde los tokens, no a ojo. Solo lo importan tests.
/// <reference types="node" />
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'

export const css = readFileSync(resolve(__dirname, '../../index.css'), 'utf-8')

const stripComments = (s: string) => s.replace(/\/\*[\s\S]*?\*\//g, '')

// Cuerpo del bloque que empieza en `marker`, contando llaves (soporta anidamiento).
export function extractBlock(source: string, marker: string): string {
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

function parseVars(block: string): Record<string, string> {
  const vars: Record<string, string> = {}
  for (const m of stripComments(block).matchAll(/(--[\w-]+)\s*:\s*([^;]+);/g)) {
    vars[m[1]] = m[2].replace(/\s+/g, ' ').trim()
  }
  return vars
}

export type ThemeName = 'dark' | 'light (media)' | 'light (data-theme)'

// Variables efectivas por tema: el claro hereda del :root oscuro lo que no redefine.
const darkVars = parseVars(extractBlock(css, ':root {'))
export const themes: Record<ThemeName, Record<string, string>> = {
  dark: darkVars,
  'light (media)': {
    ...darkVars,
    ...parseVars(extractBlock(css, '@media (prefers-color-scheme: light)')),
  },
  'light (data-theme)': {
    ...darkVars,
    ...parseVars(extractBlock(css, ":root[data-theme='light']")),
  },
}

export type Rgb = [number, number, number]

function splitTopLevel(s: string): string[] {
  const parts: string[] = []
  let depth = 0
  let current = ''
  for (const ch of s) {
    if (ch === '(') depth++
    if (ch === ')') depth--
    if (ch === ',' && depth === 0) {
      parts.push(current.trim())
      current = ''
    } else current += ch
  }
  parts.push(current.trim())
  return parts
}

function hexToRgb(hex: string): Rgb {
  const h = hex.length === 4 ? '#' + [...hex.slice(1)].map((c) => c + c).join('') : hex
  return [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16)) as Rgb
}

// Resuelve un valor de token (hex, white/black, var(), color-mix en srgb) a RGB 0-255.
export function resolveColor(value: string, vars: Record<string, string>, depth = 0): Rgb {
  if (depth > 20) throw new Error(`Referencia circular: ${value}`)
  const v = value.trim()
  if (v.startsWith('#')) return hexToRgb(v)
  if (v === 'white') return [255, 255, 255]
  if (v === 'black') return [0, 0, 0]
  const ref = /^var\((--[\w-]+)\)$/.exec(v)
  if (ref) {
    if (!(ref[1] in vars)) throw new Error(`Token inexistente: ${ref[1]}`)
    return resolveColor(vars[ref[1]], vars, depth + 1)
  }
  const mix = /^color-mix\(in srgb,(.*)\)$/.exec(v)
  if (mix) {
    const [a, b] = splitTopLevel(mix[1]).map((part) => {
      const pct = /\s(\d+(?:\.\d+)?)%$/.exec(part)
      return { color: pct ? part.slice(0, pct.index) : part, pct: pct ? Number(pct[1]) : undefined }
    })
    const pa = a.pct ?? (b.pct !== undefined ? 100 - b.pct : 50)
    const ca = resolveColor(a.color, vars, depth + 1)
    const cb = resolveColor(b.color, vars, depth + 1)
    return ca.map((c, i) => (pa / 100) * c + (1 - pa / 100) * cb[i]) as Rgb
  }
  throw new Error(`Valor de color no soportado por el test: ${value}`)
}

export function tokenColor(theme: ThemeName, token: string): Rgb {
  return resolveColor(`var(${token})`, themes[theme])
}

// Luminancia relativa WCAG de un RGB 0-255.
export function luminance([r, g, b]: Rgb): number {
  const [lr, lg, lb] = [r, g, b].map((c) => {
    const x = c / 255
    return x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4)
  })
  return 0.2126 * lr + 0.7152 * lg + 0.0722 * lb
}

// Luminosidad perceptual L* (CIELAB), para medir la separación entre niveles de la escalera.
export const lightness = (c: Rgb) => 116 * Math.cbrt(luminance(c)) - 16

export function contrastRatio(a: Rgb, b: Rgb): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x)
  return (hi + 0.05) / (lo + 0.05)
}
