# Design

## Context

Ver proposal.md (Why). Estado actual relevante, leído del código:

- **Tokens:** `index.css` define la escalera con `color-mix`. El modo claro tiene **dos bloques gemelos**, `@media (prefers-color-scheme: light) :root:not([data-theme='dark'])` y `:root[data-theme='light']`, que deben cambiar juntos. Calculados, hoy quedan aproximadamente así: `--bg` `#bbcece` (L≈80), `--surface` `#c4d9d8` (L≈84), `--surface-2` `#d1e4e3` (L≈88).
- **Barra:** `.topbar` usa `background: var(--surface)`, el mismo que `.card`. No es sticky. `.app-nav` hace `flex-wrap: wrap`, sin media query de colapso. `AppNavigation` maneja "Más" con un `useState` y sin cierre por Escape ni por clic fuera.
- **Visibilidad:** `NavigationVisibilityContext` expone `useHideAppNavigation(hidden)`. Hoy solo lo usa `StudyPage`, con la condición `pendiente != null || (estado != null && estado.phase !== 'terminado')`. Por eso una fase desconocida también oculta la barra.
- **Salidas de sesión:** `ReviewPage` solo ofrece "Volver al tablero" al terminar la cola. `InterleavePage` solo avanza ("Siguiente" / "Terminar"). `RoundsPage` ya tiene "Terminar ronda" y "Terminar y cerrar ahora". Con la barra visible nunca hizo falta una salida a mitad de sesión.
- **Urgencia:** el tablero **no muestra** la urgencia; solo la usa para ordenar (`ordenarPorUrgencia`), y la tarjeta ya muestra "N para repasar hoy". La palabra "vencido" se ve solo en la etiqueta de urgencia de `BridgePage` y en el texto vacío de `ReviewPage`. `SuggestionItem` **no trae fecha** por ítem.
- **Temas:** `topicsService.update` y `topicsService.remove` ya existen. `DELETE /topics/{id}` borra **en cascada** notas, tarjetas, pendientes y sesiones de pomodoro del tema (`ChunkerDbContext`, `OnDelete(Cascade)`). `SubjectPage` ya tiene, por tema, `notes[].cards` (alcanza para contar notas y tarjetas).
- **Exportación del registro:** `JournalMarkdownExporter` escribe `# Bitácora — {materia}`. Es un literal de exportación, congelado (GLOSARIO, sección B).

## Goals / Non-Goals

**Goals:**
- Que la separación entre capas se vea sin buscarla, en ambos temas, sin gastar el acento.
- Que la barra se comporte igual en todas las sesiones de recuperación: oculta durante la sesión y con salida propia.
- Un nombre visible por concepto, sin tocar nada congelado.

**Non-Goals:**
- No se cambia ningún hex de acento ni de estado fijado en `visual-theme`.
- No se toca el backend ni `CONTRATO-PUENTE.md`.
- No se renombran identificadores de código existentes en español (`setBitacora`, `.bitacora-card`, etc.). Queda como deuda cosmética, según CLAUDE.md.

## Decisions

**D1. Tokens nuevos de la escalera (valores validados en la vista previa en vivo).**
- **Claro:** `--bg: color-mix(accent 7%, #dfe8e7)`, `--surface: color-mix(accent 6%, #f6faf9)`, `--surface-2: color-mix(accent 9%, #ffffff)`, `--border: color-mix(accent 16%, #cdd8d6)`, `--shadow: rgba(23,35,38,.10)`.
- **Oscuro:** `--surface` `bg 90% / text`, `--surface-2` `83 %`, `--border` `74 %`.
- Se cambian los dos bloques claros a la vez.
- *Alternativa descartada:* tarjetas con 3 % de tinte. Irving eligió 6 % para respetar la decisión de "fondo teñido" y el fix `fix-tinte-fondo-modo-claro`.
- *Riesgo AA:* `--muted`, `--control-border` y los `*-text` se recalculan contra las superficies nuevas (tarea dedicada).

**D2. Tokens propios de la barra, no reutilizar `--surface`.**
- Tokens nuevos, iguales en ambos temas: `--nav-bg: #1e3634`, `--nav-text: #e6f0ee`, `--nav-muted: #b9cbc8`, `--nav-control-border` (claro, ≥3:1) y `--nav-active: #5eead4`.
- `.topbar` y sus controles (`.ghost`, `.theme-toggle`, botón de menú) leen solo esos tokens.
- El desplegable de "Más" conserva `--surface`/`--text`, porque se superpone al contenido y no a la barra.
- *Por qué tokens propios:* la barra queda desacoplada de la escalera, y un ajuste futuro de superficies no la arrastra.
- *Alternativa descartada:* header de color acento (opción B del explore), porque gasta el teal de la acción principal.

**D3. Sticky con CSS, sin JavaScript de scroll.** `.topbar { position: sticky; top: 0; z-index }` y sombra fija. El ocultamiento en sesión sigue siendo "no renderizar" (contexto existente), así que no hay conflicto. *Alternativa descartada:* auto-ocultar al bajar, porque la barra ya se retira donde importa (las sesiones).

**D4. Hamburguesa dentro de `AppNavigation`, un solo componente.**
- Bajo 768 px, por media query, se oculta `.app-nav` + `.topbar-right` y aparece un botón con `aria-expanded` y `aria-controls`, que abre un panel con las mismas secciones, "Más", el tema y Cerrar sesión.
- Las secciones se renderizan **una sola vez**: el panel es el mismo contenedor, reubicado por CSS, para no duplicar enlaces ni tests.
- Un hook compartido `useDismiss(ref, open, onClose)` (Escape + `pointerdown` fuera + devolver el foco) sirve para "Más" y para la hamburguesa.
- Elegir un enlace cierra el menú (también al cambiar de `pathname`).

