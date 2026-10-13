# Tasks

> Refactor SOLO-rename. Regla transversal a TODA tarea: tras completarla, la
> solución compila y **las 11 pruebas de caracterización siguen en VERDE**. Un
> test rojo = el rename rompió algo → **parar y avisar a Irving**, no "ajustar
> el test". Commit por tarea (salvo que Irving pida agrupar). Las fronteras
> congeladas (contrato del puente, frontmatter Obsidian, valores enum wire/BD,
> nombres físicos de BD, rutas de React) NO se renombran a nivel de
> string/valor.

## 1. Fase A — Funciones puras + sus tests (backend aislado, sin tocar el wire)

- [x] 1.1 Renombrar `Calificacion` (tipo backend) → `Grade` con miembros `otraVez→Again, dificil→Hard, bien→Good, facil→Easy`, actualizando TODAS sus referencias en backend; la conversión a string/BD sigue emitiendo `otraVez/dificil/bien/facil`. Verificar: build OK + `Sm2SchedulerTests` verde.
- [x] 1.2 `Sm2Scheduler`: métodos `CrearInicial→CreateInitial, Aplicar→Apply, ACadena→Serialize, Parsear→Parse` + call-sites. Verificar: `Sm2SchedulerTests` verde.
- [x] 1.3 `CalculadoraDescanso→BreakCalculator` (`DescansoMin→BreakMin, DescansoMinDesdeSegundos→BreakMinFromSeconds`) + archivo + `CalculadoraDescansoTests→BreakCalculatorTests` + call-sites. Verificar: test verde.
- [x] 1.4 `DominioDetector→MasteryDetector` (`EsTemaDominado→IsTopicMastered, EstaAtascada→IsStuck`) + archivo + test + call-sites. Verificar: `MasteryDetectorTests` verde.
- [x] 1.5 `IlusionDetector→IllusionDetector` (`EsIlusion→IsIllusion`) + archivo + test + call-sites. Verificar: test verde.
- [x] 1.6 `MotivosSugerencia→SuggestionReasons` (`Repaso→Review, RepasoDominado→MasteredReview, TemaDificil→HardTopic, Pendiente→ActionItem, EstimadoSinConsumir→UnusedEstimate`) + archivo + call-sites. Verificar: build OK + suite completa verde (no tiene test propio).
- [x] 1.7 `MarkdownParser`: props de `ParsedCard`/`ParsedNote` a inglés (`Pregunta→Question, Respuesta→Answer, Titulo→Title`...) + call-sites en `ImportService`. Verificar: `MarkdownParserTests` verde.
- [x] 1.8 `NoteMarkdownExporter`: helpers/locales a inglés (`EscaparYaml, AplanarRespuesta, Sanear`...); **frontmatter y literales markdown CONGELADOS** (`id/titulo/materia/tema/tags/fecha/tecnica`, `recuerdo-activo`, `## Conecta con`, `## Referencia de video`, `#flashcards`, `**Metáfora:**`). Verificar: `NoteMarkdownExporterTests` verde (salida byte-idéntica).
- [x] 1.9 `BitacoraMarkdownExporter→JournalMarkdownExporter` + archivo + `BitacoraMarkdownExporterTests→JournalMarkdownExporterTests` + call-sites; literales de salida congelados. Verificar: test verde.
- [x] 1.10 `RondaMarkdownExporter→RoundMarkdownExporter` + archivo + test + call-sites; literales congelados. Verificar: test verde.
- [x] 1.11 `PromptEvaluacionRonda→RoundEvaluationPrompt` + archivo + test + call-sites; texto del prompt (español, visible) congelado. Verificar: `PromptEvaluacionRondaTests→RoundEvaluationPromptTests` verde.
- [x] 1.12 `VelocidadRepasoService→ReviewSpeedService` (`Calcular→Calculate, CalcularAsync→CalculateAsync`) + archivo + test + call-sites; `VelocidadRepasoDto` queda para Fase D. Verificar: `VelocidadRepasoTests→ReviewSpeedTests` verde.
- [x] 1.13 `EvidenciaService→EvidenceService` (solo nombre de clase + miembros internos; las DTOs del puente que arma quedan para Fase D con wire congelado) + archivo + `EvidenciaServiceRangoTests→EvidenceServiceRangeTests` + call-sites. Verificar: test verde.
- [x] 1.14 Verificación de fase A: `dotnet test` → **11 pruebas verdes** y build de toda la solución OK.

