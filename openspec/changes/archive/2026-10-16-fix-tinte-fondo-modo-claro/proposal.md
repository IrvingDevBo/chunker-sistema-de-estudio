# Proposal

## Why

En modo claro las superficies internas perdieron el tinte teal y se ven casi
blancas: `--surface-2` (caja interna de tarjetas y caja de repaso) queda ~88%
blanco porque se deriva mezclando `--bg` hacia **blanco puro**. Esto es una
**regresión** que se coló en el change `tema-claro-oscuro-y-paleta` y **viola un
requisito ya vigente** de la spec `visual-theme`: *"el fondo SHALL llevar un
tinte sutil del acento"*. El sistema real no se parece al mockup que se validó y
aprobó (artefacto "Paletas Chunker").

## What Changes

- Corregir la derivación de superficies en **modo claro** en
  `frontend/src/index.css`, en los **dos** bloques duplicados
  (`@media (prefers-color-scheme: light)` y `[data-theme='light']`).
- Reemplazar la mezcla hacia **blanco puro** por la receta validada del
  artefacto: cada nivel usa un gris base propio que sube de luz hacia adentro y
  **mezcla con el acento un porcentaje que AUMENTA** hacia la caja interna, de
  modo que el tinte sobrevive en las tres capas en vez de lavarse.
- No se toca el **modo oscuro** (ahí el tinte ya se conserva) ni el texto/estados
  de modo claro (ya pasan WCAG AA y no son parte del bug).
- Agregar un escenario a `visual-theme` que fija el comportamiento correcto en
  claro, respaldado por un test de regresión.

## Capabilities

### New Capabilities

(ninguna)

### Modified Capabilities

- `visual-theme`: el requisito "Fondo derivado del acento con escalera de luz"
  suma un escenario que fija que, en modo claro, las superficies (página,
  tarjeta y caja interna) **conservan el tinte del acento** y no se lavan a
  blanco, manteniendo la escalera de luz distinguible.

## Impact

- **Código:** `frontend/src/index.css` (variables `--bg`, `--surface`,
  `--surface-2`, `--border` dentro de los dos bloques de modo claro).
- **Visual secundario:** `.subject-tint` deriva de `--surface-2`
  (`index.css:464`); al recuperar el tinte, el tinte de materia se asienta sobre
  una base levemente teal. Efecto menor y deseado (coherencia de paleta).
- **Spec:** delta sobre `visual-theme` (un escenario nuevo).
- **Tests:** un test de regresión que verifica que las superficies de modo claro
  conservan el tinte (no se derivan hacia blanco puro).
- **Sin impacto:** modo oscuro, backend, contrato del puente, otras specs.
