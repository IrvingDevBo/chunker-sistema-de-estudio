// Contraste y estados de los tokens de index.css (spec visual-theme, change polish-ui-and-ux,
// design D9, grupos 7 a 9).
//
// QUÉ: resuelve los tokens de color de los tres bloques de tema (oscuro, claro por media
// query y claro por [data-theme]) y afirma contraste WCAG, escalera de luz, foco y estilos
// de componentes leyendo el CSS fuente.
// POR QUÉ: el contraste no se ve a ojo ni con jsdom (no computa color-mix); medirlo desde
// los tokens evita que un retoque de paleta vuelva a dejar texto o bordes ilegibles.
import { describe, expect, it } from 'vitest'
import {
  contrastRatio,
  css,
  extractBlock,
  lightness,
  resolveColor,
  themes,
  tokenColor,
  type ThemeName,
} from './cssTokens'

const themeNames = Object.keys(themes) as ThemeName[]
const stripComments = (s: string) => s.replace(/\/\*[\s\S]*?\*\//g, '')
const cssNoComments = stripComments(css)

// Texto y variantes de texto: deben leerse (AA, 4.5:1) sobre tarjeta y caja interna.
const textTokens = [
  '--text',
  '--muted',
  '--accent-text',
  '--accent-hover',
  '--danger-text',
  '--success-text',
  '--amber-text',
  '--info-text',
  '--project-text',
]

describe('contraste de texto sobre superficies (AA 4.5:1)', () => {
  for (const theme of themeNames) {
    describe(theme, () => {
      for (const token of textTokens) {
        for (const surface of ['--surface', '--surface-2']) {
          it(`${token} sobre ${surface}`, () => {
            const ratio = contrastRatio(tokenColor(theme, token), tokenColor(theme, surface))
            expect(ratio, `${token} sobre ${surface}: ${ratio.toFixed(2)}`).toBeGreaterThanOrEqual(4.5)
          })
        }
      }
    })
  }
})

describe('límites de controles (--control-border >= 3:1 contra la superficie)', () => {
  for (const theme of themeNames) {
    for (const surface of ['--surface', '--surface-2']) {
      it(`${theme}: --control-border sobre ${surface}`, () => {
        const ratio = contrastRatio(tokenColor(theme, '--control-border'), tokenColor(theme, surface))
        expect(ratio, `${ratio.toFixed(2)}`).toBeGreaterThanOrEqual(3)
      })
    }
  }
})

describe('escalera de luz bg < surface < surface-2 con tinte conservado', () => {
  for (const theme of themeNames) {
    it(`${theme}: cada nivel se separa >= 3.5 de L* del anterior`, () => {
      const [bg, surface, surface2] = ['--bg', '--surface', '--surface-2'].map((t) =>
        lightness(tokenColor(theme, t)),
      )
      expect(surface - bg).toBeGreaterThanOrEqual(3.5)
      expect(surface2 - surface).toBeGreaterThanOrEqual(3.5)
    })

    it(`${theme}: las tres superficies conservan el tinte teal (rojo por debajo de verde y azul)`, () => {
      for (const token of ['--bg', '--surface', '--surface-2']) {
        const [r, g, b] = tokenColor(theme, token)
        expect(r, token).toBeLessThan(Math.min(g, b))
      }
    })
  }
})

// Escenario "La tarjeta destaca sobre la página en modo claro" (change
// polish-header-and-vocabulary, D1).
// QUÉ: exige un salto de luz grande (>= 8 de L*) entre página y tarjeta en claro, y que el
// tinte teal siga siendo perceptible (verde y azul al menos 4 puntos sobre el rojo).
// POR QUÉ: con el salto viejo (~4 de L*) la tarjeta se separaba casi solo por su borde;
// separar por luz sin lavar a blanco neutro deja la jerarquía visible y la identidad del acento.
describe('escalera clara con la tarjeta destacada sobre la página', () => {
  for (const theme of ['light (media)', 'light (data-theme)'] as ThemeName[]) {
    it(`${theme}: la tarjeta sube >= 8 de L* sobre la página`, () => {
      const bg = lightness(tokenColor(theme, '--bg'))
      const surface = lightness(tokenColor(theme, '--surface'))
      expect(surface - bg, (surface - bg).toFixed(2)).toBeGreaterThanOrEqual(8)
    })

    it(`${theme}: el tinte de las tres superficies sigue siendo perceptible`, () => {
      for (const token of ['--bg', '--surface', '--surface-2']) {
        const [r, g, b] = tokenColor(theme, token)
        expect(Math.min(g, b) - r, token).toBeGreaterThanOrEqual(4)
      }
    })
  }
})

// Tokens propios de la barra de navegación (D2): fondo "pizarra" igual en ambos temas.
// QUÉ: la barra lee --nav-* y no la escalera. Se mide AA de sus textos (marca, enlaces,
// saludo y botones usan --nav-text; los textos secundarios, --nav-muted), >= 3:1 del
// subrayado activo y del borde de sus controles, y que su fondo no sea el acento.
// POR QUÉ: desacoplar la barra de --surface evita que un ajuste de superficies la arrastre,
// y no usar el teal de fondo deja a la acción principal como el único teal brillante.
describe('tokens de la barra de navegación (--nav-*)', () => {
  const navTokens = ['--nav-bg', '--nav-text', '--nav-muted', '--nav-control-border', '--nav-active']

  for (const theme of themeNames) {
    describe(theme, () => {
      for (const token of ['--nav-text', '--nav-muted']) {
        it(`${token} sobre --nav-bg (AA 4.5:1)`, () => {
          const ratio = contrastRatio(tokenColor(theme, token), tokenColor(theme, '--nav-bg'))
          expect(ratio, ratio.toFixed(2)).toBeGreaterThanOrEqual(4.5)
        })
      }

      for (const token of ['--nav-active', '--nav-control-border']) {
        it(`${token} sobre --nav-bg (>= 3:1)`, () => {
          const ratio = contrastRatio(tokenColor(theme, token), tokenColor(theme, '--nav-bg'))
          expect(ratio, ratio.toFixed(2)).toBeGreaterThanOrEqual(3)
        })
      }

      it('el fondo de la barra no es el acento ni su relleno', () => {
        const navBg = tokenColor(theme, '--nav-bg')
        expect(navBg).not.toEqual(tokenColor(theme, '--accent'))
        expect(navBg).not.toEqual(tokenColor(theme, '--accent-fill'))
      })
    })
  }

  it('los --nav-* son iguales en ambos temas', () => {
    for (const token of navTokens) {
      const dark = tokenColor('dark', token)
      expect(tokenColor('light (media)', token), token).toEqual(dark)
      expect(tokenColor('light (data-theme)', token), token).toEqual(dark)
    }
  })
})

// Intención del CSS de la barra (D2): .topbar y sus controles leen SOLO --nav-*.
// QUÉ: recorre las reglas cuyo selector toca .topbar/.app-nav (menos el desplegable
// .app-nav-menu) y exige que no usen la escalera de superficies/texto.
// POR QUÉ: si una regla vuelve a leer --surface/--text, la barra vuelve a acoplarse a los
// temas y el texto claro sobre la pizarra se rompe sin que nadie lo note a ojo.
describe('CSS de la barra: solo tokens --nav-*', () => {
  const rules = [...cssNoComments.matchAll(/([^{}]+)\{([^{}]*)\}/g)]
    .map((m) => ({ selector: m[1].trim(), body: m[2] }))
    .filter((r) => /\.topbar|\.app-nav/.test(r.selector) && !/\.app-nav-menu/.test(r.selector))

  it('.topbar usa --nav-bg como fondo', () => {
    expect(extractBlock(cssNoComments, '.topbar {')).toContain('background: var(--nav-bg)')
  })

  it('ninguna regla de la barra referencia la escalera de superficies o texto', () => {
    const offenders = rules.filter((r) => /var\(--(surface|surface-2|text|muted|border|control-border)\)/.test(r.body))
    expect(offenders.map((r) => r.selector)).toEqual([])
  })

  it('el desplegable "Más" conserva --surface', () => {
    expect(extractBlock(cssNoComments, '.app-nav-menu {')).toContain('var(--surface)')
  })
})

describe('foco de teclado visible (>= 3:1 en ambos temas, también sobre teal)', () => {
  for (const theme of themeNames) {
    it(`${theme}: el anillo se distingue de las superficies`, () => {
      for (const surface of ['--bg', '--surface', '--surface-2']) {
        const ratio = contrastRatio(tokenColor(theme, '--focus-ring'), tokenColor(theme, surface))
        expect(ratio, `--focus-ring sobre ${surface}: ${ratio.toFixed(2)}`).toBeGreaterThanOrEqual(3)
      }
    })

    it(`${theme}: el halo separa el anillo de un relleno teal`, () => {
      const halo = tokenColor(theme, '--focus-halo')
      expect(contrastRatio(halo, tokenColor(theme, '--accent-fill'))).toBeGreaterThanOrEqual(3)
      expect(contrastRatio(halo, tokenColor(theme, '--focus-ring'))).toBeGreaterThanOrEqual(3)
    })
  }

  it('hay una regla :focus-visible global que usa el anillo y el halo', () => {
    const rule = /(?:^|\n)\s*:focus-visible\s*\{([^}]*)\}/.exec(cssNoComments)
    expect(rule, 'falta la regla :focus-visible global').not.toBeNull()
    expect(rule![1]).toContain('var(--focus-ring)')
    expect(rule![1]).toContain('var(--focus-halo)')
  })
})

