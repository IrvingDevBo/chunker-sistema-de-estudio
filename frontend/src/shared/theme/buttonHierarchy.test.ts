// Jerarquía de botones, hover de cabeceras y tarjeta elevable (change polish-header-and-vocabulary,
// design D11, D12 y D13; spec visual-theme).
//
// QUÉ: tests de "intención" sobre index.css: especificidad de los hover que arreglan la mancha
// teal, tres niveles de botón (primario / secundario / terciario), contraste del secundario
// en ambos temas y tarjeta de materia elevable.
// POR QUÉ: jsdom no computa color-mix ni :hover; medir desde el CSS fuente evita que un retoque
// de paleta vuelva a dejar botones ilegibles o un hover invisible (ver cssTokens.ts).
import { describe, expect, it } from 'vitest'
import { contrastRatio, css, resolveColor, themes, tokenColor, type Rgb, type ThemeName } from './cssTokens'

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

// Todas las reglas "lista de selectores { cuerpo }" (también las anidadas en @media).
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
function prop(selector: string, name: string): string {
  const m = new RegExp(`(?:^|[;\\s])${name}\\s*:\\s*([^;]+);`).exec(body(selector))
  if (!m) throw new Error(`${selector} no declara ${name}`)
  return m[1].replace(/\s+/g, ' ').trim()
}

// Especificidad simplificada (ids*10000 + clases/atributos/pseudoclases*100 + elementos);
// :not()/:is() cuentan como su argumento más específico. Basta para estos selectores.
function specificity(selector: string): number {
  let wrapped = 0
  const s = selector.replace(/:(?:not|is)\(([^()]*)\)/g, (_m, arg: string) => {
    wrapped += Math.max(...arg.split(',').map((a) => specificity(a.trim())))
    return ''
  })
  const ids = (s.match(/#[\w-]+/g) ?? []).length
  const classes = (s.match(/\.[\w-]+|\[[^\]]+\]|:(?!:)[\w-]+/g) ?? []).length
  const elements = (s.replace(/\[[^\]]*\]/g, '').match(/(?:^|[\s>+~])[a-z][\w-]*/gi) ?? []).length
  return ids * 10000 + classes * 100 + elements + wrapped
}

describe('hover legible de cabeceras de nota y nombre de tarjeta (D11)', () => {
  const global = 'button:hover:not(:disabled)'
  it('.nota-cabecera:hover gana en especificidad al hover global y fija el texto', () => {
    const sel = '.nota-cabecera:hover:not(:disabled)'
    expect(specificity(sel)).toBeGreaterThanOrEqual(specificity(global))
    expect(prop(sel, 'background')).toBe('var(--surface-2)')
    expect(prop(sel, 'color')).toBe('var(--text)')
  })

  it('.subject-card-abrir:hover gana al hover global, sin mancha: fondo transparente y color heredado', () => {
    const sel = '.subject-card-abrir:hover:not(:disabled)'
    expect(specificity(sel)).toBeGreaterThanOrEqual(specificity(global))
    expect(prop(sel, 'background')).toBe('transparent')
    expect(prop(sel, 'color')).toBe('inherit')
  })
})

