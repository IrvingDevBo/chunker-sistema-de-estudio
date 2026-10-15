# Tasks

> TDD por slice: el test va en ROJO antes del código (salvo caracterización de
> comportamiento existente, que nace en verde). La verificación API + navegador es
> ÚNICA al final (grupo 6), contra la base de prueba aislada — nunca la real.

## 1. Urgencia de repaso reutilizable (base para el hub)

- [x] 1.1 Caracterización (VERDE): test que fija la urgencia POR TEMA que hoy
  produce `SuggestionService` para un set conocido (vencida / OnTime / dominada /
  con ilusión), para blindar el refactor. Verificar que pasa contra el código
  actual sin tocarlo.
- [x] 1.2 (ROJO) Test de una pieza de urgencia reutilizable que, dadas tarjetas
  vencidas + temas dominados + señal de ilusión, devuelve la urgencia; cubre el
  umbral proporcional (`FraccionAtrasoUrgente`, piso 1 día). Falla porque la pieza
  no existe aún.
- [x] 1.3 (VERDE) Extraer el cálculo de urgencia de `SuggestionService` a esa pieza
  y hacer que `SuggestionService` la consuma por tema. Verificar que 1.1 y 1.2
  pasan y los tests existentes del Puente siguen verdes.

## 2. Datos por materia en `GET /subjects`

- [x] 2.1 (ROJO) Test de repositorio: `ISubjectRepository` devuelve por materia
  `reviewsDue`, `nextReview` (min) y `lastActivity` (max `StartedAt`, incluye
  sesiones sin `CompletedAt`), con los casos nulos (sin tarjetas / sin pomodoros).
  Falla porque el repositorio no existe.
- [x] 2.2 (VERDE) Crear `ISubjectRepository` + implementación con la consulta de
  agregados (GROUP BY en SQL, al estilo `StatsRepository`) y registrarla en DI.
  Verificar que 2.1 pasa.
- [x] 2.3 (ROJO) Test de servicio: `SubjectService.GetAllAsync`/`GetByIdAsync`
  devuelven el `SubjectDto` con `reviewsDue`, `nextReview`, `lastActivity` y
  `reviewUrgency` (usando la pieza del grupo 1), colapsada por materia. Falla porque
  el DTO aún no trae esos campos.
- [x] 2.4 (VERDE) Extender `SubjectDto` + mapeos y componer los agregados + urgencia
  en `SubjectService`. Verificar que 2.3 pasa y que el contrato de creación/edición
  de materia no cambió (los DTO de entrada siguen igual).
- [x] 2.5 (ROJO→VERDE) Test de endpoint (`GET /api/subjects`): la respuesta incluye
  los campos nuevos para una materia con y sin actividad. Implementar hasta verde
  (no requiere cambiar el controller salvo que el DTO lo arrastre).

## 3. Filtro de materias en la cola y el conteo de repaso

- [x] 3.1 Caracterización (VERDE): test de que `reviews/due` y `reviews/due-count`
  SIN parámetro devuelven exactamente el comportamiento actual (todas las vencidas,
  barajadas). Blinda el default antes de tocar.
- [x] 3.2 (ROJO) Test de repositorio/servicio: con `subjectIds` = {A, B}, la cola
  devuelve solo vencidas de A y B y el conteo solo cuenta esas; una materia del
  filtro sin vencidas no rompe. Falla porque no existe el parámetro.
- [x] 3.3 (VERDE) Agregar `subjectIds` opcional a `ListDueAsync`/`CountDueAsync`
  (`WHERE Topic.SubjectId IN (...)`), preservando el barajado dentro del subconjunto.
  Null/vacío = camino actual. Verificar que 3.1 y 3.2 pasan.
- [x] 3.4 (ROJO→VERDE) Test de endpoint: `GET /api/reviews/due?subjects=A,B` y
  `due-count?subjects=A,B` parsean la lista y filtran; sin query, idéntico a hoy.
  Exponer el query param en `CardsController` hasta verde.

## 4. Mezclas de materias guardadas (preset)

- [x] 4.1 (VERDE) Crear entidad `ReviewMix` + puente `ReviewMixSubject` (FK a
  `Subject`), configurar el `DbContext` y generar la migración EF. Verificar que la
  migración aplica sobre la base de prueba y crea las tablas (aditivo, no toca
  existentes).
- [x] 4.2 (ROJO) Test de servicio: crear una mezcla con nombre + materias, listarla
  (devuelve nombre y materias), borrarla (deja de listarse y NO borra materias ni
  tarjetas). Falla porque el servicio no existe.
- [x] 4.3 (VERDE) Implementar el servicio + repositorio de mezclas (crear / listar /
  borrar) y registrarlos en DI. Verificar que 4.2 pasa.
- [x] 4.4 (ROJO→VERDE) Test de endpoints `/api/review-mixes` (POST crea 201, GET
  lista, DELETE 204 y borra). Implementar `ReviewMixesController` hasta verde.
- [x] 4.5 (ROJO→VERDE) Test de integración: usar una mezcla guardada como filtro de
  `reviews/due` da la misma cola que pasar esos `subjects` a mano. Verificar verde.

## 5. Videos por materia

- [x] 5.1 (ROJO) Test: `GET /api/videos?subjectId=X` devuelve solo videos asociados
  a notas de la materia X (vía nota→tema→materia); sin query, todos; materia sin
  videos → lista vacía. Falla porque no existe el filtro.
- [x] 5.2 (VERDE) Agregar el filtro por materia en el servicio/repositorio de videos
  y exponer `subjectId` opcional en `VideosController`. Verificar que 5.1 pasa.

## 6. Verificación final (única, integración)

- [x] 6.1 Correr toda la suite de tests del backend en verde (`dotnet test`).
- [x] 6.2 Verificación API + navegador contra la base de prueba AISLADA (puerto
  5226). CERRADA POR API (la parte de navegador queda pendiente del change de UI
  posterior: ninguna vista muestra aún estos campos): `GET /subjects` trae los campos nuevos con datos reales; `reviews/due` con
  y sin `subjects`; crear/usar/borrar una mezcla; `videos?subjectId`. Limpiar los
  datos de prueba (`[TEST]`, `*@test.local`) al cerrar.

## Workflow follow-up

- Sugerir el/los commit(s) por grupo (cadencia por defecto) y detenerse en cada
  parada para revisión de Irving; no commitear automáticamente.
- Archivar el change tras la revisión y el tutor; verificar el resultado archivado.