describe('los dos bloques de modo claro declaran los mismos tokens nuevos', () => {
  const media = themes['light (media)']
  const attribute = themes['light (data-theme)']
  const lightBlockMedia = extractBlock(css, '@media (prefers-color-scheme: light)')
  const lightBlockAttr = extractBlock(css, ":root[data-theme='light']")
  for (const token of [
    '--control-border',
    '--accent-text',
    '--success-text',
    '--amber-text',
    '--danger-text',
    '--project-text',
    '--focus-ring',
    '--focus-halo',
    '--code-bg',
    '--code-text',
  ]) {
    it(`${token} coincide entre media query y [data-theme]`, () => {
      expect(lightBlockMedia).toContain(`${token}:`)
      expect(lightBlockAttr).toContain(`${token}:`)
      expect(media[token]).toBe(attribute[token])
    })
  }
})

describe('rellenos fijados por visual-theme (no cambian)', () => {
  const fills = ['--accent', '--danger', '--amber', '--green', '--info', '--project']
  it('los hex de relleno de estado y acento siguen intactos', () => {
    expect(fills.map((t) => themes.dark[t])).toEqual([
      '#0d9488',
      '#ef4444',
      '#f59e0b',
      '#22c55e',
      '#3b82f6',
      '#b06a4f',
    ])
    expect(fills.map((t) => themes['light (data-theme)'][t])).toEqual([
      '#0f766e',
      '#b91c1c',
      '#b45309',
      '#15803d',
      '#1d4ed8',
      '#9a5a3f',
    ])
  })
})

