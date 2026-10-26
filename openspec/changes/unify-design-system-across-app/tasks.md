# Tasks

> Método: cambio de UI con deltas de spec. Verificación **visual** (screenshots
> antes/después claro/oscuro) + tests de **intención** sobre `index.css`
> (`buttonHierarchy.test.ts`, `tokenContrast.test.ts`), que se escriben/ajustan
> por slice. La verificación API+navegador es **única al final** (grupo 7).
> Todos los valores exactos están en `design.md` (D1–D7). Rutas relativas a
> `frontend/src/`.

## 1. Primario con relieve en toda la app (CSS)

- [x] 1.1 En `shared/theme/buttonHierarchy.test.ts`, añadir un test (ROJO) que afirme que el **primario base** (`button` sin `.ghost`/`.secundario`/`.calif`) declara `border-bottom` de 3px y `box-shadow` con halo teal, SIN depender de `.cta-botones`. Ejecutar y verlo fallar.
- [x] 1.2 En `index.css`, reescribir el bloque de relieve del hub (~L1224-1248) a los selectores de base con exclusiones de **D1** (`button:not(.ghost):not(.secundario):not(.calif):not(.chip-x):not(.mic):not([role="tab"]):not(.nota-cabecera):not(.subject-card-abrir):not(.subject-card-abrible)` y `.boton-link:not(.ghost):not(.secundario)`), con los mismos valores de reposo/hover/active. Verificar 1.1 en VERDE.
- [x] 1.3 En `index.css`, añadir esos nuevos selectores al bloque `@media (prefers-reduced-motion: reduce)` (~L1317) para anular `transform`. Verificar leyendo el bloque.
- [x] 1.4 Visual: "Entrar" (login), "Importar" (Importar) y botones sólidos fuera del hub muestran relieve; chips, pestañas, botones `.calif` y cabeceras NO tienen relieve. (Screenshot claro/oscuro.)

## 2. Jerarquía: `ghost` de acción → `secundario` (markup por archivo)

> Regla: `className="ghost"` → `"secundario"`, `className="ghost pequeno"` →
> `"secundario pequeno"`. **NO tocar** (quedan `ghost`): cualquiera con `danger`;
> toggles con plantilla `` `ghost ${… 'activo' …}` ``; "Salir de la sesión"
> (`boton-link ghost pequeno`); y nada en `shared/navigation/` (barra/chrome).
> Ver detalle y motivo en `design.md — D2`.

