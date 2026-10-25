# GLOSARIO — Chunker (español ↔ inglés)

Tabla de equivalencias de la refactorización `rename-codebase-to-english`. Es la semilla del futuro i18n bilingüe: la sección **A** lista lo que cambió de nombre en el código; la sección **B** lista lo que **NO** debe tocarse porque forma parte del contrato con el exterior (JSON del puente, valores guardados en BD, rutas, literales de Obsidian).

Regla general: el código y los identificadores van en inglés; la UI visible y la prosa de estos documentos siguen en español.

---

## A) Términos de dominio renombrados (código)

### A.1 Entidades y conceptos

| Español | Inglés | Nota de dominio |
|---|---|---|
| Materia | Subject | Agrupador de nivel superior; tiene un tipo (Estudio o Trabajo) |
| Tema | Topic | Unidad dentro de una materia; su `Difficulty` alimenta el hard-start |
| Nota | Note | Chunk atómico de conocimiento (título, cuerpo, metáfora) |
| Tarjeta | Card | Pregunta y respuesta para repaso espaciado; pertenece a una nota |
| Agenda de repaso | ReviewSchedule | Estado SM-2 de una tarjeta (intervalo, factor, próximo repaso) |
| Historial de repaso | ReviewLog | Registro de cada calificación de repaso |
| Pendiente | ActionItem | Tarea por hacer anclada a un tema; se resuelve con `ResolvedAt`. **Único nombre en la UI: "Pendientes"** (ya no se muestra "cabos sueltos") |
| Recordatorio | Reminder | Aviso a una hora fija; uno por tipo |
| Plan diario | DailyPlan | Plan de 1 a 3 ítems para el día siguiente; uno por fecha |
| Ítem de plan | PlanItem | Ítem de un plan diario, opcionalmente anclado a materia o tema |
| Ronda (de práctica) | PracticeRound | Simulacro de recuerdo activo sobre tarjetas; **nunca** califica SM-2 |
| Tema de la ronda | RoundTopic | Ancla de alcance (1 a 3 temas) de una ronda |
| Respuesta de ronda | RoundAnswer | Una tarjeta dentro de una ronda: mi respuesta, orden y marcas |
| Sesión pomodoro | PomodoroSession | Ciclo de foco, notas y pantalla apagada |
| Distracción | Distraction | Interrupción registrada durante una sesión |
| Bitácora | Journal | Registro diario libre de una sesión (campo `Journal`). **Nombre en la UI: "Registro"** ("Guardar en el registro", "Registro de sesiones"); `bitácora` queda solo en identificadores, la ruta y el export |
| Métricas | Metrics | Indicadores agregados de progreso |
| Puente | Bridge | Contrato de solo lectura con el proyecto planificador (ver `CONTRATO-PUENTE.md`) |
| Evidencia | Evidence | Datos del día que arma el puente (`EvidenceService`) |
| Velocidad de repaso | ReviewSpeed | Mediana de los huecos entre repasos (`ReviewSpeedService`) |
| Sugerencia | Suggestion | Recomendación de qué estudiar a continuación |
| Motivo de sugerencia | SuggestionReasons | Textos que explican una sugerencia, separados de la lógica |
| Dominio (tema dominado) | Mastery | Detector de tema dominado (`MasteryDetector`) |
| Ilusión de competencia | Illusion | Señal de tres calificaciones "fácil" seguidas (`IllusionDetector`) |
| Descanso (tabla Flowtime) | Break | Duración de descanso según el trabajo previo (`BreakCalculator`) |
| Sincronizador de calendario | CalendarSynchronizer | Reconcilia repasos que vencen con eventos de Google |
| Evento de calendario | CalendarEvent | Mapea 1:1 una tarjeta que vence con su evento en Google |
| Conexión Google | GoogleConnection | Conexión OAuth con Google |
| Almacén de estado Google | GoogleStateStore | Guarda el estado de Google protegido con Data Protection |
| Calificación | Grade | Nivel de recuerdo al repasar; los valores guardados siguen en español (sección B) |
| Intercalado | Interleave | Modo que mezcla temas o tarjetas (`InterleavePage`) |
| Bancos (de entrevista) | Banks | Colecciones de preguntas y respuestas de entrevista; reutilizan `Card` y la jerarquía |
| Metodología | Methodology | Página con las mecánicas de estudio y trabajo |
| Importar | Import | Reimportar notas desde Obsidian |
| Ajustes | Settings | Recordatorios y configuración |
| Biblioteca | Library | Lista de notas y tarjetas |
| Estudiar | Study | Pantalla del pomodoro |
| Planificar | Plan | Planner nocturno |
| Repaso (página) | Review | Página de repaso de tarjetas |
| Metáfora | Metaphor | Analogía asociada a un chunk o a una tarjeta |
| Pregunta (de tarjeta) | Question | Campo `Card.Question` |
| Respuesta (de tarjeta) | Answer | Campo `Card.Answer` |
| Porqué (componente) | WhyBox | Acordeón "?" que explica el fundamento de cada mecánica |
| Texto con código | TextWithCode | Render de bloques de código sin librería ni HTML |
| Nombres del contrato | ContractNames | Traducción explícita de enums de dominio a los textos del puente |

