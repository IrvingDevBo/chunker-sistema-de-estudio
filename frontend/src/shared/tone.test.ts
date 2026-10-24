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
  // G5 (tarea 1.8): imperativos voseo comunes que la lista anterior no cubría.
  'vení', 'decime', 'ponete', 'dale', 'fijate', 'andá', 'contame',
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

// Spec ui-language, requisito "Un nombre por concepto" / "La urgencia se nombra sin sonar a fracaso"
// (change polish-header-and-vocabulary, tarea 5.4).
//
// QUÉ: lista negra de vocabulario retirado ("bitácora", "cabos sueltos", "vencid-") en el texto
// visible de los .tsx. Se ignoran comentarios y los VALORES congelados del puente ('vencido',
// `vencido:`), las clases (`urgencia-vencido`) y los identificadores (`copiarBitacora`, `materiaVencida`
// no coinciden porque la palabra va pegada a otras letras). `/bitacora` y `Bitacora` van sin tilde.
// POR QUÉ: un concepto, un nombre; sin esta red el vocabulario viejo vuelve al copiar un texto antiguo.
const VOCABULARIO_RETIRADO_RE = new RegExp(
  String.raw`(?<![\p{L}\p{N}_-])(bitácora|cabos?\s+sueltos?|vencid\p{L}*)(?![\p{L}])`, 'giu',
)

// Quita los valores congelados del puente antes de buscar. 'vencido' se ignora SOLO como valor
// de datos (D13, G5): atributos title/data-*, comparaciones, claves y literales de código. El hijo
// JSX {'vencido'} es texto visible: se conserva para que la lista negra lo marque.
function sinValoresCongelados(code: string): string {
  return code
    .replace(/\b(?:title|data-[\w-]+)\s*=\s*\{?\s*(['"`])vencido\1\s*\}?/g, '')
    .replace(/[!=]==?\s*(['"`])vencido\1/g, '')
    .replace(/(['"`])vencido\1\s*[!=]==?/g, '')
    .replace(/\bvencido\s*:/g, '')
    .replace(/(?<!\{\s*)(['"`])vencido\1/g, '')
}

function buscarVocabularioRetirado(code: string): string[] {
  const limpio = sinValoresCongelados(stripComments(code))
  return [...limpio.matchAll(VOCABULARIO_RETIRADO_RE)].map((m) => m[0])
}

describe('vocabulario de la interfaz (ui-language)', () => {
  it('no queda "bitácora", "cabos sueltos" ni "vencid-" en el texto visible de src', () => {
    const hallazgos: string[] = []
    for (const file of sourceFiles(SRC)) {
      if (!file.endsWith('.tsx')) continue
      for (const palabra of buscarVocabularioRetirado(readFileSync(file, 'utf-8'))) {
        hallazgos.push(`${file.slice(SRC.length + 1).replaceAll('\\', '/')}: "${palabra}"`)
      }
    }
    expect(hallazgos).toEqual([])
  })

  it('el detector sí atrapa una violación y respeta los valores congelados', () => {
    expect(buscarVocabularioRetirado('<p>Guardar en bitácora</p>')).toEqual(['bitácora'])
    expect(buscarVocabularioRetirado('<p>— sin cabos sueltos —</p>')).toHaveLength(1)
    expect(buscarVocabularioRetirado('<p>las tarjetas vencidas</p>')).toHaveLength(1)
    expect(buscarVocabularioRetirado("const R = { vencido: 0 }; x === 'vencido'; // vencido")).toEqual([])
    expect(buscarVocabularioRetirado('<i className="urgencia-vencido" /> copiarBitacora /bitacora')).toEqual([])
  })
})

// Pasada independiente del tester (modo B), tarea 5.4: bordes de la lista negra de vocabulario.
// QUÉ: "vencido" como VALOR de datos no es falso positivo; "Bitácora" en atributos visibles
// (aria-label, title, placeholder, alt) sí se detecta. POR QUÉ: la red debe cubrir el texto que
// lee un lector de pantalla, no solo el que se ve en pantalla.
describe('vocabulario de la interfaz — bordes de la lista negra', () => {
  it('no marca "vencido" como valor de datos (comillas simples, dobles, plantilla, clave, comparación)', () => {
    expect(buscarVocabularioRetirado(`const u = x.reviewUrgency === "vencido"`)).toEqual([])
    expect(buscarVocabularioRetirado('const u = `vencido`')).toEqual([])
    expect(buscarVocabularioRetirado("const m: Record<string, string> = { vencido: 'x', aTiempo: 'y' }")).toEqual([])
    expect(buscarVocabularioRetirado("<li className={`urgencia-${u}`} data-u='vencido' />")).toEqual([])
  })

  it('no marca identificadores que contienen la palabra pegada a otras letras', () => {
    expect(buscarVocabularioRetirado('const materiaVencida = copiarBitacora(); const noVencido = 1')).toEqual([])
  })

  it('sí marca "Bitácora" en aria-label, title, placeholder y alt', () => {
    for (const attr of ['aria-label', 'title', 'placeholder', 'alt']) {
      expect(buscarVocabularioRetirado(`<input ${attr}="Abrir Bitácora" />`), attr).toEqual(['Bitácora'])
    }
  })

  it('sí marca el vocabulario retirado dentro de una expresión de plantilla o de cadena JSX', () => {
    expect(buscarVocabularioRetirado('<button aria-label={`Ver bitácora de ${n}`} />')).toHaveLength(1)
    expect(buscarVocabularioRetirado("<p>{'Tienes cabos sueltos'}</p>")).toHaveLength(1)
  })

  it('un comentario con la palabra retirada no cuenta, pero el texto de la misma línea sí', () => {
    expect(buscarVocabularioRetirado('const a = 1 // la bitácora vieja')).toEqual([])
    expect(buscarVocabularioRetirado('<p>Bitácora</p> // comentario')).toEqual(['Bitácora'])
  })

  // G5 (tarea 1.8): 'vencido' se ignora solo como VALOR DE DATOS. Un hijo JSX {'vencido'} es
  // texto visible y tiene que quedar marcado (antes se borraba junto con los datos).
  it('sí marca "vencido" como texto visible en un hijo JSX {\'vencido\'}', () => {
    expect(buscarVocabularioRetirado("<p>{'vencido'}</p>")).toEqual(['vencido'])
  })

  // title y data-* son datos (D13): el texto exacto "vencido" ahí no es vocabulario visible.
  it('un atributo title o data-* con el valor "vencido" no cuenta como vocabulario visible', () => {
    expect(buscarVocabularioRetirado('<span title="vencido" />')).toEqual([])
    expect(buscarVocabularioRetirado("<span data-estado='vencido' />")).toEqual([])
  })

  // Sin tilde la palabra no se detecta: "Bitacora" visible pasaría. Es deliberado (D8: /bitacora es
  // ruta congelada), pero deja fuera un texto mal escrito. Se documenta.
  it('(documenta) "Bitacora" sin tilde no se detecta', () => {
    expect(buscarVocabularioRetirado('<p>Bitacora</p>')).toEqual([])
  })
})