- [x] 2.1 `features/banks/pages/BanksPage.tsx`: L161 (`ghost pequeno`→`secundario pequeno`), L200 (`ghost`→`secundario`), L227 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.2 `features/reminders/pages/SettingsPage.tsx`: L105 y L359 (`ghost`→`secundario`). **Mantener** L149 y L284 (`ghost danger`).
- [x] 2.3 `features/notes/pages/LibraryPage.tsx`: L421, L429, L435, L440 (`ghost`→`secundario`); L480 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.4 `features/notes/components/NoteDetail.tsx`: L235, L312, L363 (`ghost`→`secundario`); L329, L357 (`ghost pequeno`→`secundario pequeno`). **Mantener** L367 (`ghost danger`).
- [x] 2.5 `features/notes/components/NewNoteForm.tsx`: L37, L54 (`ghost`→`secundario`).
- [x] 2.6 `features/notes/components/VaultExportButton.tsx`: L66, L74 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.7 `features/cards/components/CardsEditor.tsx`: L252 (`ghost`→`secundario`); L233, L324, L338, L355 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.8 `features/cards/pages/ReviewPage.tsx`: L238 (`ghost pequeno`→`secundario pequeno`). **Mantener** L275 (`boton-link ghost pequeno` = "Salir de la sesión").
- [x] 2.9 `features/review-mixes/pages/ReviewLaunchPage.tsx`: L163 (`ghost pequeno`→`secundario pequeno`), L213 (`ghost`→`secundario`). **Mantener** L152 (`ghost danger pequeno`).
- [x] 2.10 `features/rounds/pages/RoundsPage.tsx`: L466 (`ghost`→`secundario`); L309, L389, L416 (`ghost pequeno`→`secundario pequeno`). **Mantener** L332, L333 (toggles `…'activo'…` "La saqué/La fallé").
- [x] 2.11 `features/rounds/components/CardPicker.tsx`: L107, L108, L109 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.12 `features/rounds/components/ConnectionPrompt.tsx`: L42 (`ghost`→`secundario`).
- [x] 2.13 `features/subjects/pages/SubjectPage.tsx`: L348 (`ghost`→`secundario`); L331, L352, L438, L453, L460, L467 (`ghost pequeno`→`secundario pequeno`). **Mantener** L471, L538 (`ghost danger pequeno`) y L524 (toggle de tipo `…'activo'…`).
- [x] 2.14 `features/subjects/components/SubjectPeekModal.tsx`: L118 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.15 `features/subjects/components/CourseUrlEditor.tsx`: L55 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.16 `features/subjects/pages/DashboardPage.tsx`: L320 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.17 `features/subjects/components/ImportIntoSubject.tsx`: L52 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.18 `features/pomodoro/components/FocusPhase.tsx`: L89, L107 (`ghost`→`secundario`). **Mantener** L110, L115 (`ghost danger`).
- [x] 2.19 `features/pomodoro/components/CierrePhase.tsx`: L161 (`ghost`→`secundario`). **Mantener** L107, L115 (toggles `…'activo'…`).
- [x] 2.20 `features/pomodoro/components/EsperandoNotaPhase.tsx`: L75 (`ghost`→`secundario`), L104 (`ghost pequeno`→`secundario pequeno`).
- [x] 2.21 `features/pomodoro/components/NotesPhase.tsx`: L206 (`ghost`→`secundario`). `features/pomodoro/components/PendingClosurePhase.tsx`: L167 (`ghost`→`secundario`). `features/pomodoro/pages/StudyPage.tsx`: L420 (`ghost`→`secundario`).
- [x] 2.22 `features/pomodoro/components/SetupForm.tsx`: L315 (`ghost`→`secundario`). **Mantener** L251 (toggle de tema `…'activo'…`).
- [x] 2.23 `features/study/pages/InterleavePage.tsx`: L163 (`ghost`→`secundario`). **Mantener** L116 ("Salir de la sesión").
- [x] 2.24 `features/plans/pages/PlanPage.tsx`: L183 (`ghost`→`secundario`). `features/videos/components/VideoLinker.tsx`: L71 (`ghost`→`secundario`). `features/import/components/CardUpdateImport.tsx`: L80 (`ghost`→`secundario`). `features/actionItems/components/ActionItemTask.tsx`: L105 (`ghost`→`secundario`). **Mantener** `features/videos/pages/VideosPage.tsx` L129 (`ghost danger`) y `features/metrics/pages/MetricsPage.tsx` L185/L193 (toggles de vista).
- [x] 2.25 Visual: recorrer las pantallas tocadas en claro/oscuro; confirmar que no quedó ningún `ghost` de acción de solo-borde y que las densas (SubjectPage temas, CardsEditor, NoteDetail) no se ven recargadas (Risk 1 de design.md). Anotar si alguna necesita variante más tenue.

## 3. Componente FilePicker

- [x] 3.1 Crear `shared/components/FilePicker.tsx` según `design.md — D3` (input oculto + botón `secundario` + nombre; entrega `{name, content}[]`). Importar `Paperclip as AttachIcon` en `shared/icons.ts`.
- [x] 3.2 En `index.css`, añadir `.file-picker` (inline-flex, gap `--space-3`, `margin-block: var(--space-2) var(--space-4)`) y `.file-picker-nombre` (muted).
- [x] 3.3 Usar `FilePicker` en `features/import/pages/ImportPage.tsx` en lugar de los `input[type=file]` de L136 (multiple) y L220 (single), conectando `onFiles` a `leerArchivos`/`leerArchivoCurso`.
- [x] 3.4 Usar `FilePicker` en `features/subjects/components/ImportIntoSubject.tsx` (L73, single), conectando a `readFile`.
- [x] 3.5 Visual + funcional: en Importar, el selector se ve como botón de la app, muestra el nombre al elegir, hay aire con "Importar", y la importación sigue funcionando (contra base de prueba aislada).

## 4. Checkbox / radio con estilo propio (CSS)