### A.2 Enums

| Español | Inglés | Nota de dominio |
|---|---|---|
| Tipo de materia (`TipoMateria`) | SubjectType { Study, Work } | Define el flujo: estudio o trabajo. Valores guardados en sección B |
| Modo de sesión (`ModoSesion`) | SessionMode { Timer, Stopwatch } | Temporizador o cronómetro |
| Tipo de recordatorio (`TipoRecordatorio`) | ReminderType { NightReview, DailySession } | Repaso nocturno o sesión diaria |
| Modo de ronda (`ModoRonda`) | RoundMode { ByTopic, Interleaved, Turbo } | Por tema, intercalada o turbo |
| Resultado de ronda (`ResultadoRonda`) | RoundResult { Correct, Missed } | Acierto o fallo en una tarjeta de la ronda |
| Tipo de sugerencia (`TipoSugerencia`) | SuggestionType { Review, HardTopic, ActionItem, UnusedEstimate } | Repaso, tema difícil, pendiente, estimación sin consumir |
| Urgencia de sugerencia (`UrgenciaSugerencia`) | SuggestionUrgency { Overdue, OnTime, Optional } | Vencida, a tiempo u opcional |
| Calificación (`Calificacion`) | Grade { Again, Hard, Good, Easy } | Equivale a `otraVez`, `dificil`, `bien`, `facil` (sección B) |

### A.3 Propiedades de entidades y DTOs

