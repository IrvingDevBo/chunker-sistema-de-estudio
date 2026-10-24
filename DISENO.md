# 🎨 DISENO.md — Sistema de diseño del frontend

> **Para qué sirve:** plan aprobado para dar al frontend una base de tokens
> (tipografía, espaciado, radios, color) y arreglar la jerarquía/UX de las
> pantallas. Es el documento de referencia para los changes `add-design-tokens`
> (Change 1), la jerarquía del tablero (Change 2) y los arreglos UX por pantalla
> (Change 3). Tipo 📸 Snapshot: se edita a medida que se aplican los changes.
>
> **Estado:** plan aprobado (2026-10-14). Los valores de las tablas son finales
> salvo donde se marca "pendiente de OK antes del apply".

---

## 0. Método

Todo esto son **refactors/UI**: NO generan spec (`skip_specs`) y NO llevan TDD de
unidad. **La verificación es VISUAL**: se comparan screenshots antes/después
(baseline en `docs/ui-baseline/`, fuera del repo por `.gitignore`).

El Change 1 va en **dos movimientos**:

- **(a) Tokenizar al valor ACTUAL** → se crea la capa `:root` y cada literal se
  reemplaza por un token cuyo valor *es* el literal de hoy. Diff enorme, render
  idéntico. Criterio de éxito: screenshot antes == después.
- **(b) Colapsar a la escala** → se reducen los tokens a los valores finales de
  este documento. Acá sí cambian píxeles, de forma mínima e intencional; cada
  snap se revisa contra el baseline.

> Los **nombres de token van en inglés** (regla de `CLAUDE.md`); los comentarios,
> esta doc y la UI visible, en español.

---

## 1. Tablas de decisión (valores finales)

### 1a. Tipografía — 6 tamaños

| Token | Valor | px | Absorbe (literal actual) | Uso |
|---|---|---|---|---|
| `--text-xs` | 0.75rem | 12 | 0.7, 0.75, 0.75em | server-status, lang de código, etiqueta de barra |
| `--text-sm` | 0.875rem | 14 | 0.78, 0.8, 0.85, 0.85em, 0.88, 0.9, 0.9em, 0.925, 0.95 | texto `muted`, ayuda, chips, metadatos, labels |
| `--text-base` | 1rem | 16 | 1, inherit | cuerpo, inputs, botones (default) |
| `--text-md` | 1.125rem | 18 | 1.05, 1.15 | respuesta, logro-recompensa, objetivo-bloque |
| `--text-lg` | 1.375rem | 22 | 1.3, 1.35, 1.4 | brand, racha, stat-numero, encabezados |
| `--text-xl` | 1.625rem | 26 | 1.5 | pregunta de repaso (el prompt más grande) |

Escala: **12 · 14 · 16 · 18 · 22 · 26**. El par lg/xl se separó a 22/26 (no 22/24)
para que haya un escalón real; conviven en `/repaso-espaciado` (brand del topbar + pregunta).

> **Display, fuera de la escala de lectura:** los dos relojes
> `clamp(4rem,18vw,9rem)` (`.timer-grande`) y `clamp(5rem,22vw,12rem)`
> (`.descanso-timer`) se conservan como tokens aparte (`--timer-focus`,
> `--timer-break`). No entran en los 6.
>
> **Matiz para move (a):** `h1/h2` hoy **no tienen `font-size`** (usan el default
> del navegador: h2≈24px, h1≈32px). Al tokenizar hay que fijarles su tamaño
> actual explícito para no redimensionarlos en silencio; el colapso a la escala
> se decide en move (b).

### 1b. Pesos — 3

| Token | Valor | Absorbe | Nota |
|---|---|---|---|
| `--fw-regular` | 400 | 400 | — |
| `--fw-semibold` | 600 | 500, 600 | el único 500 (`button.ghost`) sube a 600 |
| `--fw-bold` | 700 | **650**, 700 | h1/h2, racha, pregunta pasan de 650→700 |

Se **elimina el 650** y se absorbe el 500.

### 1c. Espaciado — escala base 4px

