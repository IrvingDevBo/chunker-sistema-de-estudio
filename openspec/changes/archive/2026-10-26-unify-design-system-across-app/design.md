# Design

> Nivel de detalle alto a propósito: el apply puede correrlo un modelo menor
> (Haiku/Sonnet), así que aquí van los valores, selectores y rutas exactos. Ver
> `proposal.md — Why` para la motivación y los deltas de spec para los requisitos.
> Todos los valores de CSS fueron validados en vivo con Irving (Claude en Chrome,
> claro y oscuro) durante `/opsx explore`.

## Context

- Todo el CSS vive en un único archivo: `frontend/src/index.css` (~2875 líneas).
- Hoy el **relieve del primario** está acotado a selectores del hub
  (`index.css` ~L1224): `.cta-botones > .boton-link:not(.secundario)` y
  `.subject-card-acciones button:not(.ghost)`. Fuera de esos contenedores, un
  `button` sólido (regla base `button{}` L299, `background: var(--accent-fill)`)
  sale **plano**.
- `.secundario` (L1252) y `.ghost` (L323) ya existen y son globales. `.pequeno`
  (L2052) es solo un modificador de tamaño y compone con `.secundario`.
- La clase `.ghost` está **sobrecargada**: la usan acciones de contenido,
  toggles (`ghost ... activo`), acciones de peligro (`ghost danger`), la barra de
  navegación y "Salir de la sesión".
- Las cajas de `select`/`input[type=time|date|number]` ya heredan el estilo del
  tema por las reglas globales `input{}` (L277) y `select,textarea{}` (L772); el
  único control que de verdad se ve nativo es el **checkbox/radio** y el
  **`input[type=file]`** ("Elegir archivos").
- El header: `.topbar` (L389, `padding: var(--space-4) var(--space-6)`,
  `align-items:center`), `.app-nav a` (L526), activo con
  `box-shadow: inset 0 -3px 0 var(--nav-active)` (L535). El "Más" es un `<button>`
  dentro de `.app-nav-mas`; su desplegable es `.app-nav-menu`.
- La marca es `🧠 Chunker` (emoji) en `AppNavigation.tsx:68`, `LoginPage.tsx:38`,
  `RegisterPage.tsx:35`.

## Goals / Non-Goals

**Goals:** una sola línea de diseño en toda la app para botones, el selector de
archivos, los checkbox/radio y el header, con verificación visual claro/oscuro.

**Non-Goals (fuera de alcance → BACKLOG):** reestilar toggles (`ghost activo`:
"La saqué/La fallé", vista de Métricas, tipo de materia, tema en SetupForm);
tocar "Eliminar"/acciones `ghost danger`; construir componentes propios para los
**popups** nativos (calendario, reloj, lista del `select`); los emojis 🧠 de
prosa (BridgePage, fases del pomodoro).

## Decisions

### D1 — Relieve del primario a la base (no solo en el hub)

Generalizar la regla de relieve para que la tome **todo** botón de acción sólido.
En `index.css`, el bloque del hub (~L1224-1248) se reescribe a selectores de base
con exclusiones explícitas (manteniendo los mismos valores ya validados):

```css
/* PRIMARIO: acento sólido con relieve, en toda la app */
button:not(.ghost):not(.secundario):not(.calif):not(.chip-x):not(.mic):not([role="tab"]):not(.nota-cabecera):not(.subject-card-abrir):not(.subject-card-abrible),
.boton-link:not(.ghost):not(.secundario) {
  border-bottom: 3px solid color-mix(in srgb, var(--accent-fill) 65%, black);
  box-shadow:
    0 2px 4px rgba(0, 0, 0, 0.18),
    0 6px 14px color-mix(in srgb, var(--accent-fill) 25%, transparent);
  transition: transform 0.08s, box-shadow 0.08s, background-color 0.08s;
}
/* hover/active: idénticos a los del hub actual */
button:not(.ghost):not(.secundario):not(.calif):not(.chip-x):not(.mic):not([role="tab"]):not(.nota-cabecera):not(.subject-card-abrir):not(.subject-card-abrible):hover:not(:disabled),
.boton-link:not(.ghost):not(.secundario):hover {
  transform: translateY(-1px);
  box-shadow:
    0 4px 8px rgba(0, 0, 0, 0.2),
    0 10px 20px color-mix(in srgb, var(--accent-fill) 30%, transparent);
}
/* …:active:not(:disabled) → transform: translateY(1px); box-shadow: 0 1px 2px rgba(0,0,0,.2); */
```