| Español | Inglés | Nota de dominio |
|---|---|---|
| Nombre | Name | Nombre de materia, tema, usuario o etiqueta |
| Descripción | Description | Descripción de una materia |
| Título | Title | Título de nota o de video |
| Material de referencia | IsReference | Marca de `Note`: la nota se exporta al vault como `source_kind: reference` (sin Q&A ni metáfora). Puente al vault |
| URL del curso | CourseUrl | Propiedad de `Subject`: viaja al vault como `course_url` (ver sección B). Puente al vault |
| Ubicación del video | VideoLocation | Propiedad de `VideoReference`: dónde está el archivo físico; viaja como `video_location` solo en el artefacto `transcript` (ver sección B), que la Fase 1 todavía no exporta. Puente al vault |
| Cuerpo | Body | Contenido de una nota |
| Dificultad | Difficulty | Dificultad de un tema o nota; alimenta el hard-start |
| Texto | Text | Texto de una distracción, plan o pendiente |
| Fecha | Date | Día natural (sin hora) de un plan, ronda o registro de reimportación |
| Hora | Time | Hora de un recordatorio |
| Activo | IsActive | Si un recordatorio está encendido |
| Intervalo | Interval | Días hasta el próximo repaso |
| Repeticiones | Repetitions | Repasos exitosos consecutivos (SM-2) |
| Próximo repaso | NextReview | Fecha del siguiente repaso |
| Último resultado | LastResult | Última calificación de la tarjeta |
| Resultado | Result | Resultado de una respuesta de ronda |
| Mi respuesta | MyAnswer | Respuesta escrita de memoria; null mientras la ronda está pendiente |
| Orden | Order | Posición de la tarjeta dentro de la ronda |
| Observación | Remark | Nota libre al marcar una tarjeta en una ronda |
| Pregunta con problema | QuestionFlagged | La pregunta de la tarjeta está mal |
| Metáfora con problema | MetaphorFlagged | La metáfora de la tarjeta está mal |
| Marcada en | FlaggedAt | Cuándo se marcó la tarjeta; deriva el reporte de tarjetas |
| Fase de foco (min) | FocusPhaseMin | Minutos **planeados** de foco |
| Fase de notas (min) | NotesPhaseMin | Minutos **planeados** de notas |
| Fase sin pantalla (min) | OffScreenPhaseMin | Minutos **planeados** de descanso sin pantalla |
| Foco real (seg) | ActualFocusSec | Segundos de foco realmente transcurridos |
| Notas reales (seg) | ActualNotesSec | Segundos de notas realmente transcurridos |
| Objetivo | Goal | Objetivo de una sesión de trabajo |
| Minutos estimados | EstimatedMin | Estimación de una sesión de trabajo |
| Logrado | Achieved | Si se cumplió el objetivo de trabajo |
| Bitácora (campo) | Journal | Texto del registro de una sesión (en la UI: "Registro") (hasta 8000 caracteres) |
| Tiempo estimado (min) | EstimatedTimeMin | Estimación de horas de un tema |
| Transcripción | Transcript | Transcripción de un video |
| Plataforma | Platform | Plataforma del video (YouTube, etc.) |
| Nombre de archivo | FileName | Archivo `.md` reimportado |
| Notas actualizadas | NotesUpdated | Contador de una reimportación |
| Tarjetas agregadas | CardsAdded | Contador de una reimportación |
| Tarjetas actualizadas | CardsUpdated | Contador de una reimportación |
| Conflictos | Conflicts | Contador de conflictos de una reimportación |
| Creado en sesión | CreatedInSession | Sesión donde nació un pendiente (solo traza) |
| Resuelto en | ResolvedAt | Momento en que se resolvió un pendiente |
| Fecha objetivo | TargetDate | Día en que vence la tarjeta en el calendario |
| Actualizado en | UpdatedAt | Última modificación |
| Aprobada en | ApprovedAt | Fecha de aprobación de la tarjeta; **nulo = en práctica** (fuera del repaso espaciado) |

### A.4 Páginas, componentes y hooks (frontend)

Solo cambian los nombres de componentes, hooks y carpetas. **Las rutas de React no cambian** (sección B).

