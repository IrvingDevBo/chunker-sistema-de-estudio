# Design

## Context

Ver proposal.md (Why). Estado actual que condiciona el enfoque:

- **Sin layout compartido.** Las 16 rutas protegidas de `App.tsx` cuelgan de `<ProtectedRoute>` y cada página dibuja su propia cabecera (logo, "← Tablero", etiqueta de sección, alternador de tema).
- **`StudyPage` mezcla dos estados.** Muestra el formulario de preparación cuando `estado` es nulo y las fases del ciclo cuando `estado.phase` existe (`foco`, `notas`, `sinPantalla`, `cierre`, `terminado`, pendiente de cierre).
- **Fechas.** Las entidades guardan instantes UTC (`DateTime.UtcNow`). EF Core con SQLite los devuelve con `DateTimeKind.Unspecified` y System.Text.Json los serializa sin `Z`. El navegador interpreta un ISO sin zona como hora LOCAL: 00:30 UTC se muestra como 00:30 local del día siguiente. Por eso conviven tres parches en el frontend (`toLocaleDateString()` local, `timeZone: 'UTC'` + `'es-AR'` en `DashboardPage:49` y `SubjectPeekModal:55`, y `plansService.localDate`).
- **El puente** (`BridgeDtos.cs`) usa `DateTimeOffset` y `DateOnly`, no `DateTime`.
- **`CourseImportService:125`** agenda el primer repaso importado a la medianoche **UTC** del día siguiente al estudio. Hoy se ve bien por accidente, porque el navegador la lee como medianoche local.
- **Conteo de pendientes.** `StatsRepository:56` cuenta `ReviewSchedules` sin el filtro `Card.ApprovedAt != null`, que sí aplican `CardRepository` (cola y `CountDueAsync`) y `SubjectRepository`.
- **SM-2.** `Sm2Scheduler.Apply(schedule, grade, now)` es estático y modifica la agenda que recibe. `DueCardDto` lo construyen `CardService:143` (cola) y `StudyService:230` (intercalar).
- **Diálogo.** `ConfirmDialog` ya recibe `confirmLabel` y `cancelLabel` opcionales (por defecto "Confirmar" y "Cancelar"); tiene 10 usos.
- **Biblioteca.** `LibraryPage` ya lee `?subject=`, `?topic=`, `?note=` y `?card=`. `CardsEditor` muestra pregunta y respuesta de cada tarjeta.
- **Estilos.** `index.css` concentra los tokens (color, 6 tamaños, espaciado de 4 px, radios) y el tema claro duplicado en `prefers-color-scheme` y `[data-theme='light']`. `lightModeTint.test.ts` ya parsea esos bloques.

## Goals / Non-Goals

**Goals:**
- Que cada comportamiento de las specs sea verificable con un test en rojo antes del código, incluidos los de contraste: se calculan desde los tokens.
- Un solo punto de verdad para cada concepto repetido: navegación (layout), fechas (helper), conteo de pendientes (mismo predicado), significado de los íconos (registro).

**Non-Goals:**
- Cambiar el algoritmo SM-2 o los umbrales de agenda.
- Rediseñar el tablero más allá de lo que piden las specs (el hub de `subject-study-ui` se conserva).
- Responsive móvil completo. Se respetan los tres `@media (max-width: 640px)` existentes, pero no se diseña una vista móvil nueva.
- Migraciones de base de datos: ningún cambio de esquema.

## Decisions

### D1. Layout autenticado con visibilidad controlada por contexto

Crear `AppLayout` (ruta de layout con `<Outlet/>` bajo `<ProtectedRoute>`) que renderiza `AppNavigation` + contenido. Un `NavigationVisibilityContext` expone `useHideAppNavigation(hidden: boolean)`. `StudyPage` lo llama con `hidden = estado != null && estado.phase !== 'terminado'`, y lo libera al desmontarse.