| Token | rem | px | Bucket que absorbe (rem) |
|---|---|---|---|
| `--space-1` | 0.25 | 4 | 0.05, 0.1, 0.15, 0.2, 0.25 |
| `--space-2` | 0.5 | 8 | 0.3, 0.35, 0.4, 0.5 |
| `--space-3` | 0.75 | 12 | 0.55, 0.6, 0.65, 0.7, 0.75 |
| `--space-4` | 1 | 16 | 0.8, 0.85, 0.9, 1, 1.05, 1.1 |
| `--space-6` | 1.5 | 24 | 1.25, 1.3, 1.5 |
| `--space-8` | 2 | 32 | 2 |
| `--space-12` | 3 | 48 | 3 |

Los paddings compuestos se arman con estos (input `0.6rem 0.75rem` →
`var(--space-3) var(--space-3)`; card `1.5rem` → `var(--space-6)`). Nada rompe
layout; el reflow mínimo es lo que documentan los screenshots.

### 1d. Radios — 2 + 2 primitivas de forma

| Token | Valor | Absorbe | Uso |
|---|---|---|---|
| `--radius-sm` | 8px | 4, 6, 8 | inputs, chips, botones, bloques de código, avisos |
| `--radius-lg` | 12px | 10, 12 | tarjetas, paneles grandes |
| `--radius-pill` *(forma)* | 999px | 999px | chips-píldora, banner, server-status |
| *(círculo)* | 50% | 50% | dots, swatch de color, ícono ¿por qué? |

Las dos últimas NO son "radios de la escala", son primitivas de forma.
Caso borde: `0 8px 8px 0` (metafora-panel) → radio-sm en un solo lado.

### 1e. Color — ~12 tokens núcleo + semáforo semántico

**Núcleo:**

| Token | Valor | Nota |
|---|---|---|
| `--bg` | #0f1117 | fondo |
| `--surface` | #181b24 | gris 1 |
| `--surface-2` | #1f2330 | gris 2 |
| `--border` | #2a2f3e | borde |
| `--text` | #e7e9ee | texto claro |
| `--muted` | #9aa1b2 | texto tenue |
| `--accent` | #7c3aed | morado |
| `--accent-hover` | #8b5cf6 | morado hover |
| `--danger` | #ef4444 | rojo |
| `--amber` | #f59e0b | token nuevo — hoy es literal suelto ×8 |
| `--green` | #22c55e | **fusiona** #34d399 (verde teal de `.ok`/`.barra-consumido`) |
| `--info` | #0ea5e9 | azul-cielo (borde de bitácora) |

**Semáforo de calificación (semántico, se conserva):**

| Token | Apunta a | Señal |
|---|---|---|
| `--grade-again` | `var(--danger)` #ef4444 | "Otra vez" |
| `--grade-hard` | `var(--amber)` #f59e0b | "Difícil" |
| `--grade-good` | `var(--green)` #22c55e | "Bien" |
| `--grade-easy` | #3b82f6 | "Fácil" — único azul propio |

**Fuera de la paleta — se conservan tal cual (decisión consciente):**

- **Modo sin pantalla / descanso difuso:** `#000`, `#6b7280`, `#9ca3af`,
  `#4b5563`. Grises deliberadamente apagados (descansar la vista). NO se
  tokenizan "más claros por consistencia": su oscuridad es una mecánica (§3).
- **Bloque de código:** `#0b0d13` (fondo casi negro) + `#d7dae3` (texto) →
  tokens chicos `--code-bg` / `--code-text`, aparte del núcleo.
- `#ffdddd` (hover de X en banner) → derivar de blanco + opacidad.
- `#64748b` — color de materia por defecto, literal **en el .tsx** del Dashboard
  (no en CSS). Queda anotado; es JS, no entra en los tokens de CSS.

---

## 2. Mapeo literal → token (resumen)

