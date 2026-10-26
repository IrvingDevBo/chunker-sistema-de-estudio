// Opciones elegibles y botones con aspecto de enlace (unify-design-system-across-app).
// QUÉ: guardas sobre el código fuente y el CSS: ningún toggle vuelve a ser de solo borde y los
// botones con aspecto de enlace no se manchan de teal al pasar el puntero.
// POR QUÉ: la elegida debe ser un botón primario y las demás secundarios (spec visual-theme,
// "Un ghost de acción se ve como botón"); y button:hover:not(:disabled) le ganaba en
// especificidad a .porque-trigger:hover, pintando un fondo oscuro.
/// <reference types="node" />
import { readdirSync, readFileSync } from 'node:fs'
import { join, resolve, sep } from 'node:path'
import { describe, expect, it } from 'vitest'
import { css } from './cssTokens'

const srcDir = resolve(__dirname, '..', '..')
const walk = (dir: string): string[] =>
  readdirSync(dir, { withFileTypes: true }).flatMap((e) => (e.isDirectory() ? walk(join(dir, e.name)) : [join(dir, e.name)]))
const sources = walk(srcDir).filter((f) => f.endsWith('.tsx') && !f.includes('.test.'))
const cssNoComments = css.replace(/\/\*[\s\S]*?\*\//g, '')

describe('opciones elegibles (toggles)', () => {
  it('ningún toggle usa ghost con la clase activo: la elegida es primaria y las demás secundarias', () => {
    const offenders = sources.filter((f) => /ghost[^`'"]*\$\{[^}]*'activo'/.test(readFileSync(f, 'utf-8')))
    expect(offenders.map((f) => f.split(sep).slice(-2).join('/'))).toEqual([])
  })

  it('ningún par de opciones alterna entre vacío y ghost', () => {
    const offenders = sources.filter((f) => /\?\s*''\s*:\s*'ghost'/.test(readFileSync(f, 'utf-8')))
    expect(offenders.map((f) => f.split(sep).slice(-2).join('/'))).toEqual([])
  })

  it('las opciones de modo (.modo-opcion) reciben el relieve del primario y no llevan fondo propio', () => {
    expect(cssNoComments).not.toContain(':not(.modo-opcion)')
    const rule = /\.modo-opcion\s*\{([^}]*)\}/.exec(cssNoComments)![1]
    expect(rule).not.toMatch(/background|color\s*:/)
  })
})

describe('botones con aspecto de enlace: el hover no los mancha', () => {
  for (const sel of ['.porque-trigger', '.link-boton', '.link-como-boton', '.metafora-trigger']) {
    it(`${sel}:hover declara fondo propio y gana a button:hover:not(:disabled)`, () => {
      const m = new RegExp(`${sel.replace('.', '\\.')}:hover:not\\(:disabled\\)\\s*\\{([^}]*)\\}`).exec(cssNoComments)
      expect(m, `falta ${sel}:hover:not(:disabled)`).not.toBeNull()
      expect(m![1]).toMatch(/background:\s*(none|transparent)/)
    })
  }
})