- *Alternativa descartada:* ocultar por ruta (`/estudiar` sin barra). El formulario de preparación está en la misma ruta y debe mostrar la barra (spec `app-navigation`).
- *Alternativa descartada:* que cada página siga dibujando su cabecera y solo se unifique el estilo. No resuelve la navegación ni elimina la duplicación.
- La etiqueta de sección de cada página (p. ej. "Repaso espaciado · quedan 4") desaparece. El progreso del repaso se muda a la tarjeta (spec `review-session`).

### D2. Fechas: marcar UTC en origen + un helper único en el frontend

- **Backend:** en `ChunkerDbContext.ConfigureConventions`, un `ValueConverter` para `DateTime` y `DateTime?` que hace `DateTime.SpecifyKind(v, DateTimeKind.Utc)` al leer, y deja la escritura igual. Con `Kind = Utc`, System.Text.Json emite `Z`. No cambia el esquema ni los datos guardados.
  - *Alternativa descartada:* un `JsonConverter<DateTime>` global en la API. Arregla el JSON, pero deja `Unspecified` en las comparaciones dentro del servidor. La conversión en EF corrige el origen.
  - **Puente:** sus DTOs son `DateTimeOffset`/`DateOnly`; el conversor de `DateTime` no los toca. Un test de caracterización fija el JSON del puente antes y después.
- **`CourseImportService`:** el primer repaso pasa a ser la medianoche **local** del día siguiente, convertida a UTC. Así la fecha mostrada sigue siendo "fecha-estudio + 1" en hora local, como pide `course-bulk-import`, en lugar de verse un día antes.
- **Frontend:** `shared/dates/` con `formatDate(iso)`, `formatPlanDay(date, today)` ("mañana, viernes 24 de octubre") y `localDateKey(date)`. Todos los usos pasan por el helper y se eliminan los `timeZone: 'UTC'`. El locale se fija una sola vez en el helper (`'es'`).

### D3. Conteo de pendientes: el mismo predicado

`StatsRepository` agrega `s.Card!.ApprovedAt != null` al `CountAsync`, el mismo predicado que `CardRepository.CountDueAsync(null)`. El test de spec compara las tres fuentes: stats, `due-count` y la suma de `reviewsDue` por materia.

- *Alternativa:* inyectar `ICardRepository` en el servicio de stats y reutilizar `CountDueAsync`. Es más DRY, pero cruza repositorios por un solo número. Se prefiere el predicado idéntico cubierto por el test de igualdad.

### D4. Vista previa del intervalo calculada en el servidor

- `DueCardDto` gana `bool IsNew = false` y `IntervalPreviewDto? IntervalPreview = null` (`Again`, `Hard`, `Good`, `Easy`: días enteros). Son parámetros opcionales al final, así que `StudyService` no cambia.
- `CardService`, al armar la cola: `IsNew = schedule.Repetitions < NewCardThreshold` (constante `3` en Application). Solo si es nueva, por cada `Grade` clona la agenda y aplica `Sm2Scheduler.Apply(clone, grade, now)`; el preview es `clone.Interval`. Así el previsto coincide por construcción con lo que pasa al calificar (escenario de spec).
- **Frontend:** 0 → "hoy", 1 → "1 día", N → "N días".
- *Alternativa descartada:* replicar SM-2 en TypeScript. Duplica la regla y puede divergir.
- **Umbral:** `Repetitions < 3`. Cubre la primera calificación y las dos siguientes, mientras los intervalos todavía son cortos y es donde más se aprende a calibrar.

### D5. Atajos del repaso

Un hook `useReviewShortcuts({ revealed, onReveal, onGrade })` con `keydown` en `window`:

- Ignora el evento si `event.target` es `input`, `textarea`, `select` o `contentEditable`, o si hay modificadores (Ctrl, Alt, Meta).
- Espacio y Enter con la respuesta oculta llaman a `onReveal` y hacen `preventDefault` (para que Espacio no haga scroll).
- `1`–`4` solo funcionan con la respuesta revelada.