| Español | Inglés | Nota de dominio |
|---|---|---|
| `EstudiarPage` | `StudyPage` | Pantalla del pomodoro; ruta `/estudiar` |
| `BibliotecaPage` | `LibraryPage` | Lista de notas; ruta `/biblioteca` |
| `PlanificarPage` | `PlanPage` | Planner nocturno; ruta `/planificar` |
| `RepasoPage` | `ReviewPage` | Repaso espaciado; ruta `/repaso-espaciado` (ex `/repaso`, renombrada por `separar-practica-y-repaso-espaciado`) |
| `IntercalarPage` | `InterleavePage` | Sesión intercalada; ruta `/intercalar` |
| `AjustesPage` | `SettingsPage` | Recordatorios y configuración; ruta `/ajustes` |
| `ImportarPage` | `ImportPage` | Importar desde Obsidian; ruta `/importar` |
| `BancosPage` | `BanksPage` | Bancos de entrevista; ruta `/bancos` |
| `MetodologiaPage` | `MethodologyPage` | Mecánicas de estudio; ruta `/metodologia` |
| `RondasPage` | `RoundsPage` | Rondas de práctica; carpeta `features/rounds` |
| `MetricasPage` | `MetricsPage` | Métricas; ruta `/metricas` |
| `PuentePage` | `BridgePage` | Vista del puente; carpeta `features/bridge` |
| `RecordatoriosWatcher` | `RemindersWatcher` | Banner de recordatorios montado en `ProtectedRoute` |
| `useRecordatoriosWatcher` | `useRemindersWatcher` | Hook que dispara el watcher de recordatorios |
| `<PorQue>` | `<WhyBox>` | Componente pedagógico reutilizable |
| `<Metafora>` | `<Metaphor>` | Analogía colapsada; se monta tras revelar la respuesta |
| `TextoConCodigo` | `TextWithCode` | Render de código en bloques |
| Carpeta `pendientes` | `actionItems` | Feature de cabos sueltos |
| Carpeta `rondas` | `rounds` | Feature de rondas |
| Carpeta `metricas` | `metrics` | Feature de métricas |
| Carpeta `metodologia` | `methodology` | Feature de metodología |
| Carpeta `bancos` | `banks` | Feature de bancos |
| Carpeta `importar` | `import` | Feature de importación |
| Carpeta `puente` | `bridge` | Feature del puente |
| Alternador de tema | `ThemeToggle` / `ThemeProvider` | Nuevo (change `tema-claro-oscuro-y-paleta`): `shared/theme`; botón en cada cabecera |
| Señal de enfoque | `FocusSignal` | Nuevo: `shared/focus`; cabecera teal estática solo mientras se recupera de memoria |
| Preset de color de materia | `SUBJECT_PRESETS` / `nearestPreset` | Nuevo: `shared/subjectColor`; 7 colores Okabe-Ito, mapeo en el render |
| Continuar (materia) | `pickContinueSubject` / `ContinueTarget` | Nuevo (change `ui-hub-jerarquia-y-cierre-guiado`): `subjects/lib/continueSubject.ts`; materia de `lastActivity` más reciente |
| Último tema | `LastTopicId` / `LastTopicName` | Nuevo: en `SubjectAggregate`/`SubjectDto`; tema del pomodoro que fija `LastActivity`; derivado, no persistido |
| Modal informativo (peek) | `SubjectPeekModal` | Nuevo: `subjects/components`; solo lectura, abre desde la tarjeta de materia |
| Importar a materia existente | `ImportIntoSubject` / `subjectId` | Nuevo: `CourseImportRequestDto.SubjectId` opcional; ignora el `materia:` del archivo |
| Etapas de cierre (nota) | `NoteStages` / `noteStages` | Nuevo: `notes/components` + `notes/utils/closure.ts`; estudiada · nota · tarjetas, nunca % |
| Conteo de cierre (tema) | `TopicClosureCount` / `topicClosureLabel` | Nuevo: "N notas · M sin cerrar" |
| Nueva nota (formulario) | `NewNoteForm` | Nuevo: alta de nota directo en un tema, colapsada |
| Lote de tarjetas (parser) | `parseCardLines` | Nuevo: `pregunta :: respuesta`, parte en el primer `::`, devuelve válidas e inválidas |
| Cierre guiado | (sin símbolo único) | Concepto: paso siguiente ofrecido tras pomodoro/ronda, nunca obligatorio. Vive en `StudyPage` y `RoundsPage` |
| Filtro por tema (repaso) | `topics` (query) / `topicIds` | Nuevo: `GET /reviews/due?topics=`; `RoundDto.TopicIds` derivado de `RoundTopic` |

### A.5 Controllers y servicios (backend)

