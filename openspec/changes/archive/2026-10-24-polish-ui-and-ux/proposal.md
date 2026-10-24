# Proposal

## Why

Una auditoría de UX y UI hecha el 2026-10-23 con datos `[TEST]` en el entorno aislado (`:5226`) encontró tres errores de datos visibles: el contador de repasos pendientes no coincide con la cola, las fechas salen con un día de más y hay un plural roto. También encontró fricción en los flujos principales: no hay navegación común, la Biblioteca esconde las notas, el repaso solo se maneja con mouse y los textos mezclan voseo con "tú". Y en lo visual, el tema claro incumple el contraste AA que la spec `visual-theme` ya exige. Además, la Biblioteca muestra las respuestas de las tarjetas a la vista, lo que contradice la ficha 6 de LHTL (ilusiones de competencia). Todo se corrige junto porque comparte las mismas pantallas y tokens, y porque arreglar lo visual sin la navegación común obligaría a tocar 16 cabeceras dos veces.

## What Changes

**UX: comportamiento, flujos y textos**

- **Errores de datos:** el contador "repasos pendientes" del tablero cuenta solo tarjetas aprobadas, igual que la cola. Las fechas se muestran en hora local en toda la app; hoy la API envía UTC sin `Z` y conviven tres estrategias de formateo. "1 notas" pasa a singular.
- **Textos:** español neutro con "tú" en toda la UI (hoy hay 18 casos de voseo). Los diálogos de confirmación usan verbos explícitos en vez de "Cancelar/Confirmar". Se quita la jerga interna ("LHTL ficha 7"). El aviso sobre `::` se reformula, no se elimina, porque `::` es el separador real de importación y exportación. Planificar muestra la fecha legible.
- **Repaso:** atajos de teclado (Espacio/Enter para revelar; 1–4 para calificar), progreso dentro de la tarjeta y una señal de enfoque que no se lee como botón. Las **tarjetas nuevas** muestran bajo cada calificación cuándo volverían; el intervalo lo calcula el backend.
- **Navegación global:** una barra común (Estudiar · Repasar · Practicar · Biblioteca + menú "Más") reemplaza las 16 cabeceras propias de cada página. Se oculta durante las fases del pomodoro.
- **Biblioteca:** las notas van primero. La configuración de la materia (tipo, URL del curso) se muda a la página de la materia. La estimación del tema lleva una etiqueta visible. Se agrega un estado vacío útil y se pueden ver las notas de toda una materia sin elegir tema. **Las respuestas de las tarjetas quedan ocultas por defecto** y se revelan con clic.
- **Materia, sesión y práctica:**
  - Los temas llevan a sus notas, los estados no parecen botones y "Eliminar" queda separado y con estilo de peligro.
  - En la nueva sesión, el tema elegido queda marcado, cada tema muestra su materia y hay un solo flujo para elegir tema.
  - Practicar muestra el estado de cada tema y avisa si el tamaño de la ronda supera las tarjetas disponibles.

**UI: capa visual**

- **Contraste:** superficies y bordes distinguibles (bordes de controles ≥ 3:1). Las variantes de texto cumplen AA en ambos temas sin cambiar los hex de relleno que fija `visual-theme`.
- **Tipografía:** el texto de lectura pasa a tamaño base; el pequeño queda solo para metadatos.
- **Componentes:** botón secundario visible, deshabilitado claro, etiqueta de estado distinta de un botón, `:focus-visible` propio, variante de peligro y botones de calificación más grandes.
- **Íconos:** se adopta `lucide-react` en todo lo técnicamente posible, primero en la interfaz y luego en el contenido, con un ícono por significado. Hay excepciones documentadas: `<option>`, notificaciones del sistema, cadenas de datos y texto copiado.
- **Bloque de código:** interlineado normal y sin ligaduras (`<=` se ve como `<=`). El fondo y el botón "Copiar" se ajustan al tema claro.
- **Layout:** anchos por tipo de pantalla (formulario vs. lectura). "+ Nueva materia" queda junto a "Mis materias".

**Dependencia nueva:** `lucide-react`.

## Capabilities

### New Capabilities

- `app-navigation`: navegación común entre las páginas autenticadas (secciones principales, menú secundario, sección activa) y su ocultamiento durante las fases del pomodoro.
- `review-session`: interacción de la sesión de repaso espaciado (atajos de teclado, progreso, vista previa del intervalo en tarjetas nuevas).
- `note-library`: exploración de notas en la Biblioteca (contenido primero, estado vacío, alcance por materia, respuestas ocultas, estimación del tema etiquetada).
- `date-display`: cómo se muestran las fechas y horas en la UI (hora local del usuario, un solo criterio).
- `ui-language`: tono y redacción de la interfaz (español neutro con "tú", acciones con verbos explícitos, sin jerga interna).
- `study-session-setup`: formulario para preparar una sesión de estudio (elegir tema con un flujo único, selección visible, materia de cada tema).

### Modified Capabilities

- `visual-theme`: la señal de enfoque cambia su texto literal (sin voseo) y su forma (no debe leerse como un botón). Se agregan requisitos de límites de controles distinguibles, estados de controles (deshabilitado, peligro, foco, etiqueta vs. botón) e iconografía con un significado por ícono.
- `confirmation-dialog`: el botón seguro y el de confirmar usan verbos explícitos que nombran la acción, en lugar de "Cancelar" / "Confirmar" genéricos.
- `scoped-review`: el contador global de repasos pendientes del tablero usa el mismo criterio que la cola (solo aprobadas y vencidas).
- `subject-study-ui`: la página de la materia enlaza cada tema con sus notas, distingue estados de acciones, separa la eliminación y aloja la configuración de la materia.
- `study-phases`: la fase de práctica muestra el estado de cada tema y avisa cuando el tamaño de ronda pedido supera las tarjetas disponibles.
- `note-rich-content`: el código se muestra tal como se escribió (sin ligaduras tipográficas y con interlineado propio de código).

## Impact

- **Backend:**
  - `StatsRepository` (conteo de pendientes).
  - Persistencia de `DateTime` (marcar UTC al leer, para que el JSON salga con `Z`).
  - `DueCardDto` + `CardService` / `StudyService` (flag de tarjeta nueva y vista previa de intervalos vía `Sm2Scheduler`).
- **Puente:** sin impacto. Sus DTOs usan `DateTimeOffset` y `DateOnly`, que el arreglo de fechas no toca. `CONTRATO-PUENTE.md` no se modifica.
- **Frontend:**
  - Una ruta de layout nueva bajo `ProtectedRoute`; las 16 páginas protegidas pierden su cabecera propia.
  - `ReviewPage`, `LibraryPage`, `CardsEditor`, `SubjectPage`, `StudyPage`/`SetupForm`, `RoundsPage`, `PlanPage`, `DashboardPage`, `ConfirmDialog` (10 usos).
  - Un helper de fechas único.
  - `index.css` (tokens y componentes).
  - 39 archivos con emojis.
- **Tests:** 14 archivos de test afirman textos con voseo y hay que actualizarlos; `lightModeTint.test.ts` y los tests de tema, si cambian valores.
- **Dependencias:** `lucide-react` (nueva).
- **Fuera de alcance** (van a `BACKLOG.md`): remoto/GitHub, las 8 vulnerabilidades altas de `npm audit` y `build-web.ps1`, que reporta OK aunque falle el build.