```
FUENTE   0.7/0.75        -> --text-xs       1.05/1.15      -> --text-md
         0.78..0.95      -> --text-sm       1.3/1.35/1.4   -> --text-lg
         1               -> --text-base     1.5            -> --text-xl
         clamp(...)      -> --timer-* (display, sin colapsar)

PESO     400 -> regular   500/600 -> semibold   650/700 -> bold

ESPACIO  0.05..0.25 -> space-1   0.8..1.1  -> space-4
         0.3..0.5   -> space-2   1.25..1.5 -> space-6
         0.55..0.75 -> space-3   2 -> space-8 · 3 -> space-12

RADIO    4/6/8 -> radius-sm   10/12 -> radius-lg   999px/50% -> primitivas (quedan)

COLOR    #34d399        -> --green (fusión)
         #f59e0b (×8)   -> --amber
         #3b82f6        -> --grade-easy
         #22c55e/#ef4444/#f59e0b en botones calif / import / urgencia -> --grade-*
         grises difusos / código / #ffdddd -> fuera de paleta (§1e)
```

El detalle exhaustivo por propiedad vive en el `tasks.md` del Change 1.

---

## 3. Los tres changes (orden de prioridad)

```
Change 1  add-design-tokens   base de todo        skip_specs, verificación VISUAL
   |      (a) tokenizar al valor actual  -> 0 cambio visual
   |      (b) colapsar a la escala       -> cambio visual mínimo
   v
Change 2  jerarquía del muro de botones (markup)  skip_specs, VISUAL + LHTL
   v
Change 3  arreglos UX por pantalla                casi todo VISUAL; 1 bit de comportamiento
```

**Regla de trabajo: un change activo a la vez.** Solo el Change 1 está propuesto;
2 y 3 quedan como plan en este documento hasta que el 1 se archive.

### Change 1 — Tokens
Toca solo `frontend/src/index.css`. Dos movimientos (a)/(b) de §0.

### Change 2 — Jerarquía del muro de botones
Toca `DashboardPage.tsx` (`.cta-botones`) + CSS. Hoy son **13 links planos**
visualmente iguales. Propuesta: agrupar por función y subir "🔁 Repasar (N)" a
acción primaria junto a "🍅 Empezar a estudiar".

```
PROPUESTA
  Loop (primarias):   [🍅 Empezar a estudiar]  [🔁 Repasar (17)]
  Práctica:           [🔀 Intercalar] [🎤 Rondas] [🏦 Bancos]
  Material:           [📚 Biblioteca] [🎬 Videos] [📥 Importar]
  Planear / ver:      [🌙 Planificar] [📊 Métricas] [🔗 Puente]
  Utilidad (discreto):[🧭 Metodología] [⚙️ Ajustes]
```

### Change 3 — Arreglos UX por pantalla

| Ítem | Dónde | Qué | Tipo |
|---|---|---|---|
| Acción destructiva "Eliminar" | `DashboardPage.tsx:45` y otros 5 `ghost danger` | El botón solo se pone rojo en hover: la intención destructiva es invisible. CSS-only: tinte/borde rojo persistente sutil. | VISUAL — **NO tocar** el `window.confirm`; reemplazarlo por modal = comportamiento → a BACKLOG. |
| Labels/unidades faltantes | Dashboard (color picker solo con `title`), inputs de tiempo | label visible + sufijo de unidad | VISUAL |
| Salida de la pantalla de estudio | `FocusPhase.tsx:90` y demás fases | Única salida hoy: "Cancelar sesión" (destructiva, solo en foco). Dar salida consistente y no destructiva al tablero. | VISUAL |
| Feedback de estado deshabilitado | botones `disabled` (SetupForm, Notes, Cierre, Settings) | Hoy solo bajan a opacity 0.6. Agregar `title`/ayuda que explique qué falta. | VISUAL |

---

## 4. Chequeo LHTL — dónde la UI toca el aprendizaje

Esta es una app de **estudio**: varios cambios son mecánica, no estética.

1. **"Repasar (N)" → primario (Change 2):** es la señal del **repaso espaciado**.
   Subir su jerarquía refuerza el loop. ✔