| Español | Inglés | Nota de dominio |
|---|---|---|
| `PendientesController` | `ActionItemsController` | Endpoints de cabos sueltos |
| `BitacoraController` | `JournalController` | Bitácora de sesiones; la ruta sigue siendo `subjects/{id}/bitacora` |
| `MetricasController` | `MetricsController` | Ruta sigue siendo `api/metricas` |
| `RondasController` | `RoundsController` | Ruta sigue siendo `api/rondas` |
| `PuenteController` | `BridgeController` | Ruta sigue siendo `api/puente` (el planificador depende de ella) |
| `RondaService` | `RoundService` | Armado, retomado y cierre de rondas |
| `PendienteService` | `ActionItemService` | Lógica de cabos sueltos |
| `SugerenciaService` | `SuggestionService` | Reúne señales y ordena sugerencias |
| `SincronizadorCalendario` | `CalendarSynchronizer` | Sincronización con Google Calendar |
| `CalculadoraDescanso` | `BreakCalculator` | Función pura de descansos |
| `DominioDetector` | `MasteryDetector` | Función pura de dominio |
| `IlusionDetector` | `IllusionDetector` | Función pura de ilusión |
| `VelocidadRepasoService` | `ReviewSpeedService` | Función pura de velocidad de repaso |
| `EvidenciaService` | `EvidenceService` | Arma la evidencia del puente |
| `PromptEvaluacionRonda` | `RoundEvaluationPrompt` | Texto del prompt de evaluación (el texto en español es visible y no cambia) |
| `RondaMarkdownExporter` | `RoundMarkdownExporter` | Exporta rondas a markdown |
| `BitacoraMarkdownExporter` | `JournalMarkdownExporter` | Exporta bitácora a markdown |
| `MotivosSugerencia` | `SuggestionReasons` | Textos de sugerencias |
| `NombresContrato` | `ContractNames` | Traduce tipos de sugerencia y urgencia a los textos del puente |
| `ConexionGoogle` | `GoogleConnection` | OAuth con Google |
| `AlmacenEstadoGoogle` | `GoogleStateStore` | Estado de Google protegido |
| `IProveedorCalendario` | `ICalendarProvider` | Puerto del calendario |
| `IConexionGoogle` | `IGoogleConnection` | Puerto de la conexión Google |
| `IMetricasRepository` | `IMetricsRepository` | Repositorio de métricas |
| `IRondaRepository` | `IRoundRepository` | Repositorio de rondas |
| `IBitacoraRepository` | `IJournalRepository` | Repositorio de bitácora |
| `IPuenteRepository` | `IBridgeRepository` | Repositorio del puente |
| `Sm2Scheduler.Aplicar` / `Parsear` / `ACadena` / `CrearInicial` | `Apply` / `Parse` / `Serialize` / `CreateInitial` | Métodos del algoritmo SM-2 |

### A.6 Las dos fases del estudio (change `separar-practica-y-repaso-espaciado`)

El estudio tiene **dos fases** con nombres propios; ningún nombre visible usa un término que designe a la otra.

| Término (UI/dominio) | Qué es | Nota |
|---|---|---|
| Practicar y mejorar tarjetas | Fase de **adquisición**: se responden y mejoran las tarjetas (ex "rondas"). **No** toca el calendario de repaso | Se puede machacar a diario sin consecuencias; `RoundService` nunca califica SM-2 |
| Repaso espaciado | Fase de **retención**: vuelven las tarjetas **ya aprobadas** cuando el algoritmo (SM-2) lo calcula (ex "repaso") | Solo trae tarjetas aprobadas; el sistema elige cuáles tocan |
| En práctica | Estado de una tarjeta con `ApprovedAt` **nulo**: se practica pero **no** entra al repaso espaciado ni a sus conteos | Toda tarjeta nueva nace así |
| Aprobada | Estado de una tarjeta con `ApprovedAt` **con fecha**: ya es material de retención | Se aprueba por tema (acción manual); al aprobar, las tarjetas sin historial se resiembran desde la fecha de aprobación |

**Backfill de despliegue:** la migración `AprobacionDeTarjetaConBackfill` sella como **aprobadas** todas las tarjetas que existían antes del change (ancladas a su `CreatedAt`), para que el repaso no se vacíe al desplegar. Lo que no estaba listo se devuelve a la práctica por tema.

### A.7 Puente al vault (change `add-vault-export`)

