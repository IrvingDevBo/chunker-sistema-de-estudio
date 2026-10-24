// Anchos por tipo de pantalla (polish-ui-and-ux, design D12, tarea 12.1).
//
// QUÉ: afirma que existen los tokens --width-form/--width-reading/--width-wide con su clase
// de contenedor y que TODA pantalla (<main className="content ...">) declara una de ellas;
// además fija la asignación pedida por el spec.
// POR QUÉ: antes cada pantalla elegía 640 u 860 px "a ojo" y a 1568 px de ancho sobraba
// pantalla; declarar el tipo (formulario / lectura / tablero) hace el ancho una decisión
// explícita y evita que una pantalla nueva vuelva a quedar sin criterio.
/// <reference types="node" />
import { readdirSync, readFileSync } from 'node:fs'
import { join, relative, resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { css } from './../theme/cssTokens'

const srcDir = resolve(__dirname, '../..')
const walk = (dir: string): string[] =>
  readdirSync(dir, { withFileTypes: true }).flatMap((e) =>
    e.isDirectory() ? walk(join(dir, e.name)) : [join(dir, e.name)],
  )
const sources = walk(srcDir).filter((f) => /\.tsx$/.test(f) && !/\.test\./.test(f))
const mainClasses = (file: string) =>
  [...readFileSync(file, 'utf-8').matchAll(/<main className="(content[^"]*)"/g)].map((m) => m[1])
const rel = (f: string) => relative(srcDir, f).replace(/\\/g, '/')

describe('tokens y clases de ancho', () => {
  it('declara los tres tokens', () => {
    expect(css).toMatch(/--width-form:\s*40rem/)
    expect(css).toMatch(/--width-reading:\s*70ch/)
    expect(css).toMatch(/--width-wide:\s*[0-9]+/)
  })

  for (const kind of ['form', 'reading', 'wide']) {
    it(`la clase .content.width-${kind} usa su token`, () => {
      const m = new RegExp(`\\.content\\.width-${kind}\\s*\\{([^}]*)\\}`).exec(css)
      expect(m, `falta .content.width-${kind}`).not.toBeNull()
      expect(m![1]).toContain(`var(--width-${kind})`)
    })
  }
})

describe('cada pantalla declara un tipo de ancho', () => {
  it('todo <main className="content ..."> lleva width-form, width-reading o width-wide', () => {
    const sinTipo = sources.flatMap((f) =>
      mainClasses(f)
        .filter((c) => !/\bwidth-(form|reading|wide)\b/.test(c))
        .map((c) => `${rel(f)}: ${c}`),
    )
    expect(sinTipo).toEqual([])
  })

  const asignacion: Record<string, string> = {
    'features/cards/pages/ReviewPage.tsx': 'reading',
    'features/pomodoro/pages/StudyPage.tsx': 'form',
    'features/banks/pages/BanksPage.tsx': 'form',
    'features/rounds/pages/RoundsPage.tsx': 'form',
    'features/metrics/pages/MetricsPage.tsx': 'wide',
    'features/subjects/pages/DashboardPage.tsx': 'wide',
  }
  for (const [file, kind] of Object.entries(asignacion)) {
    it(`${file} es ${kind}`, () => {
      const clases = mainClasses(join(srcDir, file))
      expect(clases.length).toBeGreaterThan(0)
      for (const c of clases) expect(c).toContain(`width-${kind}`)
    })
  }

  it('el cuerpo de la nota se limita al ancho de lectura', () => {
    expect(css).toMatch(/\.nota-detalle\s*\{[^}]*var\(--width-reading\)/)
  })
})
