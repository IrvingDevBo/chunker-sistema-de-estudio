# Tasks

Ciclo por slice: primero el test en ROJO desde el escenario de la spec, luego el código en VERDE. La verificación ejecutando (API + navegador) es UNA sola, al final (grupo 7), contra la base aislada.

## 1. Capas de color y barra pizarra (visual-theme)

- [x] 1.1 (rojo) En `shared/theme/tokenContrast.test.ts` agregar casos para: escalera claro con tarjeta ≥ 8 de L* sobre la página (escenario "La tarjeta destaca sobre la página en modo claro"), tinte conservado con los valores nuevos, y tokens `--nav-*` (marca/enlaces/saludo/botones ≥ 4.5:1 contra `--nav-bg`; `--nav-active` y `--nav-control-border` ≥ 3:1; `--nav-bg` distinto del acento e igual en ambos temas). Verificar que fallan con `npx vitest run src/shared/theme`.
- [x] 1.2 (verde) Aplicar los tokens de D1 en los TRES bloques (oscuro, media query claro, `[data-theme='light']`) y declarar los `--nav-*` de D2. Recalcular `--muted`/`--control-border`/`*-text` si algún par AA de la suite cae. Verificar con `npx vitest run src/shared/theme` (incluye `lightModeTint.test.ts` y el test de bloques gemelos) en verde.
- [x] 1.3 (verde) `.topbar` y sus controles leen solo `--nav-*` (fondo, texto, `.muted`, `.ghost`, `.theme-toggle`, subrayado activo con `--nav-active`, sombra). El desplegable "Más" sigue en `--surface`/`--text`. Verificar con `npx vitest run src/shared` en verde y `npm run build` sin errores.

## 2. Barra de navegación (app-navigation)

- [x] 2.1 (rojo→verde) Hook `useDismiss` (Escape, `pointerdown` fuera, devolver foco) con test propio; conectarlo a "Más". Escenarios "Cerrar Más con Escape" y "con clic fuera" en `AppNavigation.test.tsx`. Verificar con `npx vitest run src/shared/navigation`.
- [x] 2.2 (rojo→verde) Hamburguesa (D4): botón con `aria-expanded`/`aria-controls`, panel con secciones + Más + tema + Cerrar sesión, cierre al elegir enlace o cambiar de ruta, y `useDismiss`. CSS: media query `< 768px` y `.topbar { position: sticky; top: 0 }` (D3). Tests de los escenarios "Abrir el menú en el celular" y "Elegir una sección cierra el menú"; los existentes siguen encontrando un enlace por sección. Verificar con `npx vitest run src/shared/navigation`.
- [x] 2.3 (rojo→verde) `StudyPage`: fase desconocida muestra la barra (escenario "Fase desconocida") en `StudyPage.navegacion.test.tsx`. Verificar con `npx vitest run src/features/pomodoro`.
- [x] 2.4 (rojo→verde) Ocultar la barra en sesión (D5) en `ReviewPage`, `InterleavePage` y `RoundsPage` (ronda abierta), con escenarios de oculta en sesión, visible al elegir y visible al terminar. Agregar "Salir de la sesión" en `ReviewPage` e `InterleavePage`, con test de que lleva al tablero y conserva lo calificado. Verificar con `npx vitest run src/features/cards src/features/study src/features/rounds`.
- [x] 2.5 Actualizar `ESTADO-DEL-SISTEMA.md` (rutas/navegación) con la barra sticky, la hamburguesa y el ocultamiento en sesiones. Verificar leyendo la sección actualizada.

## 3. Espaciados y contraste puntual (sin spec)

- [x] 3.1 CSS de D11: `.otros > p`, `.card > .nueva-materia`, padding de `.app-nav-menu a`, el enlace "¿Cómo se usa esto?" movido dentro del bloque de texto del hero en `DashboardPage`, y el botón "Videos" del hero centrado en vertical (`inline-flex`, `align-items: center`, `gap`). Verificar con `npx vitest run src/features/subjects` en verde (el test del tablero sigue encontrando el enlace) y `npm run build`.
- [x] 3.2 (rojo→verde) `.nota-cabecera:hover` legible: test de intención sobre `index.css` (la regla de hover de `.nota-cabecera` gana en especificidad a `button:hover:not(:disabled)` y fija color de texto). Verificar con `npx vitest run src/shared/theme`.

## 4. Jerarquía de controles (visual-theme, subject-study-ui)

- [x] 4.1 (rojo→verde) Tres niveles de botón (D12). Test de intención sobre `index.css` en `shared/theme`: el primario tiene borde inferior más oscuro y sombra; el secundario (`.boton-link.secundario`, `button.secundario`) lleva un tinte del acento ≤ 15 %, su borde alcanza ≥ 3:1 contra `--surface` y su texto ≥ 4.5:1 en reposo y en hover, en ambos temas; el hover del secundario difiere del reposo en ambos temas (en oscuro, más luminoso); con `prefers-reduced-motion` no hay desplazamiento. Aplicar la clase `secundario` a "+ Nueva materia". Verificar con `npx vitest run src/shared/theme` y `npm run build`.
- [x] 4.2 (rojo→verde) Tarjeta de materia elevable (D13) y hover del nombre sin mancha oscura (D11): test de intención (la regla de hover de `.subject-card-abrir` gana en especificidad a `button:hover:not(:disabled)` y deja el fondo transparente; `.subject-card-abrible:hover` eleva y tiñe el borde sin pisar el tinte de la materia). Verificar con `npx vitest run src/shared/theme src/features/subjects`.
- [x] 4.3 (rojo→verde) Componente `Tabs` (D14) con test propio: `role="tablist"`/`tab`/`tabpanel`, `aria-selected`, solo la pestaña activa entra en el orden de Tab, flechas ←/→ (circulares), Home/End, activación automática. Conectarlo en `DashboardPage` para Materias/Proyectos (la tarjeta es el `tabpanel`) y actualizar los tests del tablero de `aria-pressed` a `role="tab"`. CSS `.tabs` tipo carpeta (primera pestaña alineada al borde, activa unida a la tarjeta con borde superior teal). `MetricsPage` conserva su `.vista-toggle`. Verificar con `npx vitest run src/shared src/features/subjects`.
- [x] 4.4 Actualizar `DISENO.md` con la jerarquía de tres niveles de botón, la tarjeta elevable y las pestañas tipo carpeta. Verificar leyendo la sección.