- [x] 4.1 En `shared/theme/tokenContrast.test.ts`, añadir (ROJO) una aserción de que la marca del checkbox (`#fff` sobre `--accent-fill`) tiene contraste suficiente en ambos temas. Ejecutar y verlo fallar (o nacer en verde si ya cumple; documentarlo).
- [x] 4.2 En `index.css`, añadir el bloque de `input[type='checkbox']`/`input[type='radio']` de `design.md — D4` (appearance:none, forma, teal al marcar, `::after`). Verificar que gana en especificidad a `input{height:2.55rem}` (L277).
- [ ] 4.3 Visual: Ajustes ("Activo"), selección de tarjetas en Rondas (CardPicker), selección de materias/temas en mezclas, sonido en SetupForm — checkbox redondeado/teal, no el nativo. (Screenshot claro/oscuro.)

## 5. Header: columna de luz, alto, centrado, "Más", desplegable (CSS)

- [x] 5.1 En `index.css`, cambiar `.app-nav a` → `.app-nav > a` en las reglas de L473 (`:hover`) y L526 (padding/color), y eliminar el indicador viejo `box-shadow: inset 0 -3px 0 var(--nav-active)` de `.app-nav a.activa`/`.ghost.activa` (L535).
- [x] 5.2 En `index.css`, aplicar el bloque del header de `design.md — D5`: `.topbar` (align stretch, `min-height:72px`, padding vertical 0), `.brand`/`.topbar-right` (align-self center; brand inline-flex + gap + 1.55rem), `.app-nav` (align stretch, gap 2px), `.app-nav > a` (padding `14px 16px 6px`, flex, gap 7px), `.app-nav .app-nav-mas > .ghost` (padding `16px 16px 4px` = fix de baseline), hover, el **activo = columna de luz** (los 3 gradientes), y `.app-nav-menu`/`.app-nav-menu a` tematizados.
- [x] 5.3 En `shared/theme/tokenContrast.test.ts`, añadir (ROJO→VERDE) que el color del indicador activo del nav (acento sobre `--nav-bg`) alcanza ≥3:1 y que el texto del desplegable (`--text` sobre `--surface`) cumple AA en ambos temas.
- [x] 5.4 Visual: sección activa = columna de luz (degradado que se funde hacia ~2/3 + barras a toda la altura, sin subrayado); "Más" alineado por baseline con los enlaces; desplegable con color del tema (claro y oscuro); alto del header cómodo; texto con centrado óptico.

## 6. Iconos

- [x] 6.1 En `shared/icons.ts`: `Drama as PracticeIcon` → `Dumbbell as PracticeIcon`; el import de `ReviewIcon` → `CalendarDays as ReviewIcon`; añadir `BrainCog as BrandIcon` y `Paperclip as AttachIcon` (si no se hizo en 3.1).
- [x] 6.2 Reemplazar el emoji de marca `🧠` por `<BrandIcon className="brand-icon" aria-hidden="true" />` en `shared/navigation/AppNavigation.tsx` (L68), `features/auth/pages/LoginPage.tsx` (L38) y `features/auth/pages/RegisterPage.tsx` (L35). Añadir `.brand-icon { width:1.4em; height:1.4em; }` en `index.css`. **No** tocar los `🧠` de prosa (BridgePage, EsperandoNotaPhase, NotesPhase).
- [x] 6.3 Verificar `shared/icons.test.ts` en verde (los nombres `ReviewIcon`/`PracticeIcon` siguen existiendo) y, visualmente, que el nav muestra pesa (Practicar), calendario (Repasar) y cerebro-engranaje (marca); confirmar con Irving el cambio global de `ReviewIcon` a calendario (afecta Settings, ReviewLaunch, SubjectPeek, Dashboard, SubjectPage).

## 7. Verificación final y cierre

- [x] 7.1 Correr toda la suite del front (`npm test` en `frontend/`) en verde, incluidos `buttonHierarchy.test.ts`, `tokenContrast.test.ts`, `icons.test.ts`.
- [ ] 7.2 Verificación visual ÚNICA (API + navegador) contra la base de prueba aislada, en claro y oscuro: Login, Importar, Repasar(mezclas), Biblioteca, Ajustes, Practicar/Rondas, SubjectPage y el header en todas; comparar contra baseline.
- [x] 7.3 Anotar en `BACKLOG.md` lo que queda fuera: reestilar toggles (`ghost activo`), "Eliminar"/`ghost danger`, y componentes propios para popups de `select`/fecha/hora.

## Workflow follow-up

- Sugerir el/los commits por grupo (cadencia por defecto: por grupo) para que Irving los revise y commitee; no ejecutar commits.
- Archivar el change tras la revisión final de Irving (`/opsx:archive`).
