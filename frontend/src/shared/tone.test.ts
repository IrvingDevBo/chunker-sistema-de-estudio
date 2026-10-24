/// <reference types="node" />
// Tipos de Node sólo para este test (recorrer el código fuente). El tsconfig de la app
// declara types: ["vite/client"], así que los pedimos explícitamente acá.
import { readdirSync, readFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

// Regresión de la spec ui-language (design D8): la interfaz va en español neutro con
// "tú" y sin jerga interna.
//
// QUÉ: recorre el código fuente (sin tests) y falla ante voseo de una lista cerrada o
// ante referencias internas del tipo "ficha 7". Se ignoran los COMENTARIOS: ahí sí
// puede citarse la ficha del curso (es documentación para quien estudia el código).
// POR QUÉ: hace verificable el requisito y evita que el voseo vuelva a colarse al
// escribir textos nuevos (sin esto, cada texto dependía de la atención de quien lo escribe).

const SRC = resolve(__dirname, '..')

// Lista cerrada de voseo (D8) más las formas que aparecieron al auditar el código.
const VOSEO = [
  'empezá', 'elegí', 'podés', 'tenés', 'acá', 'respondés', 'aprobás', 'recuperá',
  'querés', 'hacé', 'mirá', 'usá', 'escribí', 'guardá',
  'pegá', 'subí', 'cerrá', 'aprobá', 'calificá', 'contestás', 'detectás', 'mejorás',
  'sabés', 'acabás',
]
// El borde de palabra de regex no entiende letras acentuadas: se delimita con lookarounds sobre letras Unicode. Va con String.raw para que la secuencia de escape de propiedad Unicode llegue intacta a la regex (en una plantilla normal se pierde la barra y el lookaround deja de funcionar).
const VOSEO_RE = new RegExp(String.raw`(?<![\p{L}])(${VOSEO.join('|')})(?![\p{L}])`, 'giu')
const FICHA_RE = /ficha\s+\d/gi

function sourceFiles(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const full = join(dir, entry.name)
    if (entry.isDirectory()) return sourceFiles(full)
    const isCode = /\.tsx?$/.test(entry.name)
    const isTest = /\.test\.tsx?$/.test(entry.name)
    return isCode && !isTest ? [full] : []
  })
}

// Quita comentarios de bloque y de línea. Los `//` dentro de una URL ("https://") no se
// tocan porque exigimos que el `//` no vaya precedido de ":".
function stripComments(code: string): string {
  return code.replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|[^:])\/\/.*$/gm, '$1')
}

describe('tono de la interfaz (ui-language)', () => {
  it('no hay voseo ni jerga "ficha N" en los textos de src', () => {
    const hallazgos: string[] = []
    for (const file of sourceFiles(SRC)) {
      const code = stripComments(readFileSync(file, 'utf-8'))
      for (const re of [VOSEO_RE, FICHA_RE]) {
        for (const m of code.matchAll(re)) {
          hallazgos.push(`${file.slice(SRC.length + 1).replaceAll('\\', '/')}: "${m[0]}"`)
        }
      }
    }
    expect(hallazgos).toEqual([])
  })
})