## 5. Vocabulario (ui-language)

- [x] 5.1 (rojo→verde) "Bitácora" → "Registro" en `EsperandoNotaPhase`, `CierrePhase`, `PendingClosurePhase`, `StudyPage` y `LibraryPage` (D6), con tests que buscan los textos nuevos y la ausencia de "bitácora" visible. La ruta de API y el `# Bitácora —` del export no cambian (el test del exportador backend sigue verde). Verificar con `npx vitest run src/features/pomodoro src/features/notes`.
- [x] 5.2 (rojo→verde) "cabos sueltos" → "pendientes" en `ActionItemTask` y `CierrePhase`. Escenario "La lista de cosas por hacer de un tema". Verificar con `npx vitest run src/features/actionItems src/features/pomodoro`.
- [x] 5.3 (rojo→verde) Urgencia en `BridgePage` (D7): "Repaso atrasado" para `tipo === 'repaso'`, "atrasado" para los demás. Texto vacío de `ReviewPage` sin "vencidas". Escenarios de la spec, más uno que confirma que el JSON sigue con `vencido`. Verificar con `npx vitest run src/features/bridge src/features/cards`.
- [x] 5.4 Agregar a `tone.test.ts` (o un test de vocabulario hermano) una lista negra de "bitácora", "cabos sueltos" y "vencid" en el texto visible de los `.tsx`. Excluye comentarios, identificadores y valores de datos. Verificar que pasa en verde.
- [x] 5.5 Actualizar `GLOSARIO.md`: Bitácora → nombre en UI "Registro"; Pendiente → único nombre en UI (sin "cabos sueltos"); urgencia `vencido` → UI "Repaso atrasado"/"atrasado". Verificar leyendo las filas.

## 6. Pulidos de UX

- [x] 6.1 (rojo→verde) `CardsEditor`: microtexto "Intenta recordarla primero" junto a "Mostrar respuesta" y botón "Ocultar" para volver a esconderla (escenarios de `note-library`). Verificar con `npx vitest run src/features/cards`.
- [x] 6.2 (rojo→verde) `ReviewLaunchPage`: aviso contra el piloto automático junto a "Repasar todo" (escenario de `subject-study-ui`). Verificar con `npx vitest run src/features/review-mixes`.
- [x] 6.3 (rojo→verde) `RoundsPage`: el botón dice "Empezar ronda (N preguntas)" con el número real cuando `rondaMasCorta`, y sigue habilitado (D8). Verificar con `npx vitest run src/features/rounds`.
- [x] 6.4 (rojo→verde) `useReviewShortcuts`: `event.repeat` se ignora (escenarios "Mantener pulsada la tecla 3" y "Mantener pulsado Espacio"). Verificar con `npx vitest run src/features/cards`.
- [x] 6.5 (rojo→verde) `SubjectPage` (D10): renombrar en línea conservando dificultad y estimación (test de que el `PUT` lleva los valores actuales; nombre vacío rechazado) y borrar con `ConfirmDialog` que dice N notas y M tarjetas, más pendientes y sesiones (escenarios cancelar y confirmar). Verificar con `npx vitest run src/features/subjects`.

## 7. Cierre: verificación única, tester y tutor

- [x] 7.1 Suite completa: `npm run test` y `npm run lint` en el frontend, y `dotnet test` en el backend (sin cambios esperados). Todo verde.
- [x] 7.2 Verificación en navegador contra la base AISLADA con datos `[TEST]`, en ambos temas y a 1280 px y 400 px: capas y barra pizarra, sticky, hamburguesa, Escape y clic fuera, barra oculta en repaso/ronda/intercalar con su salida, textos "Registro"/"Pendientes"/"Repaso atrasado", jerarquía de botones (primario con relieve, secundario teal diluido con hover visible en ambos temas), tarjetas de materia que se elevan sin mancha oscura, pestañas Materias/Proyectos con teclado, "Videos" centrado, renombrar y borrar un tema `[TEST]`, microtextos, botón de ronda y tecla mantenida. Limpiar los datos `[TEST]` al terminar.
- [x] 7.3 Pasada independiente del `tester` (casos borde) y luego del `tutor`. Anotar en `BACKLOG.md` lo que quede fuera de alcance.
- [x] 7.4 `BACKLOG.md`: borrar los ítems absorbidos por completo (marcados "→ en `polish-header-and-vocabulary`"). En los parciales ("vencido" dos significados, hover (1) de la verificación anterior, renombrar bitácora) borrar solo la parte hecha y dejar lo que sigue pendiente. Verificar que no queda ninguna marca.

## Workflow follow-up

- Irving revisa y commitea según la cadencia elegida (todo junto: una parada al final).
- Archivar el change con `/opsx:archive` y sincronizar sus specs.
