# Proposal

## Why

`frontend/src/index.css` creció a lo largo de las Fases 0–12 con valores sueltos:
~16 tamaños de fuente, 5 pesos (incluido un 650), ~23 valores de espaciado sin
escala, 7 radios y colores duplicados (dos verdes, el ámbar repetido como literal
×8). No hay una base común, así que cada pantalla improvisa y la inconsistencia
se nota. Este change introduce una capa de **design tokens** que fija una escala
única, sin cambiar (todavía) el comportamiento de ninguna pantalla.

## What Changes

- Se agrega un bloque `:root` con tokens de **tipografía** (6 tamaños + 3 pesos),
  **espaciado** (escala base 4px), **radios** (2 + 2 primitivas de forma) y
  **color** (~12 tokens núcleo + 4 semánticos del semáforo de calificación),
  según las tablas de `DISENO.md` §1 y el mapeo §2.
- Se reemplazan los literales de `index.css` por esos tokens.
- El trabajo va en **dos movimientos**, como slices separados en `tasks.md`:
  - **(a) tokenizar al valor ACTUAL** — cero cambio visual (criterio: screenshot
    antes == después).
  - **(b) colapsar a la escala final** — cambio visual mínimo e intencional.
- **Alcance: solo `frontend/src/index.css`.** No se toca markup ni lógica.
- **Fuera de este change** (quedan como plan en `DISENO.md`): la jerarquía del
  muro de botones del tablero (Change 2) y los arreglos UX por pantalla
  (Change 3). Regla: un change activo a la vez.

## Capabilities

Refactor puro de presentación: no cambia ningún comportamiento observable del
sistema, así que no genera ni modifica specs. `.openspec.yaml` declara
`skip_specs: true`.

### New Capabilities
- Ninguna.

### Modified Capabilities
- Ninguna.

## Impact

- **Código:** solo `frontend/src/index.css` (un bloque `:root` nuevo + reemplazo
  de literales). Sin cambios en `.tsx` ni en el backend.
- **Verificación:** VISUAL, sin TDD de unidad. Se comparan screenshots
  antes/después; baseline en `docs/ui-baseline/` (ignorada por git).
- **Riesgo:** bajo. El move (a) es buscar-y-reemplazar con render idéntico; el
  move (b) snapea valores a la escala y es lo único que mueve píxeles. Cuidado
  puntual: `h1/h2` no tienen `font-size` hoy (usan el default del navegador), hay
  que fijarles su tamaño actual en el move (a) para no redimensionarlos en silencio.
