# Tasks

> Grupos UX (1–6) primero y UI (7–13) después. Orden obligatorio: UX-4 (grupo 4) antes de UI-6 (grupo 12); UI-1 (grupo 7) antes de UI-3 (grupo 9); UI-4b (grupo 13) es el último grupo de implementación. Por slice: test en ROJO desde el escenario de la spec y luego el código en VERDE. Verificación API + navegador ÚNICA en el grupo 14.

## 1. UX-1 · Datos visibles correctos (conteo, fechas, plural)

- [x] 1.1 Test en rojo (backend): con 4 tarjetas aprobadas vencidas + 1 en práctica vencida, las stats del tablero dan 4, igual que `due-count` y que la suma de `reviewsDue` por materia (spec `scoped-review`); verificar que falla con 5
- [x] 1.2 Agregar `ApprovedAt != null` al conteo de `StatsRepository` (design D3) y verificar que el test 1.1 pasa
- [x] 1.3 Test en rojo (backend): una entidad leída de la base devuelve `DateTime` con `Kind = Utc` y su JSON termina en `Z` (spec `date-display`); test de caracterización del JSON del puente (`/bridge`) que fija su formato actual de fechas
- [x] 1.4 Agregar el `ValueConverter` de `DateTime`/`DateTime?` en `ConfigureConventions` (design D2) y verificar que pasan el 1.3 y toda la suite de backend
- [x] 1.5 Test en rojo: un curso importado con fecha-estudio D agenda su primer repaso a la medianoche LOCAL de D+1 expresada en UTC; corregir `CourseImportService` y verificar el test; buscar otros `ToDateTime(..., DateTimeKind.Utc)` o `.Date` sobre UTC y documentar en el commit lo encontrado
- [x] 1.6 Tests en rojo (frontend) del helper `shared/dates/`: un ISO `...T00:30:00Z` en UTC-4 se formatea como el día anterior; `formatPlanDay` devuelve "mañana, viernes 24 de octubre" para el 23-oct; luego implementar el helper y verificar que pasan
- [x] 1.7 Reemplazar todos los formateos de fecha (CardsEditor, LibraryPage, ReviewPage, ActionItemTask, VaultExportButton, DashboardPage, SubjectPeekModal, PlanPage/plansService) por el helper, quitar los `timeZone: 'UTC'`, y verificar con `grep -rn "toLocaleDateString\|timeZone: 'UTC'" frontend/src` que solo queda el helper y que la suite de frontend pasa
- [x] 1.8 Test en rojo: con un tema de 1 nota, la acción dice "Copiar la nota" (spec `note-library`, plural); corregir y verificar el test

## 2. UX-2 · Textos en español neutro y diálogos explícitos

- [x] 2.1 Test en rojo de tono (design D8): recorre `src` (sin tests) y falla ante voseo de la lista cerrada o `ficha \d`; verificar que hoy falla y lista los ~18 casos
- [x] 2.2 Reescribir los textos con voseo y la jerga ("LHTL ficha 7") en español neutro con "tú", incluida la señal de enfoque ("Recupera de memoria"), y actualizar los 14 archivos de test que afirmaban los textos viejos; verificar que el test 2.1 y la suite pasan
- [x] 2.3 Reformular la indicación del campo de pregunta (`::` separa pregunta y respuesta al importar) y el botón deshabilitado de Practicar ("elige al menos un tema"); tests de spec `ui-language` en verde
- [x] 2.4 Test en rojo: `ConfirmDialog` exige `confirmLabel` y `cancelLabel` (sin "Confirmar"/"Cancelar" por defecto) y el diálogo de cancelar sesión ofrece "Seguir estudiando" / "Sí, cancelar sesión" con foco inicial en el botón seguro (spec `confirmation-dialog`)
- [x] 2.5 Hacer obligatorias las etiquetas (design D7) y redactar verbos explícitos en los 10 usos; verificar que `tsc -b` compila y los tests de 2.4 y de `confirmation-dialog` pasan

## 3. UX-3 · Sesión de repaso (teclado, progreso, intervalo previsto)

- [x] 3.1 Test en rojo (backend): la cola marca `IsNew` cuando `Repetitions < 3` y trae `IntervalPreview` solo en nuevas; con "Bien" el previsto coincide con el intervalo real tras calificar (spec `review-session`)
- [x] 3.2 Extender `DueCardDto` con parámetros opcionales y calcular el preview en `CardService` clonando la agenda y aplicando `Sm2Scheduler.Apply` (design D4); verificar 3.1 y que `StudyService`/intercalar no cambia
- [x] 3.3 Tests en rojo (frontend) de atajos: Espacio/Enter revela; 1–4 califica solo con la respuesta revelada; nada se dispara con el foco en un campo de texto ni con modificadores
- [x] 3.4 Implementar `useReviewShortcuts` (design D5) con la pista `<kbd>` en cada botón; verificar 3.3
- [x] 3.5 Tests en rojo: progreso "2 de 4" dentro de la tarjeta; botones con intervalo previsto en tarjeta nueva y sin él en tarjeta madura; luego implementarlo y verificar
- [x] 3.6 Rediseñar la señal de enfoque para que no parezca botón (sin bloque relleno ni cursor de acción), conservando su presencia y desaparición al revelar (delta `visual-theme`); verificar los tests de la señal existentes