**Exclusiones (por qué):** `.ghost`/`.secundario` tienen su propio estilo;
`.calif` son los 4 colores semánticos de calificación; `.chip-x` (cerrar chip),
`.mic` (dictado), `[role="tab"]` (pestañas), `.nota-cabecera`, `.subject-card-*`
(cabeceras/tarjetas clicables) NO son botones de acción sólidos. El bloque
`@media (prefers-reduced-motion)` (L1317) debe listar los nuevos selectores para
anular el `transform` (igual que hoy anula los del hub).

*Alternativa descartada:* dar el relieve a `button{}` sin exclusiones — pintaría
relieve sobre chips, tabs y cabeceras. Por eso la lista de `:not()`.

### D2 — Dos niveles que parecen botón; `ghost` de acción → `secundario`

El `.ghost` deja de ser el "terciario por defecto" de las acciones. Regla de
conversión (en el **markup**, no en CSS) aplicada archivo por archivo
(inventario completo en `tasks.md`):

- `className="ghost"` → `className="secundario"`
- `className="ghost pequeno"` → `className="secundario pequeno"`

**NO se cambian (quedan `ghost`):**
1. Cualquiera con `danger` (`ghost danger`, `ghost danger pequeno`) → peligro, va a BACKLOG.
2. **Toggles**: className como plantilla con `activo` (p. ej.
   `` `ghost ${x ? 'activo' : ''}` ``) → BACKLOG.