describe('botón primario (D12, D1 de unify-design-system-across-app)', () => {
  // Primario base: cualquier <button> de acción sólida (sin .ghost/.secundario/.calif/…), y el .boton-link.
  const sel = 'button:not(.ghost):not(.secundario):not(.calif):not(.chip-x):not(.mic):not([role="tab"]):not(.nota-cabecera):not(.subject-card-abrir):not(.subject-card-abrible):not(.color-preset):not(.link-boton):not(.link-como-boton):not(.porque-trigger):not(.metafora-trigger):not(.boton-destructivo)'
  const link = '.boton-link:not(.ghost):not(.secundario)'
  it('lleva relieve: borde inferior de 3px y sombra con halo del acento', () => {
    expect(prop(sel, 'border-bottom')).toBe('3px solid color-mix(in srgb, var(--accent-fill) 65%, black)')
    expect(prop(sel, 'box-shadow')).toContain('0 2px 4px rgba(0, 0, 0, 0.18)')
    expect(prop(sel, 'box-shadow')).toContain('0 6px 14px color-mix(in srgb, var(--accent-fill) 25%, transparent)')
    expect(prop(sel, 'transition')).toContain('0.08s')
    expect(prop(link, 'border-bottom')).toBe('3px solid color-mix(in srgb, var(--accent-fill) 65%, black)')
  })
  it('no depende del hub: ninguna regla de relieve nombra .cta-botones ni .subject-card-acciones', () => {
    const relief = rules.filter((r) => /border-bottom:\s*3px solid/.test(r.body))
    expect(relief.some((r) => r.selectors.includes(sel))).toBe(true)
    const hubSelectors = relief.flatMap((r) => r.selectors).filter((s) => /cta-botones|subject-card-acciones/.test(s))
    expect(hubSelectors).toEqual([])
  })
  it('excluye lo que no es un botón de acción sólida: enlaces, "¿por qué?", opciones y colores', () => {
    for (const c of ['.link-boton', '.link-como-boton', '.porque-trigger', '.metafora-trigger', '.color-preset', '.boton-destructivo']) {
      expect(sel, c).toContain(`:not(${c})`)
    }
  })
  it('el botón destructivo lleva su propio relieve, en rojo y no en teal', () => {
    expect(prop('button.boton-destructivo', 'border-bottom')).toBe('3px solid color-mix(in srgb, var(--danger) 65%, black)')
    expect(prop('button.boton-destructivo', 'box-shadow')).toContain('var(--danger)')
  })
  it('hover sube 1px con sombra mayor; active baja 1px con sombra mínima', () => {
    const hover = `${sel}:hover:not(:disabled)`
    expect(prop(hover, 'transform')).toBe('translateY(-1px)')
    expect(prop(hover, 'box-shadow')).toContain('0 4px 8px rgba(0, 0, 0, 0.2)')
    expect(prop(hover, 'box-shadow')).toContain('0 10px 20px color-mix(in srgb, var(--accent-fill) 30%, transparent)')
    const active = `${sel}:active:not(:disabled)`
    expect(prop(active, 'transform')).toBe('translateY(1px)')
    expect(prop(active, 'box-shadow')).toBe('0 1px 2px rgba(0, 0, 0, 0.2)')
  })
})

describe('botón terciario (.ghost) sin cambio', () => {
  it('sigue siendo solo borde, transparente', () => {
    expect(prop('button.ghost', 'background')).toBe('transparent')
    expect(body('button.ghost')).not.toContain('box-shadow')
  })
})

// QUÉ: el botón de peligro (.ghost.danger) se lee como destructivo EN REPOSO: tinte rojizo de fondo
// (no transparente) y el :hover lo sube.
// POR QUÉ: texto y borde rojos solos no bastaban para verlo como peligro sin interactuar
// (change visual-polish-post-unify, spec visual-theme). Convive con el test de arriba porque
// button.ghost.danger es más específico que button.ghost y no lo contradice.
describe('botón de peligro (.ghost.danger) visible en reposo', () => {
  const rest = 'button.ghost.danger'
  const hover = 'button.ghost.danger:hover:not(:disabled)'
  function dangerPct(value: string): number {
    const m = /^color-mix\(in srgb, var\(--danger\) (\d+)%, transparent\)$/.exec(value)
    if (!m) throw new Error(`Sin tinte de peligro: ${value}`)
    return Number(m[1])
  }

  it('declara un fondo con tinte de peligro en reposo, no transparente', () => {
    const bg = prop(rest, 'background')
    expect(bg).not.toBe('transparent')
    expect(dangerPct(bg)).toBeGreaterThan(0)
  })

  it('el hover sube el tinte respecto del reposo', () => {
    expect(dangerPct(prop(hover, 'background'))).toBeGreaterThan(dangerPct(prop(rest, 'background')))
  })

  it('conserva texto y borde rojos', () => {
    expect(prop(rest, 'color')).toBe('var(--danger-text)')
    expect(prop(rest, 'border-color')).toBe('var(--danger-text)')
  })
})

