// Registro de íconos por significado (polish-ui-and-ux, design D10, tarea 10.2).
//
// QUÉ: afirma que cada significado del registro usa un componente de Lucide distinto y
// que ningún archivo fuera de `shared/icons.ts` importa `lucide-react`.
// POR QUÉ: el 🌙 triple (tema oscuro, planificar mañana, fase sin pantalla) era el mismo
// símbolo para tres cosas; si dos significados comparten ícono vuelve la ambigüedad. Y
// aislar la librería en un archivo permite cambiarla sin tocar componentes.
/// <reference types="node" />
import { readdirSync, readFileSync } from 'node:fs'
import { join, resolve, sep } from 'node:path'
import { describe, expect, it } from 'vitest'
import * as icons from './icons'

const srcDir = resolve(__dirname, '..')

function walk(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap((e) =>
    e.isDirectory() ? walk(join(dir, e.name)) : [join(dir, e.name)],
  )
}

describe('registro de íconos (D10)', () => {
  const entries = Object.entries(icons).filter(([name]) => name.endsWith('Icon'))

  it('exporta íconos por significado, incluidos los tres de la luna', () => {
    const names = entries.map(([n]) => n)
    for (const n of ['ThemeDarkIcon', 'PlanTomorrowIcon', 'OffScreenIcon', 'ReviewIcon', 'PracticeIcon', 'LibraryIcon']) {
      expect(names).toContain(n)
    }
  })

  it('no repite el mismo componente de Lucide para dos significados', () => {
    const seen = new Map<unknown, string>()
    for (const [name, component] of entries) {
      expect(seen.has(component), `${name} repite el ícono de ${seen.get(component)}`).toBe(false)
      seen.set(component, name)
    }
  })

  it('ningún archivo fuera del registro importa lucide-react', () => {
    const offenders = walk(srcDir)
      .filter((f) => /\.(ts|tsx)$/.test(f))
      .filter((f) => !f.endsWith(`shared${sep}icons.ts`) && !f.endsWith('icons.test.ts'))
      .filter((f) => /from\s+['"]lucide-react['"]/.test(readFileSync(f, 'utf-8')))
    expect(offenders).toEqual([])
  })
})