// --- Estilos de componentes (grupos 8 y 9): reglas leídas del CSS fuente ---

// Cuerpo de la primera regla cuyo selector es exactamente `selector`.
function ruleBody(selector: string): string {
  const escaped = selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  const m = new RegExp(`(?:^|\\})\\s*${escaped}\\s*\\{([^}]*)\\}`, 'm').exec(cssNoComments)
  if (!m) throw new Error(`No se encontró la regla: ${selector}`)
  return m[1]
}

describe('tipografía (8.1)', () => {
  it('ningún tamaño de fuente fijo: todo sale de tokens', () => {
    expect(cssNoComments.match(/font-size:\s*[0-9]/g) ?? []).toHaveLength(0)
  })

  it('el texto de lectura usa --text-base, no --text-sm', () => {
    for (const selector of [
      '.card-texto',
      '.transcripcion',
      '.porque-panel',
      '.prompt-feynman',
      '.aviso-limitacion',
      '.aviso-ilusion',
      '.metafora-panel',
      '.privacidad',
    ]) {
      expect(ruleBody(selector), selector).toContain('font-size: var(--text-base)')
    }
  })

  it('los párrafos de descripción (p.muted) se leen a --text-base y los metadatos siguen en --text-sm', () => {
    expect(ruleBody(':where(p).muted')).toContain('font-size: var(--text-base)')
    expect(ruleBody('.muted')).toContain('font-size: var(--text-sm)')
  })
})

