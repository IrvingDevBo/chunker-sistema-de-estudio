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
- **Claro:** `--bg: color-mix(accent 7%, #d2dddc)`, `--surface: color-mix(accent 5%, #edf4f3)`, `--surface-2: color-mix(accent 5%, #ffffff)`, `--border: color-mix(accent 16%, #cdd8d6)`, `--shadow: rgba(23,35,38,.10)`. L* aproximado: página 84.3, tarjeta 93.1 (+8.9), caja 97.3 (+4.1).
- *Corrección durante el apply (2026-10-24):* los valores originales (`7% #dfe8e7` / `6% #f6faf9` / `9% #ffffff`) no cumplían la spec: la tarjeta subía solo 6.75 L* sobre la página (se pide ≥ 8) y la caja interna quedaba a 0.3 L* de la tarjeta (se pide ≥ 3.5, escenario "Las cajas no se funden con el fondo"). Irving comparó cuatro variantes en vivo, en ambos temas, y eligió estos valores.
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
- `.subject-card-abrir:hover` (el nombre de la materia en su tarjeta): mismo problema y misma causa. Hoy la regla global le pinta el fondo teal oscuro detrás del texto. Se arregla igual: selector más específico, fondo transparente y color heredado.
- Hero: el botón "Videos" pasa a `inline-flex` con `align-items: center` y `gap`. Hoy es `display: block` estirado a la altura de "Continuar", así que el texto queda pegado arriba.

**D12. Jerarquía de botones en tres niveles (valores validados en vivo, en ambos temas).**
- **Primario** ("Continuar", "Empezar"): teal sólido como hoy, más relieve: borde inferior de 3 px con el acento mezclado con negro, y sombra con un halo teal. En hover sube 1 px y crece la sombra; en `:active` se hunde 1 px.
- **Secundario** (`.boton-link.secundario` y `button.secundario`: Videos, Repasar hoy, Intercalar, Planificar mañana, Importar, Puente, Metodología, Ajustes y "+ Nueva materia"):
  - En reposo: fondo `color-mix(accent 12%, --surface)` (14 % en oscuro), borde `color-mix(accent 40%, --control-border)`, borde inferior de 2 px más teñido (55 %) y sombra leve.
  - En hover, modo claro: fondo `accent 20%` y sube 1 px.
  - En hover, modo oscuro: **se ilumina**. Fondo `color-mix(accent 30%, --surface-2)`, borde brillante, texto blanco y halo. *Por qué distinto:* en oscuro, mezclar teal con la superficie oscura apenas cambiaba (o incluso oscurecía), e Irving no notaba el hover.
- **Terciario** (`.ghost`: Cerrar sesión, Más, chips): solo borde, como hoy.
- Con `prefers-reduced-motion: reduce` no hay desplazamiento: queda solo el cambio de color y de sombra.
- *Modifica `visual-theme` "Acento teal racionado":* hasta ahora los secundarios debían ser neutros. Con el borde solo, Irving no los leía como pulsables. La regla pasa a "acento **sólido** solo en la acción principal; los secundarios pueden llevar un tinte diluido (≤ 15 %)".
- *Alternativas descartadas:* transparente con borde (pierde la lectura de botón), "elevado" neutro (sin carácter) y contorno teal (compite con "Continuar").

**D13. Tarjeta de materia elevable.**
- En reposo, sombra leve.
- En `.subject-card-abrible:hover`: sube 2 px, la sombra crece, el borde se tiñe (`accent 45%`) y el nombre se subraya.
- No se toca el fondo, para conservar el tinte de cada materia (`subject-tint`).
- *Por qué:* el cuerpo de la tarjeta ya abre el detalle (spec "Tarjeta de materia calma"), pero solo con su borde no se veía como algo seleccionable.

**D14. Materias/Proyectos como pestañas (componente `Tabs`).**
- Componente reutilizable en `shared/components/Tabs.tsx` con el patrón WAI-ARIA de pestañas:
  - `role="tablist"` con `aria-label`, `role="tab"` con `aria-selected` y `aria-controls`, y el contenido con `role="tabpanel"` y `aria-labelledby`.
  - *Roving tabindex*: solo la pestaña activa tiene `tabIndex=0`.
  - Teclado: flechas ←/→ circulares, Home/End, y activación automática al moverse.
- En `DashboardPage` reemplaza al grupo de botones con `aria-pressed`. La tarjeta "Mis materias"/"Mis proyectos" es el `tabpanel`.
- CSS en una clase propia `.tabs`, tipo carpeta:
  - La primera pestaña va alineada al borde izquierdo de la tarjeta.
  - La activa tiene el mismo fondo que la tarjeta y queda unida a ella (`margin-bottom: -1px`). Lleva borde superior teal de 4 px y texto en acento con negrita fuerte.
  - La inactiva va sin fondo ni borde, con texto apagado, y se aclara en hover.
  - La esquina superior izquierda de la tarjeta queda recta.
- *Por qué una clase nueva:* `.vista-toggle` también la usa `MetricsPage` para un interruptor que no está pegado a una tarjeta. Ese no cambia.

## Risks / Trade-offs

- [Los tests del tablero buscan Materias/Proyectos con `aria-pressed`] → En la 4.3 pasan a `role="tab"` y `aria-selected`.
- [El relieve y la elevación mueven elementos] → Se desactiva el desplazamiento con `prefers-reduced-motion`.
- [Un tinte en los secundarios podría restarle protagonismo a "Continuar"] → El tinte tiene un tope del 15 % y queda cubierto por un test. El sólido sigue siendo exclusivo del primario.

- [Contraste de `--muted` y bordes sobre superficies más claras] → Tarea de medición AA, par por par, en ambos temas antes de cerrar el grupo 1.
- [Tests que buscan textos viejos ("bitácora", "cabos sueltos", "vencidas") y la cabecera de la barra] → Se actualizan dentro del grupo que cambia el texto; los fixtures con el **valor** `vencido` no cambian.
- [La barra oculta deja una sesión sin salida] → D5 agrega "Salir de la sesión" con su escenario de spec y su test.
- [Borrar un tema destruye historial y métricas] → Confirmación con conteos y verbos explícitos. Es irreversible por diseño, y se dice.
- [Hamburguesa duplicando enlaces] → Un solo render reubicado por CSS (D4). Los tests de `AppNavigation` siguen encontrando un enlace por sección.
- [Change grande] → Siete grupos independientes, revisables por separado aunque la cadencia elegida sea "todo junto".

## Migration Plan

Sin migración de datos ni de backend. El despliegue es el build habitual del frontend. Para revertir basta con revertir los commits por grupo, que son independientes entre sí, salvo los tokens del grupo 1, de los que depende el estilo de la barra del grupo 2.

## Open Questions

- Si algún día el Puente debe mostrar "desde el {fecha}", hay que negociar un campo nuevo en `CONTRATO-PUENTE.md`. No bloquea este change.