2. **Semáforo de calificación (Change 1):** los 4 colores *son* la información
   (auto-evaluación / dificultad deseable). Por eso quedan como 4 tokens
   semánticos y **no se colapsan** a menos colores. ✔
3. **Overlay "sin pantalla" dim (Change 1):** su oscuridad es la feature
   (descanso difuso). NO se tokeniza más claro por consistencia. ✔
4. **Salida del estudio + confirm de cancelar (Change 3):** se mejora la
   *afordancia* de salir, pero se **conserva la fricción** del `confirm`
   ("este pomodoro quedará incompleto") — abandonar no debe ser frictionless.
   ⚠ única tensión, resuelta conservando la fricción deliberada.
5. **Disabled con explicación (Change 3):** el `disabled` del "declara qué vas a
   terminar" / hard-start **impone fijar intención** (técnica LHTL). Explicar el
   porqué *enseña* la mecánica en vez de solo bloquear. ✔
6. **Borde ámbar de "notas sin tarjeta":** es la señal de cerrar el ciclo
   elaboración→recuperación; en Change 1 solo se tokeniza, mantiene su saliencia. ✔

---

## 5. Baseline visual

Capturas "antes" en `docs/ui-baseline/` (ignorada por git). Se toman por
**navegación pura** (sin clics que escriban) contra el servicio real
(`http://localhost:5225`). Al cerrar cada change se capturan los "después" para
la comparación visual.

---

## 6. Jerarquía de controles (change `polish-header-and-vocabulary`)

Se validó con Irving en una vista previa en vivo, en claro y oscuro. Los valores
viven en `frontend/src/index.css` y los vigilan `shared/theme/buttonHierarchy.test.ts`
y `tokenContrast.test.ts`.

**Escalera de luz (claro).** `--bg` 7 % de acento sobre `#d2dddc`, `--surface` 5 % sobre
`#edf4f3`, `--surface-2` 5 % sobre `#ffffff`. Saltos de L*: página→tarjeta ≈ +8,9 y
tarjeta→caja ≈ +4,1. (Los valores primeros no cumplían la spec: 6,75 y 0,3.)

**Barra "pizarra".** Tokens propios `--nav-*` (`--nav-bg: #1e3634`), iguales en ambos
temas; el acento sólido no se gasta en la barra.

**Tres niveles de botón.**

| Nivel | Dónde | Cómo se ve |
|---|---|---|
| Primario | "Continuar", "Empezar" | Teal sólido con relieve: borde inferior oscuro, sombra con halo teal; sube 1 px en hover y se hunde en `:active` |
| Secundario | `.boton-link.secundario`, `button.secundario` (Videos, Repasar hoy, Intercalar, Planificar, Importar, Puente, Metodología, Ajustes, "+ Nueva materia") | Tinte diluido del acento (≤ 15 %) con relieve. Hover claro: se tiñe más. Hover oscuro: **se ilumina** (fondo más teal, borde brillante, texto blanco, halo), porque mezclar teal con una superficie oscura apenas se notaba |
| Terciario | `.ghost` (Cerrar sesión, Más, chips) | Solo borde |

Con `prefers-reduced-motion: reduce` no hay desplazamiento, solo cambio de color y sombra.
Esto **modifica** la regla del acento: el acento *sólido* es solo de la acción principal;
los secundarios pueden llevar un tinte diluido.

**Tarjeta de materia.** Sombra leve en reposo; en hover se eleva 2 px, el borde se tiñe y
el nombre se subraya. No toca el fondo para conservar el tinte de cada materia, y el
borde izquierdo (color de identidad) no se pisa.

**Pestañas (`Tabs`).** Materias/Proyectos son pestañas tipo carpeta con el patrón
WAI-ARIA: `tablist`/`tab`/`tabpanel`, Tab entra solo a la activa, flechas ←/→ circulares,
Home/End y activación automática. La activa se une a la tarjeta (mismo fondo, borde
superior teal de 4 px); la inactiva queda atrás, sin fondo ni borde. Su clase es `.tabs`
y no `.vista-toggle`, que usa `MetricsPage` para un interruptor que no está pegado a una tarjeta.