**D5. Ocultar la barra en sesión: el mismo hook, con condición por página.**
- `ReviewPage`: oculta mientras hay una tarjeta en curso (cola cargada y no terminada).
- `InterleavePage`: oculta mientras `sesion` existe y no terminó.
- `RoundsPage`: oculta mientras hay una ronda abierta respondiéndose (no en la vista de configuración ni en el detalle/historial).
- Las pantallas de elegir (`ReviewLaunchPage`, la configuración de rondas) muestran la barra.
- **Salida propia:** `ReviewPage` e `InterleavePage` ganan un botón secundario "Salir de la sesión" que lleva al tablero. Las tarjetas ya calificadas se guardaron al calificarlas, así que salir no pierde nada.
- `StudyPage`: la condición pasa a "fase ∈ fases conocidas del ciclo, distinta de `terminado`". Una fase desconocida muestra la barra.

**D6. Vocabulario: solo literales visibles.**
- "Bitácora" pasa a "Registro" en `EsperandoNotaPhase`, `CierrePhase`, `PendingClosurePhase`, `StudyPage` y `LibraryPage`.
- "cabos sueltos" pasa a "pendientes" en `ActionItemTask` y `CierrePhase`.
- Se mantienen: el encabezado del Markdown exportado (`# Bitácora — …`), la ruta `/subjects/{id}/bitacora`, el campo `Journal` y las clases CSS.
- *Por qué "Registro":* el subtítulo existente ya dice "registro lo que hice", y "Notas de sesión" chocaba con la entidad Nota.

**D7. Urgencia "atrasado" sin fecha.**
- `BridgePage`: la etiqueta de `vencido` es "Repaso atrasado" si `tipo === 'repaso'` y "atrasado" en los demás tipos (pendiente, tema difícil…).
- `ReviewPage`: el texto vacío dice "las que toque repasar hoy".
- *Por qué sin fecha:* Irving había elegido "Repaso atrasado desde el {fecha}", pero `SuggestionItem` no trae fecha. Agregarla cambia el JSON del contrato compartido, que se negocia y no se decide de paso. Queda anotado como posible negociación futura.
- *Descartado del alcance:* "opcional + N atrasadas" en el tablero. Ya está cubierto, porque el tablero no muestra la urgencia y la tarjeta ya muestra "N para repasar hoy". Solo queda el **orden** (una materia dominada con atrasadas va al final), que depende del criterio del contrato. Sigue como hueco conocido.

**D8. Ronda más corta: el botón dice el número real, no se deshabilita.** `study-phases` ya define el aviso como informativo: una ronda de 3 con 15 pedidas es válida. El botón pasa a decir, por ejemplo, "Empezar ronda (3 preguntas)" cuando `rondaMasCorta`. *Alternativa descartada:* deshabilitar, como sugería el BACKLOG, porque bloquearía un uso legítimo.

**D9. Tecla mantenida:** `if (event.repeat) return` al inicio de `useReviewShortcuts`. `InterleavePage` y las rondas no tienen atajos.

**D10. Temas: renombrar en línea y borrar con `ConfirmDialog`.**
- En la lista de `SubjectPage`, cada tema tiene "Renombrar" (input en línea, Enter o Guardar, Escape cancela; `topicsService.update(id, name, difficulty, estimatedTimeMin)` **conservando** dificultad y estimación actuales) y "Borrar" (variante peligro, separado).
- `ConfirmDialog` usa verbos explícitos ("Borrar tema" / "Conservar tema") y el conteo que sale de `t.notes.length` y de la suma de `notes[].cards`.
- *Riesgo de pisar campos:* el `PUT` es de reemplazo total (trampa #13 en CONCEPTOS.md). La lista de `SubjectPage` hoy no trae la dificultad ni la estimación, así que se leen del tema (`topicsService.getBySubject`) antes de enviar. Un test cubre que no se borran.

**D11. Espaciados:**
- `.otros > p { margin-top: 0 }`.
- `.card > .nueva-materia { margin-top: var(--space-4) }`.
- Hero: el enlace "¿Cómo se usa esto?" pasa **dentro** del bloque de texto de la izquierda, debajo de la descripción, para no ocupar una fila propia del `flex-wrap`.
- `.app-nav-menu a` con padding vertical.
- `.nota-cabecera:hover` con selector más específico que `button:hover:not(:disabled)`, para mantener texto legible.

## Risks / Trade-offs

- [Contraste de `--muted` y bordes sobre superficies más claras] → Tarea de medición AA, par por par, en ambos temas antes de cerrar el grupo 1.
- [Tests que buscan textos viejos ("bitácora", "cabos sueltos", "vencidas") y la cabecera de la barra] → Se actualizan dentro del grupo que cambia el texto; los fixtures con el **valor** `vencido` no cambian.
- [La barra oculta deja una sesión sin salida] → D5 agrega "Salir de la sesión" con su escenario de spec y su test.
- [Borrar un tema destruye historial y métricas] → Confirmación con conteos y verbos explícitos. Es irreversible por diseño, y se dice.
- [Hamburguesa duplicando enlaces] → Un solo render reubicado por CSS (D4). Los tests de `AppNavigation` siguen encontrando un enlace por sección.
- [Change grande] → Cinco grupos independientes, con cadencia de commit por grupo.

## Migration Plan

Sin migración de datos ni de backend. El despliegue es el build habitual del frontend. Para revertir basta con revertir los commits por grupo, que son independientes entre sí, salvo los tokens del grupo 1, de los que depende el estilo de la barra del grupo 2.

## Open Questions

- Si algún día el Puente debe mostrar "desde el {fecha}", hay que negociar un campo nuevo en `CONTRATO-PUENTE.md`. No bloquea este change.
