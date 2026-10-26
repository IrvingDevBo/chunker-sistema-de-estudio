# Proposal

## Why

El rediseño del tablero (hub) quedó muy bien, pero sus patrones visuales **no se
propagaron al resto de la app**: el relieve del botón primario solo existe dentro
de `.cta-botones` y `.subject-card-acciones` (Dashboard y SubjectPage), así que
en Login, Importar, Rondas, Ajustes, etc. las acciones principales salen teal
**planas** y desentonan. Además conviven piezas que rompen la línea de diseño:
botones `ghost` de solo-borde que no parecen accionables, el control nativo
`input[type=file]` ("Elegir archivos") del navegador, checkboxes/selects/hora/fecha
sin estilar, y un indicador de sección activa en el header (subrayado metido en un
recuadro) que se lee como "un botón sobre una línea". El resultado es que cada
vista se siente distinta. Este change unifica el sistema en TODA la app.

El alcance se decidió y se validó visualmente en `/opsx explore` con una vista
previa en vivo (Claude en Chrome, inyectando CSS sobre la app real en claro y
oscuro, sin tocar archivos).

## What Changes

- **Botones — relieve global.** El relieve del primario (borde inferior + halo
  teal, sube 1px en hover, se hunde en `:active`) pasa de estar acotado a
  `.cta-botones`/`.subject-card-acciones` a aplicarse a **todo** botón de acción
  sólido en la app (base `button` y `.boton-link`), con exclusiones explícitas
  (ver design).
- **Jerarquía de 2 niveles que PARECEN botón.** Primario (teal sólido + relieve)
  y secundario (tinte ≤15% + relieve). Se **elimina el `ghost` de solo-borde como
  estilo general**: los `ghost` de **acción** (incl. chicos tipo "+ Crear mezcla")
  pasan a **secundario**. El `ghost` queda reservado a casos justificados (barra
  de navegación, chips, y lo que de verdad no es accionable).
- **FilePicker.** Un componente que oculta el `input[type=file]` nativo y muestra
  un botón secundario + el nombre del archivo. 3 usos: `ImportPage` (×2) y
  `ImportIntoSubject`.
- **Controles nativos.** Checkbox/radio con estilo propio (`appearance:none`,
  redondeado, teal al marcar). Las **cajas** de `select`/`input[type=time|date|number]`
  quedan uniformes con el tema. Los **popups** nativos (calendario, reloj, lista del
  select) se conservan (componentes propios quedan fuera de alcance).
- **Header / navegación.** El indicador de sección activa pasa de subrayado a una
  **"columna de luz"**: degradado teal que se difumina hacia arriba + barras
  verticales a los lados, a toda la altura de la barra, llegando al borde inferior;
  **sin subrayado**. Alto del header generoso (~72px), texto con centrado óptico
  (~4px bajo el centro geométrico), **"Más" alineado por baseline** con los enlaces
  (se normaliza la métrica del `<button>` frente a los `<a>`), y el desplegable de
  "Más" con los **colores del tema** (ya no blanco plano), compacto. Iconos:
  **Practicar** `Drama`→`Dumbbell`, **Repasar** →`CalendarDays`, **marca "Chunker"**
  emoji 🧠→`BrainCog`.
- **Se conservan (decisiones explícitas):** los 4 colores semánticos de
  calificación (`.calif`); la señal "Recupera de memoria" y los estados de un tema
  NO parecen botón (única excepción justificada a la regla de 2 niveles); la barra
  superior es patrón de **menú** (no botones con relieve); "Cerrar sesión" y el
  alternador de tema siguen siendo chrome discreto.
- **Tests.** Se extienden `buttonHierarchy.test.ts` y `tokenContrast.test.ts` para
  afirmar la jerarquía de forma **global** (hoy solo validan selectores del hub).

Chequeo LHTL (hecho en explore): **sin tensión**. Al contrario, dar relieve real a
los botones ayuda a distinguir la señal "Recupera de memoria", que la spec exige
que NO parezca un control accionable.

## Capabilities

### New Capabilities

(ninguna — se revisan capacidades existentes)

### Modified Capabilities

- `visual-theme`: la jerarquía de botones pasa a **dos niveles que parecen botón**
  (primario sólido / secundario con tinte y relieve) aplicada en **toda** la app, no
  solo en el hub; se revisan "Acento teal racionado" y "Salir de la sesión es una
  acción terciaria" (el `ghost` deja de ser el terciario por defecto). Se agregan
  requisitos para controles de formulario nativos uniformes (checkbox/radio propios;
  cajas de select/hora/fecha/número con el estilo del tema).
- `app-navigation`: el indicador de sección activa de la barra cambia de subrayado a
  una columna de luz (degradado + barras verticales a toda la altura), y el menú
  desplegable "Más" usa los colores del tema; se precisa la alineación por baseline
  de todos los ítems del menú.

## Impact

- **Frontend (solo UI, sin backend ni Puente):**
  - `frontend/src/index.css` — grueso del cambio (relieve a la base, jerarquía,
    checkbox/radio, cajas de controles, bloque del header `.topbar`/`.app-nav`/
    `.app-nav-menu`).
  - `frontend/src/shared/icons.ts` — reasignar `PracticeIcon` y el icono de
    "Repasar"; importar `Dumbbell`, `CalendarDays`, `BrainCog`.
  - `frontend/src/shared/navigation/AppNavigation.tsx` — marca "Chunker" (emoji →
    icono) y, si hace falta, clase para normalizar la métrica de "Más".
  - Nuevo componente `frontend/src/shared/components/FilePicker.tsx` + sus 3 usos
    (`features/import/pages/ImportPage.tsx`, `features/subjects/components/ImportIntoSubject.tsx`).
  - Páginas con `ghost` de acción que pasan a `secundario` (inventario por archivo
    en tasks.md).
  - Tests: `frontend/src/shared/theme/buttonHierarchy.test.ts`,
    `frontend/src/shared/theme/tokenContrast.test.ts`.
- **Verificación:** visual (screenshots antes/después, claro y oscuro) + los tests
  de intención sobre `index.css`. Base de prueba aislada, nunca la real.
- **Fuera de alcance (a BACKLOG):** toggles chicos de Rondas ("La saqué/La fallé"),
  el botón "Eliminar" (peligro), y componentes propios para los popups de
  select/fecha/hora.