## 2. Fase B — Entidades, enums y mapeo físico (backend; wire estable)

- [x] 2.1 Agregar pins Fluent en `ChunkerDbContext` ANTES de renombrar: `.ToTable("<nombre actual>")` por cada `DbSet` y `.HasColumnName("<nombre actual>")` por cada propiedad que se renombrará, de modo que el esquema físico no dependa de los nombres C#. Verificar: `dotnet ef migrations add VerifyPins` produce migración **vacía**; descartarla.
- [x] 2.2 Renombrar enums de dominio restantes + miembros, manteniendo `HasConversion<string>` con los textos actuales: `TipoMateria→SubjectType{Study,Work}`, `ModoSesion→SessionMode{Timer,Stopwatch}`, `TipoRecordatorio→ReminderType{NightReview,DailySession}`, `ModoRonda→RoundMode{ByTopic,Interleaved,Turbo}`, `ResultadoRonda→RoundResult{Correct,Missed}`, `TipoSugerencia→SuggestionType{Review,HardTopic,ActionItem,UnusedEstimate}`, `UrgenciaSugerencia→SuggestionUrgency{Overdue,OnTime,Optional}` + call-sites. Verificar: build OK + 11 tests verdes.
- [x] 2.3 Renombrar propiedades de entidades a inglés (`Nombre→Name, Descripcion→Description, Titulo→Title, Cuerpo→Body, Metafora→Metaphor, Dificultad→Difficulty, Pregunta→Question, Respuesta→Answer, Texto→Text, Fecha→Date, Hora→Time, Activo→IsActive, Intervalo→Interval, Repeticiones→Repetitions, ProximoRepaso→NextReview, UltimoResultado→LastResult, Resultado→Result, MiRespuesta→MyAnswer, Orden→Order, Observacion→Remark, PreguntaConProblema→QuestionFlagged, MetaforaConProblema→MetaphorFlagged, Bitacora→Journal, FaseFocoMin→FocusPhaseMin, FaseNotasMin→NotesPhaseMin, FaseSinPantallaMin→OffScreenPhaseMin, FocoRealSeg→ActualFocusSec, NotasRealSeg→ActualNotesSec, Objetivo→Goal, EstimadoMin→EstimatedMin, Logrado→Achieved, Transcripcion→Transcript, Plataforma→Platform, ArchivoNombre→FileName, NotasActualizadas→NotesUpdated, TarjetasAgregadas→CardsAdded, TarjetasActualizadas→CardsUpdated, Conflictos→Conflicts, TiempoEstimadoMin→EstimatedTimeMin, CreadoEnSesion(Id)→CreatedInSession(Id), ResueltoAt→ResolvedAt, MarcadaEn→FlaggedAt, FechaObjetivo→TargetDate, ActualizadoAt→UpdatedAt`) + sus `.HasColumnName(...)` de 2.1 + TODAS las referencias internas (repos, servicios, mapeos lado-entidad, exporters). Verificar: build OK + 11 tests verdes.
- [x] 2.4 Renombrar tipos de entidad en español + sus `DbSet` (con `.ToTable` de 2.1): `PlanDiario→DailyPlan, Recordatorio→Reminder, Pendiente→ActionItem, EventoCalendario→CalendarEvent, RondaPractica→PracticeRound, RondaTema→RoundTopic, RespuestaRonda→RoundAnswer` + navegaciones + referencias internas. Verificar: build OK + 11 tests verdes.
- [x] 2.5 Verificación de fase B (cero migración): `dotnet ef migrations add VerifyNoChange` debe producir una migración **VACÍA** (sin `RenameColumn/RenameTable/DropColumn`); descartarla. Luego `dotnet test` → 11 verdes. Si la migración no es vacía, un pin falta → corregir antes de cerrar la fase.

## 3. Fase C — Interfaces, servicios y repositorios (backend; sin tocar el wire)

