# Proposal

## Why

`unify-design-system-across-app` dejó dos retoques visuales sin cerrar (anotados en BACKLOG.md, decididos el 2026-10-26). Son coherencia de lenguaje visual, no comportamiento de datos:

1. **Indicador activo del menú "Más".** Los enlaces de primer nivel de la barra marcan la sección activa con una "columna de luz" (degradado + barras verticales, señal de forma). Pero las opciones dentro del desplegable "Más" todavía usan un subrayado inferior (`box-shadow` inset), que es justo lo que el requisito "Sección activa visible" pide evitar ("NO SHALL leerse como un subrayado encerrado en un recuadro"). Queda una incoherencia: dos lenguajes distintos para el mismo concepto de "sección activa".

2. **Acciones destructivas (`ghost danger`).** El texto y el borde rojos ya se ven en reposo, pero el tinte de fondo rojizo solo aparece al pasar el puntero. La decisión del 2026-10-26 es que la variante de peligro se lea como destructiva **de entrada**, sin requerir hover.

## What Changes

- El indicador de la sección activa SHALL usar la misma señal de forma entre los enlaces de primer nivel y las opciones del menú "Más"; el desplegable deja de usar un subrayado propio.
- La variante visual de peligro de las acciones destructivas SHALL ser perceptible en reposo (sin requerir hover ni foco).
- **Ride-along (edición directa de docs, sin spec):** corregir las rutas `D:\SistemaParaEstudiar` → `F:\01 Sistemas\SistemaParaEstudiar` en `COMANDOS.md`, `INSTALACION.md` y `README.md`, que apuntan a una copia vieja del repo.
- **Deuda cosmética #6 (rider):** se evalúa si las reglas CSS que toca este change tienen identificadores locales en español renombrables sin arrastrar componentes fuera de alcance. Previsiblemente vacío: los selectores (`.activa`, `.ghost`, `.danger`) son contrato compartido con los `.tsx` y renombrarlos saldría del alcance. Se documenta el resultado, no se fuerza ningún renombrado.

## Capabilities

### New Capabilities
<!-- Ninguna. -->

### Modified Capabilities
- `app-navigation`: el indicador de sección activa se exige coherente entre la barra y el menú "Más" (misma señal de forma, sin subrayado propio del desplegable).
- `visual-theme`: la variante visual de peligro de las acciones destructivas se exige perceptible en reposo, no solo al hover.

## Impact

- **Frontend (CSS):** `frontend/src/index.css` — reglas `.app-nav-menu a.activa` (punto 1) y `button.ghost.danger` (punto 2). Cero cambios de comportamiento de datos, cero TSX nuevos.
- **Docs:** `COMANDOS.md`, `INSTALACION.md`, `README.md` (corrección de rutas, edición directa).
- **Sin cambios de contrato:** no toca `CONTRATO-PUENTE.md` ni `CONTRATO-SECOND-BRAIN.md`.
- **LHTL: limpio** — chrome / ayudas de reconocimiento; no introduce métrica de tiempo ni presión.
