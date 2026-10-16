# Design

## Context

El bug y su motivación están en `proposal.md`. Lo que este documento fija es el
**mapeo concreto** de la receta del artefacto a las variables de la app, porque
las dos estructuras no coinciden y hay que decidir cómo traducirlas.

Estado actual (modo claro, `frontend/src/index.css`, duplicado en
`@media (prefers-color-scheme: light)` y `[data-theme='light']`):

```css
--bg:        color-mix(in srgb, var(--accent) 6%,  #e9eeee);
--surface:   color-mix(in srgb, var(--bg) 40%, white);   /* 60% blanco */
--surface-2: color-mix(in srgb, var(--bg) 12%, white);   /* 88% blanco -> tinte muerto */
--border:    color-mix(in srgb, var(--bg) 78%, var(--text));
```

Receta validada del artefacto "Paletas Chunker" (modo claro), que mezcla el
acento en un gris base propio por nivel, con el **% de tinte creciente** hacia
adentro (nunca hacia blanco):

```
pagina     accent  6% + #eef2f2
screen-bg  accent 10% + #e1e7e7
surface    accent 13% + #edf1f1
surface-2  accent 16% + #f8fafa
border     accent 24% + #c3cece
```

## Goals / Non-Goals

- **Goal:** que las superficies de modo claro conserven el tinte teal como en el
  artefacto, manteniendo la escalera de luz distinguible.
- **Non-Goal:** tocar el modo oscuro (ahí el tinte ya vive), el texto/estados de
  modo claro (ya pasan AA), o rearquitecturar el sistema de variables (no se
  introduce un wrapper "screen" ni tokens `--base-*`/`--tint-*`).

## Decisión: cómo mapear la receta a las 3 capas de la app

El artefacto tiene 4 niveles (página, screen-bg, surface, surface2) porque
envuelve el contenido en un `.screen`. La app no tiene ese wrapper: renderiza
las tarjetas **directo sobre `--bg`**. Entonces la app tiene 3 capas efectivas:
`--bg` (página/base), `--surface` (tarjeta), `--surface-2` (caja interna).

**`--bg` de la app se mapea al `screen-bg` del artefacto (`accent 10% + #e1e7e7`),
no a su `página` (`#eef2f2`).** Razón: `#eef2f2` (página) y `#edf1f1` (surface)
son casi idénticos en luminancia; si `--bg` usara la página, la tarjeta se
fundiría con el fondo y rompería "las cajas no se funden". El screen-bg es, de
hecho, el interior que se ve y que se quiere copiar.

Valores objetivo (ambos bloques de modo claro, idénticos):

```css
--bg:        color-mix(in srgb, var(--accent) 10%, #e1e7e7);
--surface:   color-mix(in srgb, var(--accent) 13%, #edf1f1);
--surface-2: color-mix(in srgb, var(--accent) 16%, #f8fafa);
--border:    color-mix(in srgb, var(--accent) 24%, #c3cece);
```

Escalera resultante: `--bg` (más oscura, menos clara) → `--surface` → `--surface-2`
(la más clara) **y** con más tinte hacia adentro. `--border` queda más oscuro que
las superficies, así que el contorno se lee.

### Alternativa descartada

Mantener la derivación por `--bg` pero mezclando hacia un "claro teñido" en vez
de blanco. Se descarta por ser menos fiel y más difícil de afinar que copiar los
valores ya validados del artefacto; igual dependería de elegir el ancla claro a
ojo. La receta del artefacto ya está validada con mockup.

## Contraste (WCAG AA)

El texto de modo claro es casi negro (`--text: #172326`, `--muted: #4b5563`).
Sobre superficies claras (todas por encima de ~#dfe6e6) el contraste es alto en
las tres capas; AA pasa holgado. No se cambian `--text` ni `--muted`.

## Efecto secundario conocido

`.subject-tint` (`index.css:464`) deriva de `--surface-2`
(`color-mix(subject-color 10%, surface-2)`). Al recuperar el tinte, el filete de
materia se asienta sobre una base levemente teal. Efecto menor y coherente con
la paleta; no requiere acción.

## Riesgos

- **Bajo.** Cambio aislado a 4 variables en 2 bloques CSS de un solo archivo. Sin
  backend, sin API, sin contrato de puente. Reversible trivialmente.
- Verificación: comparar en navegador (modo claro) el sistema real contra el
  artefacto, contra la base de prueba aislada.