describe('panel de estadísticas del tablero (8.2)', () => {
  it('las cifras van en cuadrícula con número y etiqueta alineados al inicio', () => {
    expect(ruleBody('.hoy-global .stats-fila')).toContain('display: grid')
    expect(ruleBody('.hoy-global .stat')).toContain('align-items: flex-start')
  })

  it('los botones del panel tienen igual ancho', () => {
    const body = ruleBody('.hoy-global .cta-botones')
    expect(body).toContain('display: grid')
    expect(body).toMatch(/grid-template-columns:\s*repeat\(/)
    expect(ruleBody('.hoy-global .boton-link')).toContain('text-align: center')
  })
})

describe('componentes reconocibles (9.1)', () => {
  it('los botones secundarios usan --control-border', () => {
    expect(ruleBody('button.ghost')).toContain('var(--control-border)')
    // Desde D12 la regla está agrupada con button.secundario y el borde mezcla acento con el token.
    expect(cssNoComments).toMatch(/\.boton-link\.secundario,\s*button\.secundario\s*\{[^}]*var\(--control-border\)/)
  })

  it('los campos usan --control-border', () => {
    expect(ruleBody('input')).toContain('var(--control-border)')
    expect(cssNoComments).toMatch(/\bselect\b[^{]*\{[^}]*var\(--control-border\)/)
  })

  it('el botón deshabilitado cambia más que la opacidad', () => {
    const body = ruleBody('button:disabled')
    expect(body).toContain('opacity')
    expect(body).toMatch(/grayscale|background/)
    expect(body).toContain('cursor: not-allowed')
  })

  it('la etiqueta de estado (.chip) no tiene apariencia de botón', () => {
    const body = ruleBody('.chip')
    expect(body).not.toContain('border-radius: var(--radius-pill)')
    expect(body).not.toMatch(/background:\s*var\(--surface/)
    expect(body).not.toContain('var(--fw-semibold)')
  })

  it('la etiqueta de estado (.chip) deja aire con el texto anterior', () => {
    // Sin fondo ni borde, el margen es lo único que la separa del dato vecino
    // ("0 sin cerrar" + "1 en práctica" se leía pegado en la página de la materia).
    expect(ruleBody('.chip')).toMatch(/margin-inline-start:\s*var\(--space-2\)/)
  })

  it('el tipo de materia actual se marca en la página de la materia', () => {
    // El estilo "activo" vivía bajo .tipo-materia (Biblioteca); al mudar el control a
    // SubjectPage (.configuracion-materia) ningún botón se veía como el elegido.
    const body = ruleBody('.configuracion-materia button.activo')
    expect(body).toContain('var(--accent)')
    expect(body).toContain('var(--text)')
  })

  it('existe la variante .danger visible de entrada para Eliminar y el ✕ de tarjeta', () => {
    expect(ruleBody('button.ghost.danger')).toContain('var(--danger-text)')
    expect(ruleBody('button.chip-x.danger')).toContain('var(--danger-text)')
    expect(ruleBody('button.chip-x.danger')).toMatch(/min-(width|height)/)
  })

  it('las clases que quedaron sin estilo ya tienen regla', () => {
    for (const selector of ['.estado-vacio-biblioteca', '.etiqueta-estimacion', '.zona-peligro']) {
      expect(ruleBody(selector).trim().length, selector).toBeGreaterThan(0)
    }
  })
})

describe('botones de calificación del repaso (9.3)', () => {
  it('son más grandes que un botón normal y conservan la pista y el intervalo', () => {
    const body = ruleBody('button.calif')
    expect(body).toMatch(/min-width:\s*(1[0-9]{2}px|[6-9]rem)/)
    expect(body).toContain('min-height')
    expect(ruleBody('button.calif kbd')).toBeDefined()
    expect(ruleBody('button.calif .calif-intervalo')).toContain('display: block')
  })
})

describe('bloque de código (11.1, design D11)', () => {
  it('el <code> es de bloque, con interlineado propio y ligaduras desactivadas', () => {
    const body = ruleBody('.bloque-codigo code')
    expect(body).toContain('display: block')
    expect(body).toMatch(/line-height:\s*[0-9.]+\s*;/)
    // "none" apaga también calt, que es como Cascadia Code dibuja <= como ≤.
    expect(body).toContain('font-variant-ligatures: none')
  })

  for (const theme of themeNames) {
    describe(theme, () => {
      it('el texto de código se lee sobre su fondo (AA 4.5:1)', () => {
        const ratio = contrastRatio(tokenColor(theme, '--code-text'), tokenColor(theme, '--code-bg'))
        expect(ratio, ratio.toFixed(2)).toBeGreaterThanOrEqual(4.5)
      })

      it('el botón Copiar tiene texto AA y borde >= 3:1 sobre el fondo del bloque', () => {
        const body = ruleBody('.bloque-codigo-copiar')
        expect(body).toContain('var(--control-border)')
        expect(body).toContain('var(--accent-text)')
        const bg = tokenColor(theme, '--code-bg')
        expect(contrastRatio(tokenColor(theme, '--accent-text'), bg)).toBeGreaterThanOrEqual(4.5)
        expect(contrastRatio(tokenColor(theme, '--control-border'), bg)).toBeGreaterThanOrEqual(3)
      })
    })
  }
})

// Sanidad del propio resolutor (si falla, los tests de arriba no significan nada).
// unify-design-system-across-app (grupos 4 y 5): controles nativos y header con estilo propio.
// QUÉ: contraste de la marca del checkbox, del indicador activo del nav y del texto del "Más".
// NOTA: la marca blanca sobre --accent-fill YA cumplía al redactar el change (5,5:1); la aserción
// nace en verde y queda como guardia contra un retoque de la paleta.
describe('controles nativos y header (unify-design-system-across-app)', () => {
  for (const theme of themeNames) {
    it(`${theme}: la marca blanca del checkbox marcado sobre --accent-fill cumple 3:1`, () => {
      const ratio = contrastRatio(resolveColor('#fff', themes[theme]), tokenColor(theme, '--accent-fill'))
      expect(ratio, ratio.toFixed(2)).toBeGreaterThanOrEqual(3)
    })

    it(`${theme}: el indicador activo del nav (--nav-indicator sobre --nav-bg) alcanza 3:1`, () => {
      const ratio = contrastRatio(tokenColor(theme, '--nav-indicator'), tokenColor(theme, '--nav-bg'))
      expect(ratio, ratio.toFixed(2)).toBeGreaterThanOrEqual(3)
    })

    it(`${theme}: el texto del desplegable "Más" (--text sobre --surface) cumple AA`, () => {
      const ratio = contrastRatio(tokenColor(theme, '--text'), tokenColor(theme, '--surface'))
      expect(ratio, ratio.toFixed(2)).toBeGreaterThanOrEqual(4.5)
    })
  }

  it('la marca del checkbox se centra por porcentajes y ninguna regla le cambia el tamaño', () => {
    const mark = /input\[type='checkbox'\]:checked::after\s*\{([^}]*)\}/.exec(cssNoComments)![1]
    expect(mark).toMatch(/left:\s*50%/)
    expect(mark).toMatch(/translate\(-50%,\s*-50%\)/)
    // Una regla `.check input { width }` ganaba por orden y dejaba la marca descentrada.
    expect(cssNoComments).not.toMatch(/\.check input\s*\{[^}]*width/)
    // `.row-form input { flex: 1 1 180px }` estiraba la casilla de la mezcla a 93px de ancho.
    expect(cssNoComments).toContain(".row-form input:not([type='color']):not([type='checkbox']):not([type='radio'])")
  })

  it('checkbox y radio quitan la apariencia nativa con un bloque propio', () => {
    expect(cssNoComments).toMatch(/input\[type='checkbox'\],\s*input\[type='radio'\]\s*\{[^}]*appearance:\s*none;/)
  })
})

describe('resolutor de tokens', () => {
  it('resuelve color-mix anidado con var() y white/black', () => {
    expect(resolveColor('color-mix(in srgb, #000000 50%, white)', {})).toEqual([127.5, 127.5, 127.5])
    expect(
      resolveColor('var(--b)', { '--a': '#ff0000', '--b': 'color-mix(in srgb, var(--a) 100%, black)' }),
    ).toEqual([255, 0, 0])
  })
})
