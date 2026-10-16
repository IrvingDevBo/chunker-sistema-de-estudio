# Tasks

> Cambio de comportamiento (suma escenario a `visual-theme`): el test va en ROJO
> antes del código. jsdom no computa `color-mix`, así que el test de regresión
> lee `frontend/src/index.css` y verifica la *intención* de la derivación
> (mezcla con el acento, no con blanco), no un color resuelto. Verificación en
> navegador: ÚNICA al final.

## 1. Fix del tinte de superficies en modo claro

- [x] 1.1 **(ROJO)** Test de regresión del tinte en modo claro. Nuevo archivo
  `frontend/src/shared/theme/lightModeTint.test.ts` que lee `src/index.css` y
  asevera, para los DOS bloques de modo claro (`@media (prefers-color-scheme:
  light)` y `:root[data-theme='light']`):
  - NINGUNA declaración `--surface` / `--surface-2` se deriva mezclando hacia
    `white` (regex `/--surface(-2)?:\s*color-mix\([^;]*white/` → 0 coincidencias).
  - `--surface-2` de modo claro se deriva mezclando `var(--accent)` con una base
    clara (2 coincidencias, una por bloque).
  Debe quedar en ROJO con el CSS actual (hoy usa `var(--bg) 12%, white`).

- [x] 1.2 **(VERDE)** Corregir la derivación en `frontend/src/index.css`, en los
  DOS bloques de modo claro (idénticos entre sí; el comentario del archivo ya
  avisa "si cambiás uno, cambiá el otro"), con los valores fijados en
  `design.md`:
  ```css
  --bg:        color-mix(in srgb, var(--accent) 10%, #e1e7e7);
  --surface:   color-mix(in srgb, var(--accent) 13%, #edf1f1);
  --surface-2: color-mix(in srgb, var(--accent) 16%, #f8fafa);
  --border:    color-mix(in srgb, var(--accent) 24%, #c3cece);
  ```
  Actualizar el comentario de la escalera de luz para reflejar que cada nivel
  sube de luz y de tinte hacia adentro (no hacia blanco). No tocar `--text`,
  `--muted`, estados ni el modo oscuro. El test 1.1 debe pasar a VERDE.

- [x] 1.3 **(Verificación — navegador, base aislada)** Abrir la app en modo
  claro contra la base de prueba aislada y comparar contra el artefacto "Paletas
  Chunker": página, tarjeta y caja interna deben conservar el tinte teal y verse
  como niveles distinguibles (no cajas casi blancas). Revisar de paso que el
  filete de materia (`.subject-tint`) y los estados sigan legibles (WCAG AA a
  ojo: texto casi negro sobre claro).