Chunker deposita, de forma unidireccional y a mano, el conocimiento verificado en la carpeta de entrada del Second Brain. El contrato completo vive en `CONTRATO-SECOND-BRAIN.md`.

| Término (UI/dominio) | Inglés (código) | Nota de dominio |
|---|---|---|
| Exportación al vault | VaultExport | Fila que recuerda el último envío de una nota (hash de exportación, nombre de archivo, fecha). Es lo que hace la exportación idempotente |
| Estado de exportación | VaultStatus | Lo que ve el usuario por nota: nunca exportada, al día o con cambios. Valores en la sección B |
| Puerto/escritor del vault | IVaultWriter / FileSystemVaultWriter | Escritura atómica (`.tmp` → `.md`) en la carpeta de entrada; el vault nunca ve un `.md` a medias |
| Exportador de fuente | VaultSourceWriter | Genera el markdown puro del artefacto `type: source` (función estática, sin E/S) |

---

## B) Términos congelados en el wire (quedan en español a propósito, NO renombrar)

Estos valores forman parte de un contrato externo o de datos ya guardados. Cambiarlos rompe el puente con el planificador, los datos existentes o el plugin de Obsidian. Para el futuro i18n: **no traducir estos literales**; si hace falta mostrarlos en otro idioma, hacerlo en la capa de presentación.