- [x] 3.1 Renombrar interfaces no-espejo: `IConexionGoogle→IGoogleConnection, IProveedorCalendario→ICalendarProvider, IMetricasRepository→IMetricsRepository, IRondaRepository→IRoundRepository, IBitacoraRepository→IJournalRepository, IPuenteRepository→IBridgeRepository` + archivos + implementaciones + registros DI. Verificar: build OK + 11 tests verdes.
- [x] 3.2 Renombrar clases de servicio en español: `SincronizadorCalendario→CalendarSynchronizer, SugerenciaService→SuggestionService, PendienteService→ActionItemService, MetricasService→MetricsService, RondaService→RoundService` + interfaces de servicio espejo (`IPendienteService→IActionItemService`, `IRondaService→IRoundService`...) + archivos + DI + call-sites. Verificar: build OK + 11 tests verdes.
- [x] 3.3 Renombrar clases de infraestructura/repos: `MetricasRepository→MetricsRepository, RondaRepository→RoundRepository, BitacoraRepository→JournalRepository, PuenteRepository→BridgeRepository, AlmacenEstadoGoogle→GoogleStateStore, ConexionGoogle→GoogleConnection` + archivos + DI. Verificar: build OK + 11 tests verdes.
- [x] 3.4 `NombresContrato→ContractNames` (clase helper del puente): renombrar clase/método pero los **strings devueltos siguen congelados** (`repaso, temaDificil, aTiempo, vencido, derivado, respaldo`...). Verificar: build OK + 11 tests verdes.

## 4. Fase D — DTOs API ↔ frontend, rebanada VERTICAL por feature

> Cada tarea renombra una feature de punta a punta: DTO (tipo + props), mapeo,
> controller (clase y, si aplica, ruta), servicio/tipos/componentes del frontend
> y la carpeta de la feature. El wire JSON queda en inglés. **Las rutas de React
> y las fronteras congeladas no se tocan.** Criterio de "listo" por tarea: build
> OK + 11 tests verdes.