La pista es un `<kbd>` dentro de cada botón.

### D6. Biblioteca: reordenar, alcance por materia y respuestas ocultas

- **Orden:** selectores → lista de notas → controles del tema (estimación etiquetada, pendientes, copiar/exportar). Tipo y URL del curso se mudan a `SubjectPage` (mismas llamadas de servicio).
- **Notas de toda la materia:** un endpoint nuevo `GET /api/subjects/{id}/notes` que devuelve el resumen de cada nota con el nombre de su tema. Evita N llamadas (una por tema).
- **Estado vacío:** la lista de materias (ya disponible en `/api/subjects`) con enlace a cada una. No hace falta un endpoint de notas recientes.
- **Respuestas ocultas:** `CardsEditor` recibe `hideAnswersByDefault` (lo activa la Biblioteca). Cada tarjeta guarda su propio estado de revelado y, al editar, se fuerza a visible. La vista de autoría tras el pomodoro (`note-card-authoring`) no se toca.

### D7. Diálogo con etiquetas obligatorias

En `ConfirmDialog`, `confirmLabel` y `cancelLabel` pasan a ser **obligatorios** (sin valor por defecto). TypeScript obliga a nombrar la acción en cada uno de los 10 usos, y ningún uso nuevo puede volver a "Cancelar/Confirmar" sin darse cuenta.

### D8. Tono como test de regresión

Un test (vitest) recorre `src/**/*.tsx` y los `.ts` de servicios, sin incluir los tests, y falla si encuentra:

- formas de voseo (lista cerrada: `empezá`, `elegí`, `podés`, `tenés`, `acá`, `respondés`, `aprobás`, `recuperá`, `querés`, `hacé`, `mirá`, `usá`, `escribí`, `guardá`);
- `ficha \d`.

Hace verificable `ui-language` y evita regresiones. Los 14 archivos de test que afirman textos con voseo se actualizan en el mismo grupo.

### D9. Contraste verificable desde los tokens

- Se extiende `lightModeTint.test.ts` (o un test hermano) con una función pura `contrastRatio(hexA, hexB)` y la resolución de los `color-mix` de los tokens.
- Afirma: texto y variantes de texto ≥ 4.5 sobre `surface` y `surface-2`; `--control-border` ≥ 3 sobre `surface`; escalera `bg < surface < surface-2` con diferencia perceptible; y el tinte conservado (requisito existente).
- **Tokens nuevos:** `--control-border`, `--success-text` y los `--*-text` de claro con los valores medidos (`#0c5e58`, `#166534`, `#991b1b`). En oscuro, el mismo criterio. Los hex de relleno de `visual-theme` no cambian.

### D10. Íconos: registro de significados + lucide-react

- `shared/icons.ts` exporta íconos **por significado** (`ThemeDarkIcon`, `PlanTomorrowIcon`, `OffScreenIcon`, `ReviewIcon`, `PracticeIcon`, `LibraryIcon`…), cada uno mapeado a un componente de `lucide-react`. Ningún componente importa `lucide-react` directo: el registro garantiza "un ícono por significado".
- **Tamaño y grosor:** clase `.icon` con `width/height: 1em` y `stroke-width: 2`, alineada al texto.
- **UI-4a (interfaz):** navegación, botones, cabeceras, estados y alternador.
- **UI-4b (contenido):** el resto.
- **Excepciones** (se quedan como emoji o pasan a texto):
  - `<option>` de los `<select>` (prefijo de tipo de materia en `subjects/types.ts`);
  - notificaciones del sistema (`useRemindersWatcher`);
  - cadenas de datos (`banksService`);
  - texto copiado al portapapeles (prompt de Bancos).
- **Emojis emocionales que se conservan:** 🍅, 🔥, 🧠 (marca).

### D11. Bloque de código