// Selectores por tema: claro = reglas base; oscuro = reglas con :root[data-theme='dark'].
const REST = '.boton-link.secundario'
const darkRest = ":root[data-theme='dark'] :is(.boton-link, button).secundario"
const lightHover = '.boton-link.secundario:hover'
const darkHover = ":root[data-theme='dark'] .boton-link.secundario:hover"
const darkMediaRest = ":root:not([data-theme='light']) :is(.boton-link, button).secundario"
const darkMediaHover = ":root:not([data-theme='light']) .boton-link.secundario:hover"

function accentPct(value: string): number {
  const m = /color-mix\(in srgb, var\(--accent\) (\d+)%/.exec(value)
  if (!m) throw new Error(`Sin mezcla de acento: ${value}`)
  return Number(m[1])
}

describe('botón secundario: valores y contraste (D12)', () => {
  it('button.secundario comparte regla con .boton-link.secundario', () => {
    expect(rules.some((r) => r.selectors.includes('button.secundario') && r.selectors.includes(REST))).toBe(true)
  })

  it('el tinte en reposo es <= 15 % de acento (claro 12 %, oscuro 14 %)', () => {
    expect(accentPct(prop(REST, 'background'))).toBeLessThanOrEqual(15)
    expect(accentPct(prop(darkRest, 'background'))).toBeLessThanOrEqual(15)
    expect(accentPct(prop(darkMediaRest, 'background'))).toBeLessThanOrEqual(15)
  })

  it('fija texto con --text, borde de 1px y borde inferior de 2px teñidos y sombra leve', () => {
    expect(prop(REST, 'color')).toBe('var(--text)')
    expect(prop(REST, 'border')).toBe('1px solid color-mix(in srgb, var(--accent) 40%, var(--control-border))')
    expect(prop(REST, 'border-bottom')).toBe('2px solid color-mix(in srgb, var(--accent) 55%, var(--control-border))')
    expect(prop(REST, 'box-shadow')).toContain('0 1px 2px rgba(0, 0, 0, 0.14)')
  })

  it('hover claro: tinte de 20 % que sube 1px; active baja 1px sin sombra', () => {
    expect(prop(lightHover, 'background')).toBe('color-mix(in srgb, var(--accent) 20%, var(--surface))')
    expect(prop(lightHover, 'transform')).toBe('translateY(-1px)')
    expect(prop('.boton-link.secundario:active', 'transform')).toBe('translateY(1px)')
    expect(prop('.boton-link.secundario:active', 'box-shadow')).toBe('none')
  })

  it('hover oscuro: se ilumina (30 % sobre --surface-2), borde brillante, texto blanco y halo', () => {
    for (const sel of [darkHover, darkMediaHover]) {
      expect(prop(sel, 'background')).toBe('color-mix(in srgb, var(--accent) 30%, var(--surface-2))')
      expect(prop(sel, 'border-color')).toBe('color-mix(in srgb, var(--accent) 75%, var(--text))')
      expect(prop(sel, 'color')).toBe('#fff')
      expect(prop(sel, 'box-shadow')).toContain('0 4px 12px rgba(0, 0, 0, 0.35)')
    }
  })

  const cases: { theme: ThemeName; rest: string; hover: string; textHover: string | null }[] = [
    { theme: 'light (media)', rest: REST, hover: lightHover, textHover: null },
    { theme: 'light (data-theme)', rest: REST, hover: lightHover, textHover: null },
    { theme: 'dark', rest: darkRest, hover: darkHover, textHover: '#fff' },
  ]
  for (const { theme, rest, hover, textHover } of cases) {
    describe(theme, () => {
      const vars = themes[theme]
      const surface = tokenColor(theme, '--surface')
      const color = (v: string): Rgb => resolveColor(v, vars)
      const restBg = color(prop(rest, 'background'))
      const hoverBg = color(prop(hover, 'background'))
      const text = tokenColor(theme, '--text')
      const hoverText = textHover ? color(textHover) : text

      it('borde (1px e inferior) >= 3:1 contra --surface', () => {
        const border = /solid (.+)$/.exec(prop(REST, 'border'))![1]
        const bottom = /solid (.+)$/.exec(prop(REST, 'border-bottom'))![1]
        expect(contrastRatio(color(border), surface), 'borde 1px').toBeGreaterThanOrEqual(3)
        expect(contrastRatio(color(bottom), surface), 'borde inferior').toBeGreaterThanOrEqual(3)
      })

      it('texto >= 4.5:1 en reposo y en hover', () => {
        expect(contrastRatio(text, restBg), 'reposo').toBeGreaterThanOrEqual(4.5)
        expect(contrastRatio(hoverText, hoverBg), 'hover').toBeGreaterThanOrEqual(4.5)
      })

      it('el hover es distinto del reposo', () => {
        expect(hoverBg.map(Math.round)).not.toEqual(restBg.map(Math.round))
      })
    })
  }
})

describe('movimiento reducido y tarjeta elevable (D12, D13)', () => {
  it('existe @media (prefers-reduced-motion: reduce) que anula el transform de estos botones y la tarjeta', () => {
    const m = /@media \(prefers-reduced-motion: reduce\)\s*\{([\s\S]*?\n\})/.exec(cssNoComments)
    expect(m, 'falta la media query').not.toBeNull()
    const block = m![1]
    expect(block).toContain('.boton-link.secundario:hover')
    expect(block).toContain('button:not(.ghost):not(.secundario):not(.calif):not(.chip-x):not(.mic):not([role="tab"]):not(.nota-cabecera):not(.subject-card-abrir):not(.subject-card-abrible):not(.color-preset):not(.link-boton):not(.link-como-boton):not(.porque-trigger):not(.metafora-trigger):not(.boton-destructivo):hover:not(:disabled)')
    expect(block).toContain('.boton-link:not(.ghost):not(.secundario):hover')
    expect(block).toContain('.subject-card-abrible:hover')
    expect(block).toMatch(/transform:\s*none/)
  })

  it('.subject-card tiene sombra leve y transición, sin tocar el fondo (conserva subject-tint)', () => {
    expect(prop('.subject-card', 'box-shadow')).toBe('0 1px 3px rgba(0, 0, 0, 0.08)')
    expect(prop('.subject-card', 'transition')).toBe('transform 0.12s, box-shadow 0.12s, border-color 0.12s')
  })

  it('.subject-card-abrible:hover sube 2px, crece la sombra y tiñe el borde sin pisar el filete', () => {
    const sel = '.subject-card-abrible:hover'
    expect(prop(sel, 'transform')).toBe('translateY(-2px)')
    expect(prop(sel, 'box-shadow')).toBe('0 6px 16px rgba(0, 0, 0, 0.14)')
    expect(prop(sel, 'border-top-color')).toBe('color-mix(in srgb, var(--accent) 45%, var(--border))')
    expect(body(sel)).not.toMatch(/(^|[;\s])border-color:/)
    expect(body(sel)).not.toContain('border-left')
  })

  it('el nombre se subraya con separación al pasar sobre la tarjeta', () => {
    const sel = '.subject-card-abrible:hover .subject-card-abrir'
    expect(prop(sel, 'text-decoration')).toBe('underline')
    expect(prop(sel, 'text-underline-offset')).toBe('3px')
  })
})

// Pestañas tipo carpeta (D14, spec subject-study-ui "Materias y Proyectos como pestañas").
// QUÉ: las reglas de .tabs ganan en especificidad al botón global y fijan los valores validados en vivo.
// POR QUÉ: sin ganar a `button` / `button:hover:not(:disabled)` la pestaña saldría como botón teal sólido.
describe('pestañas tipo carpeta (.tabs, D14)', () => {
  const tab = '.tabs > button[role="tab"]'
  const tabHover = '.tabs > button[role="tab"]:hover:not(:disabled)'
  const tabActive = '.tabs > button[role="tab"][aria-selected="true"]'

  it('el contenedor une las pestañas a la tarjeta: -1px abajo, sobre el borde, alineado a la izquierda', () => {
    expect(prop('.tabs', 'display')).toBe('flex')
    expect(prop('.tabs', 'gap')).toBe('4px')
    expect(prop('.tabs', 'margin-bottom')).toBe('-1px')
    expect(prop('.tabs', 'position')).toBe('relative')
    expect(prop('.tabs', 'z-index')).toBe('1')
    expect(prop('.tabs', 'padding-left')).toBe('0')
  })

  it('la pestaña inactiva es transparente, sin borde inferior y con texto apagado', () => {
    expect(specificity(tab)).toBeGreaterThan(specificity('button'))
    expect(prop(tab, 'background')).toBe('transparent')
    expect(prop(tab, 'border-bottom')).toBe('none')
    expect(prop(tab, 'border-radius')).toBe('10px 10px 0 0')
    expect(prop(tab, 'color')).toBe('var(--muted)')
    expect(prop(tab, 'padding')).toBe('9px 16px 8px')
  })

  it('el hover gana al hover global y aclara sin mancha teal', () => {
    expect(specificity(tabHover)).toBeGreaterThanOrEqual(specificity('button:hover:not(:disabled)'))
    expect(prop(tabHover, 'background')).toBe('color-mix(in srgb, var(--surface) 50%, transparent)')
    expect(prop(tabHover, 'color')).toBe('var(--text)')
  })

  it('la activa toma el fondo de la tarjeta, borde superior teal de 4px y negrita fuerte', () => {
    expect(specificity(tabActive)).toBeGreaterThan(specificity(tab))
    expect(prop(tabActive, 'background')).toBe('var(--surface)')
    expect(prop(tabActive, 'border-top')).toBe('4px solid var(--accent-fill)')
    expect(prop(tabActive, 'font-weight')).toBe('800')
    expect(prop(tabActive, 'padding-top')).toBe('7px')
  })

  it('el panel siguiente tiene la esquina superior izquierda recta', () => {
    expect(prop('.tabs + *', 'margin-top')).toBe('0')
    expect(prop('.tabs + *', 'border-top-left-radius')).toBe('0')
  })

  it('no usa --text/--surface dentro de reglas de .topbar', () => {
    for (const r of rules.filter((r) => r.selectors.some((s) => s.includes('.tabs')))) {
      expect(r.selectors.some((s) => s.includes('.topbar'))).toBe(false)
    }
  })

  // Contraste AA del texto en ambos temas: inactiva (--muted sobre --bg y --surface), activa (acento sobre --surface).
  for (const theme of Object.keys(themes) as ThemeName[]) {
    it(`contraste AA del texto de la pestaña (${theme})`, () => {
      const muted = tokenColor(theme, '--muted')
      expect(contrastRatio(muted, tokenColor(theme, '--bg')), 'inactiva sobre --bg').toBeGreaterThanOrEqual(4.5)
      expect(contrastRatio(muted, tokenColor(theme, '--surface')), 'inactiva sobre --surface').toBeGreaterThanOrEqual(4.5)
      const accent = tokenColor(theme, '--accent-text')
      expect(contrastRatio(accent, tokenColor(theme, '--surface')), 'activa').toBeGreaterThanOrEqual(4.5)
    })
  }
})

describe('desplegable "Más": las opciones tienen aire de verdad (D11)', () => {
  // QUÉ: el enlace del desplegable debe ser de bloque (block/flex), no inline.
  // POR QUÉ: en un elemento inline el padding vertical se pinta pero NO empuja a los vecinos,
  // así que las filas seguían apretadas aunque la regla tuviera padding-block (se vio en el
  // navegador: filas de 37px con un paso de 21px).
  it('.app-nav-menu a es un elemento de bloque con padding vertical', () => {
    const b = body('.app-nav-menu a')
    expect(b).toMatch(/padding-block\s*:/)
    expect(b).toMatch(/display\s*:\s*(block|flex)/)
  })

  // QUÉ: la opción activa del desplegable usa la misma señal "columna de luz" que la barra
  // (barra de acento a la izquierda + tinte suave + negrita), no un subrayado inferior.
  // POR QUÉ: un subrayado en una lista vertical se lee como enlace/hover y rompe la coherencia
  // visual con .app-nav > a.activa (change visual-polish-post-unify, spec app-navigation).
  it('.app-nav-menu a.activa usa columna de luz coherente con la barra, sin subrayado inferior', () => {
    const sel = '.app-nav-menu a.activa'
    const shadow = prop(sel, 'box-shadow')
    expect(shadow).not.toMatch(/inset\s+0\s+-3px/)
    expect(shadow).toContain('inset 3px 0 0 var(--accent)')
    expect(accentPct(prop(sel, 'background'))).toBeGreaterThan(0)
    expect(accentPct(prop(sel, 'background'))).toBeLessThanOrEqual(15)
    expect(prop(sel, 'font-weight')).toBe('700')
    // Misma convención de negrita que la barra principal.
    expect(prop(sel, 'font-weight')).toBe(prop('.app-nav > a.activa', 'font-weight'))
  })
})

// Refuerzo (change visual-polish-post-unify): casos borde de la pasada independiente.
// QUÉ: protege dos reglas CSS nuevas: el tinte rojo en reposo de "button.ghost.danger" y la
// opción activa del menú "Más" (barra de acento + tinte). POR QUÉ: son cambios solo visuales,
// así que sin estos tests una edición futura podría quitar el tinte, dejar un botón
// deshabilitado reaccionando al hover, o bajar el contraste del texto sin que nada avise.
describe('refuerzo visual-polish-post-unify: botón de peligro y opción activa de "Más"', () => {
  const themeNames = Object.keys(themes) as ThemeName[]

  it('los tokens --accent, --danger y --danger-text existen y resuelven en todos los temas', () => {
    for (const theme of themeNames) {
      for (const token of ['--accent', '--danger', '--danger-text']) {
        expect(() => tokenColor(theme, token), `${token} en ${theme}`).not.toThrow()
      }
    }
  })

  it('el hover de peligro excluye :disabled, así un botón deshabilitado no sube de tinte', () => {
    const hoverRules = rules.filter((r) => r.selectors.some((s) => s.startsWith('button.ghost.danger:hover')))
    expect(hoverRules.length).toBeGreaterThan(0)
    for (const r of hoverRules) {
      expect(r.selectors.every((s) => !s.startsWith('button.ghost.danger:hover') || s.includes(':not(:disabled)'))).toBe(true)
    }
  })

  it('ninguna regla de reposo de peligro vuelve el fondo transparente ni lo ata a :focus/:hover', () => {
    const restRules = rules.filter((r) => r.selectors.includes('button.ghost.danger'))
    for (const r of restRules) {
      expect(r.body).not.toMatch(/background\s*:\s*(transparent|none)/)
    }
    expect(rules.some((r) => r.selectors.some((s) => /button\.ghost\.danger:(focus|focus-visible)\b/.test(s) && /background/.test(r.body)))).toBe(false)
  })

  it('el tinte de peligro en reposo no excede el del hover ni el 25 %', () => {
    const pct = (v: string) => Number(/var\(--danger\) (\d+)%/.exec(v)![1])
    expect(pct(prop('button.ghost.danger', 'background'))).toBeLessThanOrEqual(25)
    expect(pct(prop('button.ghost.danger:hover:not(:disabled)', 'background'))).toBeLessThanOrEqual(25)
  })

  for (const theme of themeNames) {
    it(`el texto de peligro conserva contraste AA sobre su tinte en reposo (${theme})`, () => {
      const vars = themes[theme]
      const bg = resolveColor(`color-mix(in srgb, var(--danger) 10%, var(--surface))`, vars)
      expect(contrastRatio(tokenColor(theme, '--danger-text'), bg)).toBeGreaterThanOrEqual(4.5)
    })
  }

  it('button.ghost sigue transparente y sin tinte de peligro propio', () => {
    expect(prop('button.ghost', 'background')).toBe('transparent')
    expect(body('button.ghost')).not.toContain('--danger')
  })

  it('el tinte del menú "Más" usa --accent (no --danger ni color fijo) y el de peligro usa --danger', () => {
    expect(prop('.app-nav-menu a.activa', 'background')).toContain('var(--accent)')
    expect(prop('button.ghost.danger', 'background')).toContain('var(--danger)')
  })

  it('la opción activa del menú no declara border-bottom ni text-decoration (sin subrayado)', () => {
    const b = body('.app-nav-menu a.activa')
    expect(b).not.toMatch(/border-bottom|text-decoration|underline/)
  })

  for (const theme of themeNames) {
    it(`la barra de acento del menú "Más" es perceptible contra --surface (${theme})`, () => {
      expect(contrastRatio(tokenColor(theme, '--accent'), tokenColor(theme, '--surface'))).toBeGreaterThanOrEqual(3)
    })
  }
})