| Categoría | Valores congelados | Dónde vive | Por qué queda en español |
|---|---|---|---|
| Claves JSON del puente | `bloques`, `bloquesLogrados`, `descartable`, `evidencia`, `fecha`, `generadoEn`, `items`, `materia`, `materiaId`, `minutosEstimados`, `minutosFocoReal`, `minutosNotasReal`, `minutosTotales`, `motivo`, `muestras`, `objetivo`, `origen`, `pendientesAbiertos`, `pendientesResueltos`, `pomodorosAbandonados`, `pomodorosCompletados`, `porCalificacion`, `porMateria`, `rondasCerradas`, `segundosPorTarjeta`, `sugerencias`, `tarjetasRepasadas`, `tecnica`, `tema`, `temaId`, `tipo`, `tipoMateria`, `titulo`, `urgencia`, `velocidadRepaso`, `version` | `[JsonPropertyName]` en `DTOs/Bridge/BridgeDtos.cs`; `CONTRATO-PUENTE.md` | Contrato compartido con el proyecto planificador. Cada propiedad C# lleva su clave en español |
| Textos de tipo de sugerencia | `repaso`, `temaDificil`, `pendiente`, `estimadoSinConsumir` | `ContractNames` (`Domain/Entities/Suggestion.cs`) | Vocabulario del puente; se traduce en un solo punto |
| Textos de urgencia de sugerencia | `vencido`, `aTiempo`, `opcional` | `ContractNames` | Vocabulario del puente. **Congelados.** Nombre en la UI de `vencido`: "Repaso atrasado" (sugerencia de repaso) o "atrasado" (las demás); la UI no muestra la palabra "vencido" |
| Calificación guardada | `otraVez`, `dificil`, `bien`, `facil` | `Grade` ↔ `ReviewLog.Grade` (texto en BD) | Datos existentes; `Grade.Again` se guarda como `otraVez`, etc. |
| Tipo de materia guardado | `Estudio`, `Trabajo` | `SubjectType` con `HasConversion<string>` | Datos existentes |
| Modo de sesión guardado | `Temporizador`, `Cronometro` | `SessionMode` con `HasConversion<string>` | Datos existentes |
| Tipo de recordatorio guardado | `RepasoNocturno`, `SesionDiaria` | `ReminderType` con `HasConversion<string>` | Datos existentes |
| Preferencia de tema | `localStorage['chunker-theme']`, `data-theme` = `light`/`dark` | `theme.ts` + script anti-flash de `index.html` | Clave y valores duplicados en el script inline; cambiar uno obliga a cambiar el otro |
| Modo de ronda guardado | `PorTema`, `Intercalada`, `Turbo`, `Seleccion` | `RoundMode` con `HasConversion<string>` | Datos existentes. `Seleccion` (A1a/A2g): ronda de tarjetas elegidas a dedo o repetida |
| Resultado de ronda guardado | `Saque`, `Falle` | `RoundResult` | Datos existentes |
| Rutas de API | `api/puente`, `api/rondas`, `api/metricas`, `api/plans`, `api/reminders`, `api/import`, `api/card-updates`, `api/google`, `api/stats`, `api/pomodoros`, `subjects/{id}/bitacora`, `study/hard-start`, `study/tarjetas-reportadas` | `[Route]` y `[Http*]` de cada controller | Contrato con el frontend y el planificador. Los controllers renombrados conservan su ruta |
| Rutas de React | `/estudiar`, `/biblioteca`, `/planificar`, `/intercalar`, `/ajustes`, `/importar`, `/bancos`, `/metodologia`, `/metricas`, `/practicar`, `/repaso-espaciado`, `/puente` | `App.tsx` y los `<Link>` | Ya están en la URL que el usuario conoce; cambiarlas rompe marcadores. **Excepción:** `separar-practica-y-repaso-espaciado` renombró a propósito `/rondas`→`/practicar` y `/repaso`→`/repaso-espaciado` (BREAKING aceptado: un renombrado a medias dejaría el nombre viejo asomando) |
| Nombres físicos de BD | Tablas `RespuestasRonda`, `PlanDiarios`, `Subjects`; columnas `Nombre`, `Descripcion`, `MetaforaConProblema`, `PreguntaConProblema`, `MarcadaEn`, `Observacion` | `ChunkerDbContext` (`.ToTable` y `.HasColumnName`, fijados en la fase B) | Esquema físico congelado; las migraciones futuras siguen usando estos nombres |
| Frontmatter de Obsidian | `id`, `titulo`, `materia`, `tema`, `tags`, `fecha`, `tecnica` | `NoteMarkdownExporter` y `MarkdownParser` | Contrato con el vault de Obsidian |
| Literales markdown de exportación | `recuerdo-activo`, `## Conecta con`, `## Referencia de video`, `#flashcards`, `**Metáfora:**`, `Pregunta :: Respuesta ^marker` | Exportadores markdown | Contrato con el plugin Spaced Repetition y con Obsidian |
| Metadatos del importador "Actualizar preguntas" | `^<marcador>`, `^nueva-de <marcador>`, separadores `---` / `===` | `CardUpdateParser`; `FORMATO-ACTUALIZAR-PREGUNTAS.md` | Formato de Bancos + ancla del lazo con la IA; el `<marcador>` son los 8 hex del Id de la tarjeta (`Card.Marker`). La palabra clave `nueva-de` es parte del formato que la IA produce |
| Prompt de evaluación de rondas | Texto en español (visible para el evaluador externo) | `RoundEvaluationPrompt` | Es prosa visible al usuario; solo cambia el nombre de la clase |
| Artefacto del puente al vault | `type: source`, `origin: chunker`, `origin_id` (`chunker-<guid>`), `lang: und`, `status: undistilled`, `source_kind` = `recalled-chunk` / `reference`, `course_url`, `video_location`; sufijos de archivo `(source)` / `(reference)`; secciones `## Content`, `## Metaphor`, `## Q&A`, `## References` | `VaultSourceWriter` y el contrato `CONTRATO-SECOND-BRAIN.md` | Contrato compartido con el Second Brain; las claves y los valores no se traducen |
| Resultado de exportación (API) | `Escrito`, `SinCambios` | Respuesta de `POST /api/notes/{id}/vault-export` (`VaultExportResultDto`) | Valores que consume el frontend |
| Estado de exportación (API) | `NuncaExportada`, `AlDia`, `ConCambios` | `vaultStatus` de `GET /api/topics/{id}/notes` (`VaultStatus`) | Valores que consume el frontend; en otros endpoints el campo viene `null` |
| Ruta del puente al vault | `api/notes/{id}/vault-export` | `[HttpPost]` de `NotesController` | Contrato con el frontend |
