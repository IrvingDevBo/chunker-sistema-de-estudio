# Tasks

> Refactor de UI, `skip_specs`, **sin TDD de unidad**. La verificación es
> **VISUAL**: comparar screenshots antes/después (baseline en `docs/ui-baseline/`).
> Valores finales y mapeo: `DISENO.md` §1–§2. Alcance: **solo**
> `frontend/src/index.css`. Dos movimientos, un commit por fase.

## 1. Move (a) — tokenizar al valor ACTUAL (cero cambio visual)

Objetivo del movimiento: introducir la capa de tokens sin mover un píxel.
Criterio de éxito de la fase: **screenshot después == baseline** en todas las
pantallas.

- [x] 1.1 Completar el baseline "antes" en `docs/ui-baseline/` (login y register ya
  capturados; faltan tablero, una pantalla de estudio, repaso y biblioteca, y las
  demás si el navegador responde bien). Verificación: existen los `.jpg` en la carpeta.
- [x] 1.2 Fijar `font-size` explícito a `h1`/`h2` con su tamaño ACTUAL (default del
  navegador: h2≈1.5rem, h1≈2rem) para que la tokenización no los redimensione.
  Verificación: `h1`/`h2` se ven idénticos al baseline.
- [x] 1.3 Crear el bloque `:root` con tokens cuyos valores **son los literales de
  hoy** (tipografía, pesos, espaciado, radios, color; nombres en inglés). En esta
  fase los dos verdes (`#22c55e`, `#34d399`) y cada tamaño/valor distinto quedan
  como tokens separados — NO se fusiona nada todavía. Verificación: el CSS compila
  y la app carga sin cambios visibles.
- [x] 1.4 Reemplazar los literales de **tipografía** (`font-size`, `font-weight`)
  por sus tokens de valor-actual. Verificación: textos idénticos al baseline.
- [x] 1.5 Reemplazar los literales de **espaciado** (`gap`, `padding`, `margin`)
  por tokens de valor-actual. Verificación: layout idéntico al baseline.
- [x] 1.6 Reemplazar los literales de **radios** (`border-radius`) por tokens de
  valor-actual, conservando `999px` y `50%` como primitivas. Verificación: bordes
  idénticos al baseline.
- [x] 1.7 Reemplazar los literales de **color** (hex/rgba) por tokens de
  valor-actual, incluidos los fuera-de-paleta (dim del modo sin pantalla, colores
  del bloque de código). Verificación: colores idénticos al baseline.
- [x] 1.8 **Verificación VISUAL de la fase (una sola, al final):** recapturar las
  pantallas y confirmar que son **indistinguibles** del baseline. Cualquier
  diferencia aquí es un bug de la tokenización, no un cambio deseado.
  Resultado: 11/11 pantallas sin diferencias de render (A/B con el mismo DOM,
  CSS viejo vs nuevo). Las únicas diferencias son el cursor del mouse y el
  overlay de la extensión de Chrome, excluidos con máscara documentada.

## 2. Move (b) — colapsar a la escala final (cambio visual mínimo e intencional)

Objetivo: reducir los tokens a la escala de `DISENO.md`. Aquí sí se mueven
píxeles, de forma controlada; cada diferencia debe corresponder a un snap
documentado.

- [x] 2.1 Colapsar **tipografía** a los 6 tamaños (`--text-xs/sm/base/md/lg/xl` =
  12/14/16/18/22/26) y 3 pesos (`--fw-regular/semibold/bold`), **eliminando el 650**
  (→700) y absorbiendo el 500 (→600). Verificación: los snaps coinciden con
  `DISENO.md` §1a–§1b (p. ej. `muted` 0.925→0.875, pregunta 1.5→1.625) y nada más cambia.
- [x] 2.2 Colapsar **espaciado** a la escala base-4 (`--space-1..12`). Verificación:
  el reflow coincide con los buckets de `DISENO.md` §1c; sin layouts rotos.
- [x] 2.3 Colapsar **radios** a `--radius-sm` (8px) y `--radius-lg` (12px), más las
  primitivas `--radius-pill` (999px) y el círculo 50%. Verificación: los snaps 4/6→8
  y 10→12 coinciden con `DISENO.md` §1d.
- [x] 2.4 Colapsar **color**: fusionar `#34d399`→`--green`, dejar `--amber` como
  token, definir el semáforo semántico (`--grade-again/hard/good/easy`) y conservar
  los fuera-de-paleta tal cual (dim, código, `#ffdddd` derivado). Verificación: el
  único verde unificado y el semáforo intacto, según `DISENO.md` §1e.
- [x] 2.5 **Verificación VISUAL de la fase (una sola, al final):** comparar contra
  el baseline. Cada diferencia debe ser un snap esperado de `DISENO.md`; marcar y
  revisar cualquier cambio inesperado antes de cerrar.
  Resultado: 11 pantallas comparadas (A/B, move a vs move b). Cambios esperados:
  espaciado y tamaños reflowan el layout; grilla del tablero de 3 a 4 filas y barra
  superior +3px (aceptados). Decisiones aplicadas: paddings 0.05–0.15rem a 4px por
  default; en cajas con fondo (`.formato-ayuda code`, `.codigo-inline`, `.tag-chip`,
  swatch de color) el padding vertical pasa a 0 (no a 2px). Revisadas: bancos,
  dashboard. No revisadas en vivo: `.card-texto`, `.salidas-foco`, `.banco-lista-preview`.
  Baseline vs move (a): 0 píxeles fuera de máscara (cursor, toast, borde del overlay).

## Workflow follow-up

- Changes 2 (jerarquía del muro de botones) y 3 (arreglos UX por pantalla) quedan
  como plan en `DISENO.md` — NO se abren hasta archivar este. Un change activo a la vez.
- El par `--text-lg`/`--text-xl` (22/26) quedó confirmado por Irving antes del move (b).