## 4. UX-4 · Navegación global

- [x] 4.1 Tests en rojo (spec `app-navigation`): una página secundaria muestra la barra con Estudiar/Repasar/Practicar/Biblioteca; el menú "Más" lleva a Métricas; la entrada activa se marca (también "Más" para secciones secundarias)
- [x] 4.2 Crear `AppLayout` + `AppNavigation` como ruta de layout bajo `ProtectedRoute` (design D1), con alternador de tema y cerrar sesión; verificar 4.1
- [x] 4.3 Tests en rojo: en `StudyPage` la barra se muestra en el formulario de preparación y se oculta en foco, notas, sin pantalla y cierre; reaparece al cancelar o terminar
- [x] 4.4 Implementar `NavigationVisibilityContext` + `useHideAppNavigation` y usarlo en `StudyPage`; verificar 4.3
- [x] 4.5 Quitar las cabeceras propias de las 16 páginas protegidas (conservando el CTA "▶ Continuar" del tablero) y ajustar los tests que buscaban "← Tablero" o etiquetas de sección; verificar la suite completa de frontend

## 5. UX-5 · Biblioteca con contenido primero

- [x] 5.1 Test en rojo (backend): `GET /api/subjects/{id}/notes` devuelve las notas de todos los temas de la materia con el nombre del tema; 404 si la materia no existe; implementar y verificar (design D6)
- [x] 5.2 Tests en rojo (frontend, spec `note-library`): con materia y sin tema se ven las notas de todos sus temas con su tema; elegir un tema acota; la lista aparece antes que los controles; no aparecen tipo ni URL del curso
- [x] 5.3 Reordenar `LibraryPage`, usar el endpoint nuevo y mostrar la estimación con etiqueta visible; verificar 5.2 y el escenario de estimación etiquetada
- [x] 5.4 Test en rojo + implementación del estado vacío (lista de materias con enlace) sin materia elegida; verificar
- [x] 5.5 Tests en rojo: en la Biblioteca las tarjetas muestran pregunta sin respuesta; revelar una no revela las demás; editar muestra la respuesta; la vista de autoría tras el pomodoro sigue mostrando respuestas
- [x] 5.6 Agregar `hideAnswersByDefault` a `CardsEditor` y activarlo solo en la Biblioteca; verificar 5.5 y los tests existentes de `CardsEditor`

## 6. UX-6 · Página de materia, nueva sesión y práctica

- [x] 6.1 Tests en rojo (spec `subject-study-ui`): cada tema enlaza a `/biblioteca?subject=…&topic=…`; "Eliminar" está en una zona final separada y pide confirmación; la página permite cambiar tipo y URL del curso
- [x] 6.2 Implementar 6.1 en `SubjectPage` (mudando tipo/URL desde la Biblioteca) y mover "+ Nueva materia" junto a "Mis materias" en el tablero; verificar 6.1 y los tests existentes del hub
- [x] 6.3 Tests en rojo (spec `study-session-setup`): cada atajo muestra su materia; el elegido queda marcado y se desmarca al cambiar el tema por el selector; crear tema es una opción del selector y deja el tema elegido
- [x] 6.4 Implementar 6.3 en `SetupForm` (design D13); verificar
- [x] 6.5 Tests en rojo (delta `study-phases`): Practicar muestra "aprobado" / "N en práctica" por tema y avisa "la ronda tendrá 3 preguntas" cuando se piden 15 con 3 tarjetas
- [x] 6.6 Implementar 6.5 en `RoundsPage` (agregando el total de tarjetas al DTO de tema si no existe, design D14); verificar 6.5 y la suite de backend si cambió el DTO

## 7. UI-1 · Contraste y superficies (tokens)

- [x] 7.1 Test en rojo (design D9): `contrastRatio` + resolución de tokens; afirma texto y variantes ≥ 4.5 sobre `surface`/`surface-2`, `--control-border` ≥ 3 sobre `surface`, escalera `bg < surface < surface-2` y tinte conservado, en claro y oscuro; verificar que hoy falla en los pares medidos (3.72, 3.41, 4.39, 1.43)
- [x] 7.2 Ajustar los tokens de ambos temas (variantes `--*-text`, `--control-border`, superficies) sin cambiar los hex de relleno de `visual-theme`, y aplicar `--control-border` a inputs, selects y botones secundarios; verificar 7.1 y `lightModeTint.test.ts`

## 8. UI-2 · Tipografía y jerarquía