- [x] 4.1 **auth**: `AuthController`/DTOs + `authService.ts`/`types.ts` (`Nombre→name` del usuario, etc.). Verificar: login/registro funcionan.
- [x] 4.2 **subjects**: `SubjectsController`/DTOs (`Nombre→Name, Descripcion→Description, Tipo→Type, TipoMateria`) + `subjectsService.ts`/`types.ts`/`DashboardPage`/`useSubjects`. Verificar: alta/edición de materia.
- [x] 4.3 **topics**: `TopicsController`/DTOs (`Nombre, Dificultad, TiempoEstimadoMin`) + `topicsService.ts`/`types.ts`. Verificar: alta/edición de tema.
- [x] 4.4 **notes**: `NotesController`/DTOs (`Titulo, Cuerpo, Metafora, Dificultad`) + `notesService.ts`/`types.ts`/`NoteDetail`/`BibliotecaPage→LibraryPage`. Verificar: biblioteca y detalle de nota.
- [x] 4.5 **cards**: `CardsController`/DTOs (`Pregunta, Respuesta, Intervalo, Repeticiones, ProximoRepaso, UltimoResultado, Metafora`; `Calificacion→Grade` tipo TS pero valores `otraVez/dificil/bien/facil` congelados) + `cardsService.ts`/`types.ts`/`CardsEditor`/`RepasoPage→ReviewPage`. Verificar: repaso SM-2 de punta a punta.
- [x] 4.6 **study (intercalar)**: `StudyController`/DTOs + `studyService.ts`/`types.ts`/`IntercalarPage→InterleavePage`. Verificar: sesión intercalada.
- [x] 4.7 **plans**: `PlansController`/DTOs (`Fecha, Texto`, `PlanDiario→DailyPlan`) + `plansService.ts`/`types.ts`/`PlanificarPage→PlanPage`. Verificar: planner nocturno.
- [x] 4.8 **pomodoro + journal**: `PomodorosController`/`BitacoraController→JournalController`/DTOs (`FaseFocoMin`..., `Bitacora→Journal`, `Objetivo→Goal`, `Logrado→Achieved`, `ModoSesion`) + `pomodoroService.ts`/`bitacoraService.ts→journalService.ts`/`EstudiarPage→StudyPage`/fases. Verificar: pomodoro completo (foco/notas/cierre).
- [x] 4.9 **reminders**: `RemindersController`/DTOs (`Tipo, Hora, Activo`, `TipoRecordatorio`) + `remindersService.ts`/`types.ts`/`AjustesPage→SettingsPage`/`RecordatoriosWatcher→RemindersWatcher`. Verificar: recordatorios y toast.
- [x] 4.10 **actionItems (pendientes)**: `PendientesController→ActionItemsController`/DTOs (`Texto, ResueltoAt→ResolvedAt`, `Pendiente→ActionItem`) + carpeta `pendientes→actionItems` + `pendientesService→actionItemsService`/`types.ts`/`PendientesTarea→ActionItemTask`. Verificar: cabos sueltos abren/resuelven.
- [x] 4.11 **rounds (rondas)**: `RondasController→RoundsController`/DTOs (`MiRespuesta→MyAnswer, Orden→Order, Observacion→Remark, PreguntaConProblema, MetaforaConProblema, MarcadaEn`, `ModoRonda/ResultadoRonda`) + carpeta `rondas→rounds` + `rondasService→roundsService`/`types.ts`/`RondasPage→RoundsPage`. Verificar: armar/retomar/cerrar ronda.
- [x] 4.12 **metrics (metricas)**: `MetricasController→MetricsController`/DTOs + carpeta `metricas→metrics` + `metricasService→metricsService`/`types.ts`/`MetricasPage→MetricsPage`. Verificar: página de métricas.
- [x] 4.13 **stats**: `StatsController`/DTOs + `statsService.ts`. Verificar: contadores/rachas.
- [x] 4.14 **videos**: `VideosController`/DTOs (`Titulo, Url, Plataforma, Transcripcion`) + `videosService.ts`/`types.ts`/`VideoLinker`/`VideosPage`. Verificar: enlazar/ver video.
- [x] 4.15 **import (importar)**: `ImportController`/DTOs (`ArchivoNombre, NotasActualizadas, TarjetasAgregadas`...) + carpeta `importar→import` + `importService.ts`/`ImportarPage→ImportPage`. Verificar: import round-trip desde Obsidian (frontmatter congelado).
- [x] 4.16 **banks (bancos)**: carpeta `bancos→banks` + `bancosService→banksService`/`types.ts`/`BancosPage→BanksPage`. Verificar: página de bancos.
- [x] 4.17 **methodology + system + shared**: carpeta `metodologia→methodology`/`MetodologiaPage→MethodologyPage`; `systemService`/`useServerStatus`/`ServerStatusIndicator`; componentes compartidos `Metafora→Metaphor`, `PorQue→WhyBox`, `TextoConCodigo→TextWithCode`. Verificar: navegación y estado del servidor.
- [x] 4.18 **google**: `GoogleController`/DTOs + `googleService.ts`/`types.ts`. Verificar: conexión Google (OAuth) responde.
- [x] 4.19 **bridge (puente) — frontera congelada**: `PuenteController→BridgeController` **manteniendo la `[Route]` del planificador**; DTOs de `DTOs/Puente/→DTOs/Bridge/` con clases/namespace en inglés pero **cada propiedad con `[JsonPropertyName("<camelCase actual>")]`**; carpeta frontend `puente→bridge`/`PuentePage→BridgePage`. Verificar: el JSON del endpoint del puente sale **byte-idéntico** al actual (comparar antes/después).
- [x] 4.20 Verificación de fase D (ejecutando, una sola vez al final): levantar API + frontend y recorrer en el navegador las features tocadas; `dotnet test` → 11 verdes; confirmar que el contrato del puente y el export/import Obsidian siguen idénticos.

## 5. Fase E — Documentación + glosario

- [x] 5.1 Actualizar el **contenido** de los `.md` de la raíz (`ARQUITECTURA, CONCEPTOS, ESTADO-DEL-SISTEMA, COMANDOS, README, INVENTARIO-DOCUMENTOS`, etc.) con los identificadores nuevos en inglés; **no renombrar los archivos**; la prosa sigue en español, solo cambian los nombres citados. Verificar: `grep` de los nombres viejos (`Pendiente`, `RondaPractica`, `CalculadoraDescanso`, `Bitacora`...) no devuelve menciones de código en los `.md` (salvo dentro del propio `GLOSARIO.md`).
- [x] 5.2 El **tutor** genera `GLOSARIO.md` en la raíz: tabla español ↔ inglés de todos los términos de dominio renombrados (`Materia=Subject, Tema=Topic, Nota=Note, Tarjeta=Card, Pendiente=ActionItem, Ronda=Round, Bitacora=Journal, Dominio=Mastery`...). Verificar: cada término renombrado en este change aparece en la tabla.

## Workflow follow-up

- Tras aprobar e integrar todas las fases, archivar el change (`/opsx:archive`).
- Verificar el resultado archivado.