`.bloque-codigo code { display: block; font-size: var(--text-sm); line-height: 1.5; font-variant-ligatures: none; }`. `none` desactiva también las alternativas contextuales (`calt`), que es como Cascadia Code dibuja `<=` → `≤`. En tema claro, `--code-bg` y `--code-text` pasan a una pareja clara con AA. El botón "Copiar" usa `--control-border` y una variante de texto con AA.

### D12. Anchos por tipo de pantalla

Tokens `--width-form` (~40rem), `--width-reading` (~70ch) y `--width-wide` (tablero). Cada página declara su tipo con una clase del contenedor del layout. Las 5 pantallas angostas pasan a `form` o `reading` según su contenido: Repaso y nota en `reading`; Estudiar, Bancos y Practicar en `form`; Métricas en `wide`.

### D13. Nueva sesión: crear tema como opción del selector

El selector de tema incluye una última opción "+ Crear tema nuevo…" que muestra el campo de nombre y su botón. El atajo de "lo difícil" marcado se deriva de `selectedTopicId === chip.topicId`, sin estado propio, así que se desmarca solo si el tema cambia por otro medio.

### D14. Practicar: estado y tamaño real

El estado de cada tema sale del conteo "en práctica" que ya expone el tema (`study-phases`). El total de tarjetas disponibles se suma de los temas elegidos (dato del DTO de tema si existe; si no, se agrega al DTO). El aviso compara ese total con el tamaño elegido antes de habilitar "Empezar ronda".

## Risks / Trade-offs

- [El conversor de EF cambia el `Kind` de todos los `DateTime` leídos] → Todos los `DateTime` de las entidades son instantes UTC (verificado: `DateTime.Now` solo se usa para `DateOnly` y textos). Los tests de backend existentes corren en el mismo grupo.
- [Al corregir las fechas, cualquier valor que hoy se guarde como medianoche UTC "simulando" un día local se vería un día antes] → El único caso encontrado es `CourseImportService` y se corrige en D2. El apply debe buscar otros `ToDateTime(... DateTimeKind.Utc)` o `.Date` sobre UTC antes de cerrar UX-1.
- [Las tarjetas importadas antes de este cambio ya guardadas a medianoche UTC se verán un día antes] → Es cosmético: el día de vencimiento real no cambia, porque la cola compara instantes. Se documenta; no se migra.
- [Ocultar respuestas hace más lento revisar o editar tarjetas en la Biblioteca] → Revelado por tarjeta en un clic; editar muestra la respuesta. Es el costo deliberado de LHTL ficha 6.
- [El intervalo previsto sesga hacia "Fácil"] → Solo en tarjetas con < 3 repeticiones, con texto discreto. Si se observa sesgo, el umbral es una constante.
- [Change grande: 12 grupos] → Cadencia por grupo; el orden (UX-4 antes de UI-6, UI-1 antes de UI-3, UI-4b al final) permite cortar el change tras cualquier grupo sin dejar la app rota.
- [Quitar 16 cabeceras puede romper tests que buscan "← Tablero" u otras etiquetas de sección] → Se ajustan en el grupo UX-4.
- [`lucide-react` agrega una dependencia] → Solo se incluyen en el bundle los íconos importados (tree-shaking). El registro D10 aísla la librería en un archivo.

## Migration Plan

- Sin migración de base de datos.
- **Despliegue:** `scripts/build-web.ps1` + reiniciar el Servicio de Windows. Al ser un único proceso, backend y frontend cambian juntos, así que el JSON con `Z` y el helper de fechas llegan a la vez.
- **Rollback:** revertir los commits del grupo afectado. Al no haber cambio de esquema ni de datos, se puede revertir grupo a grupo.

## Open Questions

- **Ícono concreto de Lucide para cada significado** (p. ej. "sin pantalla": `EyeOff` o `Coffee`). Se decide en UI-4a dentro del registro; no cambia specs ni tareas.
- **Texto exacto de los botones de cada uno de los 10 diálogos.** Se redacta en UX-2 siguiendo el requisito de verbos explícitos.