- [x] 8.1 Pasar el texto de lectura (descripciones, explicaciones de fase, cuerpo de tarjetas) a `--text-base` y dejar `--text-sm` para metadatos; verificar con `grep -c "var(--text-sm)" frontend/src/index.css` que bajó y revisando que ningún tamaño quedó fijo (`grep -E "font-size:\s*[0-9]"` vacío)
- [x] 8.2 Panel de estadísticas del tablero: número y etiqueta alineados y botones de igual ancho; verificar en la verificación final (grupo 14) y que los tests del hub siguen en verde

## 9. UI-3 · Componentes reconocibles

- [x] 9.1 Estilos: botón secundario con `--control-border`; deshabilitado claramente inactivo (no solo opacidad); `.pill` de estado sin apariencia de botón; variante `.danger` para Eliminar materia y ✕ de tarjeta (✕ más grande y separada del lápiz); verificar con los tests de 7.1 para los colores nuevos y revisión en el grupo 14
- [x] 9.2 Agregar `:focus-visible` global con contraste ≥ 3:1 en ambos temas (incluido sobre teal), cubierto por el test de contraste; verificar recorriendo con Tab en el grupo 14
- [x] 9.3 Botones de calificación del repaso más grandes sin romper la pista `<kbd>` de 3.4; verificar que los tests del repaso siguen en verde

## 10. UI-4a · Íconos de interfaz con lucide-react

- [x] 10.1 Agregar `lucide-react` (`npm install lucide-react` en `frontend`) y verificar que `npm run build` compila
- [x] 10.2 Test en rojo: el registro `shared/icons.ts` no repite el mismo componente de Lucide para dos significados, y ningún archivo fuera del registro importa `lucide-react`
- [x] 10.3 Crear el registro (design D10) y la clase `.icon`; reemplazar los emojis de la barra, botones, cabeceras, estados y alternador de tema (resolviendo el 🌙 triple); verificar 10.2, la suite y el build

## 11. UI-5 · Bloque de código

- [x] 11.1 Tests en rojo (delta `note-rich-content`): el `<code>` del bloque es de bloque y declara ligaduras desactivadas (asertando la regla CSS aplicada); el texto copiado conserva `<=`
- [x] 11.2 Aplicar design D11 (display block, line-height propio, `font-variant-ligatures: none`, fondo y texto de código con AA en claro, "Copiar" con contraste); verificar 11.1 y el test de contraste

## 12. UI-6 · Anchos por tipo de pantalla

- [x] 12.1 Agregar tokens `--width-form`, `--width-reading` y `--width-wide`, y la clase de contenedor que declara cada página en `AppLayout`; asignar Repaso y nota → reading, Estudiar/Bancos/Practicar → form, Métricas y tablero → wide; verificar que el build compila y revisar en el grupo 14 a 1568 px de ancho

## 13. UI-4b · Íconos en el contenido (último grupo de implementación)

- [x] 13.1 Reemplazar los emojis de contenido (Metodología, Rondas, Bancos, Ajustes, Importar, Videos, Puente, etc.) por íconos del registro, conservando 🍅, 🔥 y 🧠; verificar la suite de frontend y el test 10.2
- [x] 13.2 Dejar documentadas en un comentario de `shared/icons.ts` las excepciones que siguen con emoji o texto (`<option>`, notificaciones, `banksService`, prompt al portapapeles); verificar con una búsqueda de emojis en `src` que solo quedan las excepciones y los emocionales

## 14. Verificación final, documentación y limpieza

- [x] 14.1 Agregar a `COMANDOS.md` la sección "Novedades — polish-ui-and-ux" (endpoint `GET /api/subjects/{id}/notes`, campos nuevos de la cola, conversor de fechas) y registrar en `BACKLOG.md` lo fuera de alcance si no está (remoto/GitHub, `npm audit` con 8 high, `build-web.ps1` que no revisa `$LASTEXITCODE`); verificar que los comandos documentados corren contra `:5226`
- [x] 14.2 Verificación ÚNICA API + navegador contra la base aislada (`.\scripts\build-web.ps1`, copiar `wwwroot` a `bin`, `dotnet run --project backend\Chunker.Api --launch-profile test`), con datos `[TEST]` y usuario `*@test.local`, en tema claro y oscuro: contador 4 = cola; fechas nocturnas correctas; navegación oculta en el pomodoro; atajos e intervalo previsto en el repaso; Biblioteca con notas primero y respuestas ocultas; diálogos con verbos; foco visible con Tab; bloque de código sin `≤`
- [x] 14.3 Limpiar: detener solo el proceso de `:5226`, borrar `chunker-test.db` (+ `-wal`/`-shm`) y verificar que el servicio de `:5225` sigue activo y que `git status` no muestra archivos de prueba

## Workflow follow-up

- Revisión de Irving por grupo (cadencia elegida en el apply) y commit sugerido en cada parada.
- Pasada del `tutor` al cerrar (que Chunker siga siendo material de estudio), según el modo de ejecución elegido.
- Archivar el change (`/opsx:archive`) tras la revisión final y sincronizar las specs.