3. **"Salir de la sesión"** (`boton-link ghost pequeno` en `ReviewPage` e
   `InterleavePage`) → terciario justificado (spec `visual-theme`: "Salir de la
   sesión es una acción terciaria"; LHTL: no debe competir con recordar).
4. La **barra de navegación** (`AppNavigation.tsx`: "Más", ThemeToggle,
   "Cerrar sesión", hamburguesa) → patrón de menú/chrome (ver D5).

`.secundario` y `.pequeno` ya existen y componen; no hay CSS nuevo para esto.

*Riesgo (ver Risks):* pantallas densas (SubjectPage lista de temas, CardsEditor,
NoteDetail) con muchos `ghost` chicos pueden verse recargadas al pasar a tinte;
se valida visualmente en el apply.

### D3 — Componente `FilePicker`

Nuevo `frontend/src/shared/components/FilePicker.tsx`: oculta el `input[type=file]`
nativo y muestra un botón `secundario` + el nombre del archivo. Reemplaza los 3
usos nativos. Esqueleto:

```tsx
type Props = {
  accept?: string
  multiple?: boolean
  onFiles: (files: { name: string; content: string }[]) => void
  idleLabel?: string // por defecto "Elegir archivo…" / "Elegir archivos…" según multiple
}
export function FilePicker({ accept, multiple, onFiles, idleLabel }: Props) {
  const ref = useRef<HTMLInputElement>(null)
  const [nombre, setNombre] = useState('Ningún archivo seleccionado')
  async function leer(e: ChangeEvent<HTMLInputElement>) {
    const files = Array.from(e.target.files ?? [])
    setNombre(!files.length ? 'Ningún archivo seleccionado'
      : files.length === 1 ? files[0].name : `${files.length} archivos`)
    onFiles(await Promise.all(files.map(async f => ({ name: f.name, content: await f.text() }))))
  }
  return (
    <span className="file-picker">
      <input ref={ref} type="file" accept={accept} multiple={multiple} onChange={leer} hidden />
      <button type="button" className="secundario" onClick={() => ref.current?.click()}>
        <AttachIcon className="icon" aria-hidden="true" /> {idleLabel ?? (multiple ? 'Elegir archivos…' : 'Elegir archivo…')}
      </button>
      <span className="file-picker-nombre muted">{nombre}</span>
    </span>
  )
}
```

CSS nuevo (`.file-picker`): `display:inline-flex; align-items:center;
gap: var(--space-3); margin-block: var(--space-2) var(--space-4);`
(el margen inferior resuelve el "apretón" que notó Irving entre el selector y
"Importar"). `AttachIcon` = un icono de clip de lucide (p. ej. `Paperclip`).

Mantiene la semántica actual: `ImportPage` lee `name + content`; `ImportIntoSubject`
lee un solo archivo. El componente entrega exactamente ese shape.

### D4 — Checkbox / radio con estilo propio

Las cajas de `select`/`time`/`date`/`number` ya quedan bien por las reglas
globales; solo falta checkbox/radio. CSS nuevo (bloque junto a los controles):

```css
input[type='checkbox'], input[type='radio'] {
  appearance: none; -webkit-appearance: none;
  width: 18px; height: 18px; flex: 0 0 auto; vertical-align: middle;
  margin: 0 var(--space-1) 0 0; padding: 0;
  border: 1px solid var(--control-border); background: var(--surface);
  cursor: pointer; position: relative;
}
input[type='checkbox'] { border-radius: 5px; }
input[type='radio'] { border-radius: 50%; }
input[type='checkbox']:hover, input[type='radio']:hover {
  border-color: color-mix(in srgb, var(--accent) 60%, var(--control-border));
}
input[type='checkbox']:checked, input[type='radio']:checked {
  background: var(--accent-fill); border-color: var(--accent-fill);
}
input[type='checkbox']:checked::after {
  content: ''; position: absolute; left: 5px; top: 1px;
  width: 5px; height: 10px; border: solid #fff; border-width: 0 2px 2px 0;
  transform: rotate(45deg);
}
input[type='radio']:checked::after {
  content: ''; position: absolute; left: 50%; top: 50%;
  width: 8px; height: 8px; border-radius: 50%; background: #fff;
  transform: translate(-50%, -50%);
}
```

OJO: la regla global `input{}` (L277) fija `height: 2.55rem` — hay que asegurar
que estos selectores de checkbox/radio la ganen en especificidad (lo hacen:
`input[type='checkbox']` tiene más especificidad que `input`). El foco de teclado
lo cubre el `:focus-visible` global (L354).

### D5 — Header: columna de luz, alto, centrado óptico, "Más" y desplegable

Reescribir el bloque del header en `index.css`. Valores finales validados:

```css
.topbar {
  /* conservar lo demás (sticky, sombra, nav-bg); cambiar alto y alineación */
  align-items: stretch;
  padding-top: 0; padding-bottom: 0;      /* el alto lo da min-height */
  min-height: 72px;                        /* "ancho" que pidió Irving */
  /* padding horizontal se mantiene: padding-left/right: var(--space-6) */
}
.topbar > .brand { align-self: center; font-size: 1.55rem; display: inline-flex; align-items: center; gap: var(--space-2); }
.topbar-right { align-self: center; }

.app-nav { align-items: stretch; gap: 2px; }
.app-nav .app-nav-mas { display: flex; align-items: stretch; }

/* IMPORTANTE: pasar `.app-nav a` (L526,473) a `.app-nav > a` para NO pisar los
   enlaces del desplegable (ese era el bug del menú "blanco"). */
.app-nav > a, .app-nav .app-nav-mas > .ghost {
  display: flex; align-items: center; gap: 7px;
  border: none; box-shadow: none; border-radius: 0;
  color: var(--nav-text);
}
.app-nav > a { padding: 14px 16px 6px; }                 /* centrado óptico ~4px bajo el centro */
.app-nav .app-nav-mas > .ghost { padding: 16px 16px 4px; } /* +2px: iguala el baseline del <button> con los <a> */
.app-nav > a:hover, .app-nav .app-nav-mas > .ghost:hover {
  background: color-mix(in srgb, var(--nav-text) 8%, transparent); color: #fff;
}

/* Activo = COLUMNA DE LUZ (reemplaza el box-shadow inset del subrayado, L535) */
.app-nav > a.activa, .app-nav .ghost.activa {
  font-weight: 700; color: #fff; box-shadow: none; border: none; border-radius: 0;
  background:
    linear-gradient(to top, color-mix(in srgb, var(--accent) 58%, transparent), transparent 68%),
    linear-gradient(to top, color-mix(in srgb, var(--accent) 95%, transparent), transparent 80%) left / 2px 100% no-repeat,
    linear-gradient(to top, color-mix(in srgb, var(--accent) 95%, transparent), transparent 80%) right / 2px 100% no-repeat;
}

/* Desplegable "Más" con color del tema (ya no blanco plano), compacto */
.app-nav-menu {
  background: var(--surface); border: 1px solid var(--border); border-radius: 10px;
  box-shadow: 0 10px 26px rgba(0, 0, 0, 0.3); padding: 5px; margin-top: 4px; min-width: 166px;
}
.app-nav-menu li { list-style: none; margin: 0; }
.app-nav-menu a { color: var(--text); border-radius: 6px; padding: 7px 11px; display: block; background: transparent; border: none; font-size: 0.9rem; }
.app-nav-menu a:hover { background: var(--surface-2); color: var(--text); }
```

**Baseline de "Más" (por qué el padding 16/4):** el `<button>` renderiza su texto
con una caja ~17px de alto vs ~21px de los enlaces `<a>` (line-height distinto),
dejando su baseline 2.5px más arriba; `line-height` no lo corrigió en la prueba,
el nudge de padding sí (medido: baseline de "Más" y "Biblioteca" ambos en y≈50.5).

### D6 — Iconos (en `frontend/src/shared/icons.ts`)

- `Drama as PracticeIcon` → `Dumbbell as PracticeIcon` (afecta nav "Practicar" y
  SubjectPage "Practicar": mismo significado, OK).
- `… as ReviewIcon` → `CalendarDays as ReviewIcon`. **Decisión explícita:**
  `ReviewIcon` es el icono único de "repaso" en TODA la app (nav, SettingsPage
  "Repaso antes de dormir", ReviewLaunchPage "Repasar todo", SubjectPeekModal,
  DashboardPage ×3, SubjectPage "Repaso espaciado"). Cambiarlo a calendario aplica
  el icono a todos esos puntos de forma consistente ("un icono por significado").
  Irving solo mencionó el nav; se marca para su visto bueno en la revisión.
- Marca: importar `BrainCog as BrandIcon` y reemplazar el emoji `🧠` por
  `<BrandIcon className="brand-icon" aria-hidden="true" />` en los **3** sitios de
  marca (`AppNavigation.tsx:68`, `LoginPage.tsx:38`, `RegisterPage.tsx:35`). CSS:
  `.brand-icon { width: 1.4em; height: 1.4em; }` (hereda `currentColor` = blanco
  sobre la barra). Los `🧠` de prosa (BridgePage, fases) NO se tocan.
- `AttachIcon` (clip) para el `FilePicker` (D3): importar `Paperclip as AttachIcon`.

Actualizar `shared/icons.test.ts` si verifica nombres exportados (ya chequea
`ReviewIcon`/`PracticeIcon` existen — siguen existiendo, solo cambia el glifo).

### D7 — Tests de intención

- `buttonHierarchy.test.ts`: hoy afirma el relieve sobre selectores del hub.
  Agregar: (a) que el **primario base** (`button` sin `.ghost`/`.secundario`/
  `.calif`…) declara `border-bottom` + `box-shadow` con halo; (b) que el relieve ya
  no depende de `.cta-botones`. Ajustar las aserciones de especificidad que
  referencian los selectores viejos del hub.
- `tokenContrast.test.ts`: agregar (a) el color del indicador activo del nav
  (acento sobre `--nav-bg`) ≥ 3:1; (b) la marca del checkbox (`#fff` sobre
  `--accent-fill`) con contraste suficiente; (c) texto del desplegable
  (`--text` sobre `--surface`) AA en ambos temas.

## Risks / Trade-offs

- [Pantallas densas recargadas] SubjectPage (temas), CardsEditor, NoteDetail tienen
  muchos `ghost` chicos; al pasar a `secundario` podrían verse ruidosas. →
  Verificación visual en el apply (screenshots claro/oscuro); si recarga, esos
  botones chicos pueden quedar en una variante `secundario` más tenue (decisión del
  apply, anotada), sin cambiar la regla.
- [Relieve en botones no deseados] la lista de `:not()` de D1 es la mitigación;
  verificar que chips, tabs, `.calif` y cabeceras siguen sin relieve.
- [ReviewIcon global] cambia el icono de "repaso" en 8+ puntos; es lo correcto por
  "un icono por significado", pero se confirma con Irving en la revisión del propose.
- [`.app-nav a` → `.app-nav > a`] si algún estilo dependía del descendiente, revisar;
  el objetivo es justamente dejar de pisar `.app-nav-menu a`.
- [Especificidad checkbox vs `input{height:2.55rem}`] mitigado por mayor
  especificidad de `input[type='checkbox']`; verificar en navegador.

## Migration Plan

Cambio solo de frontend, sin datos ni backend ni Puente. Despliegue normal del
front. Rollback = revertir el commit. Verificación: visual (claro/oscuro) + los
tests de intención. Contra base de prueba aislada, nunca la real.

## Open Questions

Ninguna que cambie specs, enfoque o tareas. La intensidad final en pantallas
densas (Risk 1) y el visto bueno de `ReviewIcon` global se resuelven en la
revisión visual del apply, sin alterar el plan.
