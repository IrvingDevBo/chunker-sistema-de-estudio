# Proposal

## Why

El change `navegacion-por-materia` (archivado) convirtió el tablero en un hub de
materias, pero lo hizo con datos existentes: la tarjeta de cada materia no puede
mostrar cuántos repasos tiene pendientes, cuándo toca el próximo ni qué estudiaste
más recientemente, porque esos datos solo existen en global (`/stats`) o por
tarjeta (`NextReview`). Esta fundación los lleva a nivel materia — es, además,
prerrequisito de datos de la Fase 13 (plan de repaso por materia).

Al mismo tiempo, la cola de repaso hoy es "todo o nada": o mezclás las 50 materias
o repasás una sola. Con materias de dominios distintos (carpintería + 4 de
software), mezclar todas es ruido, no intercalado. Falta poder **elegir qué
materias intercalar** y **guardar esa elección** para reusarla.

## What Changes

- **Datos por materia en el hub (extienden `GET /subjects`).** El `SubjectDto`
  que ya consume el hub suma, por materia: repasos pendientes (cuántas tarjetas
  vencen hoy), próximo repaso (fecha de la próxima tarjeta por vencer), última
  actividad (fecha del último pomodoro) y una señal de urgencia de repaso
  (reutilizando la lógica de `SuggestionService`, colapsada por materia) que marca
  la materia sugerida para repasar — sin reemplazar la libertad de elegir.
- **Repaso filtrado por materia (opción secundaria).** `reviews/due` y
  `reviews/due-count` aceptan un parámetro opcional `subjects` (uno o varios ids).
  Sin parámetro, el comportamiento actual no cambia: cola global barajada, que
  sigue siendo la vía recomendada (interleaving, LHTL ficha 7). Con uno o varios
  ids, la cola se limita a esas materias **pero se sigue barajando entre ellas**.
- **Mezclas de materias guardadas (preset reutilizable).** Nueva capacidad de
  guardar un conjunto de materias con un nombre ("mis 4 de programación") para
  rearmar esa mezcla sin volver a seleccionarlas. El preset guarda **la elección**,
  no el progreso: continuar un repaso a medias ya lo cubre SM-2 (lo no repasado
  sigue vencido y reaparece).
- **Videos por materia.** `GET /videos` acepta un `subjectId` opcional para
  "Videos de esta materia"; sin él, sigue devolviendo todos.

No se descarta nada. **No se toca `CONTRATO-PUENTE.md`** (los hitos no se exponen
al Puente). La racha sigue **global** a propósito (LHTL ficha 13).

## Capabilities

### New Capabilities
- `subject-study-overview`: estado de estudio por materia que el hub muestra en la
  tarjeta de cada materia (repasos pendientes, próximo repaso, última actividad y
  la señal de urgencia/sugerencia de repaso). Dueña futura de todo agregado "por
  materia" que alimente el hub y la Fase 13.
- `scoped-review`: alcance de la cola de repaso — el default global barajado se
  preserva; se agrega el filtro por una o varias materias (siempre barajando entre
  ellas) y las mezclas de materias guardadas como preset.
- `subject-video-filter`: filtrar la biblioteca de videos por materia.

### Modified Capabilities
- Ninguna. Las conductas afectadas (cola de repaso, materias, videos) se
  construyeron antes de adoptar OpenSpec y no tienen spec previa bajo
  `openspec/specs/`; por eso entran como capacidades nuevas, no como deltas.

## Impact

- **API:**
  - `GET /subjects` y `GET /subjects/{id}`: el `SubjectDto` suma campos
    (`reviewsDue`, `nextReview`, `lastActivity`, `reviewUrgency`).
  - `GET /reviews/due` y `GET /reviews/due-count`: nuevo query opcional `subjects`.
  - `GET /videos`: nuevo query opcional `subjectId`.
  - Nuevos endpoints CRUD para las mezclas guardadas (p. ej. `/review-mixes`).
- **Código (backend):** `SubjectService`/`ISubjectRepository` (agregados por
  materia), `CardService`/`ICardRepository` (`ListDueAsync`/`CountDueAsync` con
  filtro de materias), `VideoService`/`IVideoRepository` (filtro por materia),
  `SuggestionService` (extraer la urgencia por materia reutilizable), nueva entidad
  `ReviewMix` + repositorio + migración EF.
- **Datos:** nueva tabla para `ReviewMix` (id, nombre, lista de `SubjectId`).
  Ninguna entidad existente cambia de forma.
- **Frontend:** fuera de alcance de este change (es backend + spec + TDD). El hub
  y las pantallas de materia consumirán estos datos en un change de UI posterior.
- **Verificación:** TDD por slice (tests en rojo desde los escenarios), más una
  verificación única API + navegador al final, contra la base de prueba aislada
  (nunca la real).
- **Riesgo a cuidar:** no romper el default barajado de `reviews/due` (sin
  parámetro = comportamiento idéntico al actual); el filtro por materias debe
  seguir barajando (no volverse práctica en bloque).
