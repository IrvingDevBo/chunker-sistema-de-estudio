# 📌 BACKLOG.md — Chunker

> **Para qué sirve:** ideas candidatas y huecos conocidos para próximos PRDs. Tipo 📸 Snapshot (se edita: se agregan ideas nuevas, se borran las que se implementan o se descartan — ver `INVENTARIO-DOCUMENTOS.md`).
>
> Los ítems **"ya cubierto / no volver a proponer"** y **"dejó fuera a propósito"** NO viven aquí: son guardrails para el chat que genera PRDs nuevos y se quedan en `ESTADO-DEL-SISTEMA.md` §13, junto al resto del contexto de esa fase.
>
> **Orden de prioridad (ordenado 2026-10-15):** los Candidatos se agrupan en tiers. Primero lo que **desbloquea o protege** al resto; luego las **features de alto valor ya desbloqueadas**; luego **pulido** de producto/UX; al final lo **bloqueado o de largo plazo**. Dentro de cada tier el orden es orientativo. Los *Huecos conocidos* son notas pasivas de deuda/limitaciones, no entran en la carrera de prioridad (salvo donde se indique).

---

## Candidatos

### Prioridad 1 — Fundaciones (desbloquean o protegen al resto)

- **Datos por materia para el hub (backend — spec + TDD).** Pendientes abiertos al redactar el change `navegacion-por-materia` (tablero como hub de materias/proyectos). Aquel change hizo la UI con datos existentes; estos cinco necesitan backend nuevo y van en un change aparte. *Por qué va ahora:* `navegacion-por-materia` ya está archivado (desbloqueado), y "próximo repaso / repasos pendientes por materia" es el dato que la Fase 13 necesita para su timeline → es prerrequisito de datos de esa fase.
  - **Repasos pendientes por materia** y **próximo repaso por materia**: hoy solo existen en global (`/stats`) o por tarjeta (`NextReview`). Para mostrarlos en la tarjeta del hub hace falta agregarlos por materia.
  - **Filtro de materia en la cola de repaso** (`reviews/due`, `reviews/due-count`): habilita "Repasar esta materia" en la pantalla de detalle. Hoy la cola mezcla todo a propósito (no quitar esa, que es el intercalado — LHTL ficha 7).
  - **Orden de tarjetas por última actividad**: necesita la fecha del último pomodoro por materia, para que lo que estás estudiando quede arriba y lo olvidado baje.
  - **Videos por materia**: `GET /videos` es global; falta filtrar por materia para "Videos de esta materia".
  - **Sugerencia de "qué materia repasar después"**: hoy esa lógica solo existe en el Puente, en global. Llevarla a nivel materia toca el algoritmo de sugerencias.
  - *Descartado a propósito:* racha por materia. La racha queda **global** (recompensa del hábito, "don't break the chain" — LHTL ficha 13); las estadísticas por materia son solo informativas.

### Prioridad 2 — Features de alto valor (ya desbloqueadas)

- **Fase 13 — Plan de repaso/trabajo por materia (timeline + envío a calendario)** — *NUEVO (explore 2026-10-15).* Una capa de **planificación** por materia/proyecto, encima de lo existente, que **no toca SM-2 ni la bitácora**. Por cada materia/proyecto: un **timeline** con fechas **sugeridas**; el usuario **confirma** las que puede hacer (opcional, no obligatorio); lo confirmado se **envía a Google Calendar** reutilizando la Fase 9; avisa (sin bloquear) si dos compromisos chocan. Decisiones ya tomadas en explore: (1) **fechas sugeridas híbridas** — material nuevo: andamiaje inicial anclado a los primeros pasos reales de SM-2 (1, 6 días…), NO a la escalera popular +1/+3/+7; material con historial: las fechas son las de SM-2. (2) **Sin email** (el evento de Calendar ya notifica). (3) **Choques solo dentro de Chunker** (se mantiene la vía única de la Fase 9: no se lee el calendario real). Para **proyectos/trabajo** no hay sugerencia por metodología (no existe repetición espaciada para ejecutar): el usuario elige los días. *Depende de:* "próximo repaso por materia" (Prioridad 1). *Toca Fase 9:* generalizar `ICalendarProvider.CreateEventAsync` (hoy es card-specific) + tabla hermana `EventoHitoCalendario`. *Fuera de alcance:* exponer los hitos al Puente (tocaría `CONTRATO-PUENTE.md` → negociación). *Riesgo a resolver en propose:* overlap con el planificador externo (CONTRATO-PUENTE §5) — enrutar por la misma `SyncAsync`/mismo toggle `envioNocturno`. Pendiente de `/opsx propose`.

- **Carga en bloque de un curso estudiado offline + backdating del repaso** — *NUEVO (explore 2026-10-15).* Subir en UN archivo (generado por IA) una jerarquía completa Materia → Tema → Notas → Tarjetas que **no existe todavía** en la app, y **sembrar el calendario SM-2 desde una fecha de estudio** (no desde la subida), para el caso "estudié de viaje sin el sistema y lo cargo al volver". Formato acordado en `FORMATO-CARGA-IA.md`. *Por qué es nuevo:* la importación actual (`/import/markdown`) es **round-trip** — exige que la nota ya exista (la reconoce por GUID) y no crea jerarquía; y toda tarjeta nueva entra "hoy" (`Sm2Scheduler.CreateInitial` = `DateTime.UtcNow`), sin forma de retrodatar. *Matiz LHTL:* el backdating siembra la fecha del **primer repaso** (fecha-estudio + primer intervalo), NO fabrica historial de aciertos ni vuelca todo como vencido (anti-ilusión: el primer recuerdo sigue siendo real). *Dependencias:* menos que la Fase 13 — no necesita "datos por materia"; solo la base de prueba aislada (P1) para verificar. *Sinergia:* comparte el concepto "fecha de inicio del curso" con la Fase 13; si se hace antes, el timeline de la Fase 13 muestra de una las fechas retrodatadas. *Orden dentro de P2:* por tener menos prerrequisitos, puede ir ANTES que la Fase 13 (decisión del usuario). Pendiente de `/opsx propose`.

- **Puente ronda → repaso** (Fase 11): llevar a `/repaso` precargadas las tarjetas falladas en una ronda. Se discutió y se pospuso a propósito — primero conviene ver si el panel de reportadas ya genera suficiente tracción. Candidato natural de la próxima fase.

### Prioridad 3 — Pulido de producto / UX

- **Sistema de color pensado para estudiar (roles, no decoración).** Hoy la paleta es un morado por defecto: el acento se usa en ~38 lugares, el color de la materia es solo un punto de 14px, y materias, proyectos y estados comparten lenguaje visual. Pendiente: (1) definir roles de color (acción principal = morado solo en "Empezar"; identidad de la materia = filete o tinte suave; proyecto = tono propio, p. ej. teal; estados con significado fijo: ámbar pendiente, rojo vencido/destructivo, verde hecho, azul información); (2) evaluar 2–3 paletas candidatas con mockups antes de elegir (p. ej. una "calma" de azules y verdes apagados sobre fondo grisáceo cálido, una "enfoque" monocromática con un único acento cálido para empezar, y una de contraste alto); (3) decidir si el usuario puede elegir paleta (preset) o si la app trae una sola. Restricciones: el modo "sin pantalla" (descanso visual) se mantiene oscuro a propósito (LHTL, ficha 1: modo foco ↔ modo difuso); todo par de texto debe pasar WCAG AA; y el color elegido por el usuario para una materia no puede romper el contraste (usar tinte transparente). Requiere explore + propose (decisión de producto y de diseño).
- **Renombrar "bitácora"** (Fase 12) por una palabra más cotidiana. Transversal (UI, campo `Journal`, fase `cierre`, rutas `/subjects/{id}/bitacora`, docs) — no se hace suelto.
- **App bilingüe (i18n) con botón de idioma** — semilla: `GLOSARIO.md` ya tiene la tabla español↔inglés de los términos de dominio renombrados.
- **Exportar `Card.Metaphor` a Obsidian** sin romper el contrato `Pregunta :: Respuesta ^marker` del plugin Spaced Repetition (decisión pendiente desde la Fase 7). Hoy la metáfora vive solo en la app (y la reimportación la conserva).
- **Deuda cosmética: identificadores locales en español** — hacer oportunistamente (no amerita una fase dedicada).

### Prioridad 4 — Bloqueado o largo plazo

- **Fase 5.5 — FSRS + vista de grafo**: entrenar FSRS con `ReviewLog` real y agregar vista de grafo de `NoteLink`. Bloqueada hasta autorizar librerías (D-29/D-30) y acumular semanas de `ReviewLog`.
- **Búsqueda en transcripciones** (SQLite FTS5) — del PRD original, aún fuera.
- **Heatmap de actividad** — del PRD original, aún fuera.
- **"Materias que evito"** — del PRD original, aún fuera.
- **Sincronización automática del vault** (plugin Local REST API de Obsidian) — del PRD original, aún fuera.
- **Palacio de memoria** — del PRD original, aún fuera.

## Huecos conocidos

- No hay UI para **borrar/renombrar temas** (solo crear y fijar dificultad). *(Hueco funcional real; candidato a pulido cuando toque.)*
- **Re-importar la evaluación de Claude** de una ronda (parsear su feedback de vuelta) — quedó fuera de la Fase 6 a propósito.
- **Candidatos anotados al cerrar la Fase 9:** empujar los `Pendiente` de trabajo a Google Tasks; registrar en el calendario las sesiones YA hechas (bitácora); barrer eventos huérfanos en Google si se borró la tarjeta entre sincronizaciones (el evento lleva el `cardId` en sus propiedades extendidas justo para eso).
- **Candidatos anotados al cerrar la Fase 8 (revisitados en la Fase 12):** vista "diario del día" cruzando bitácoras de todos los proyectos/materias (se descartó a propósito en la Fase 12 para no mezclar Estudio y Trabajo — sigue siendo candidato); recordatorio del techo diario (~4 h de foco sumando estudio + trabajo); extender la apertura con objetivo también al modo Estudio.
- `Note.Difficulty` se captura pero **no se usa** en ninguna selección (a diferencia de `Topic.Difficulty`). *Lección del bug #11: al reutilizar un campo, verificar que algo lo escriba y algo lo lea.*
- **Tema dominado con vencidas sale "opcional" (urgencia de materia).** `ReviewUrgencyCalculator` devuelve `opcional` para un tema dominado antes de mirar atraso (`ReviewUrgencyCalculator.cs:66-67`). Con el colapso que considera todos los temas (spec `subject-study-overview`), una materia con todos sus temas dominados sale `opcional` aunque tenga tarjetas vencidas, y el hub la puede ver como saltable. Decisión tomada: no cambiar el código (el criterio está en el contrato del Puente). Opción futura: mostrar "N vencidas" junto a `opcional` en el hub; cambiar el calculador requiere negociar `CONTRATO-PUENTE.md`.
- **Costo del colapso por materia en el hub:** `CargarDatosPorMateriaAsync` trae todas las tarjetas (no solo las vencidas) en cada `GetAll`/`GetById`, así que escala con el total de tarjetas. Aceptable para una base personal; si el hub se nota lento, medir y optimizar con una consulta que traiga solo los temas con tarjetas.
- **Limitación del criterio de urgencia por grupo:** un grupo (tema) usa el umbral del intervalo MAYOR, así que una tarjeta de intervalo chico atrasada puede quedar tapada por otra de intervalo grande (spec `subject-study-overview`, escenario "Tarjeta de intervalo chico atrasada…"). Documentada como limitación conocida; no se corrige sin negociar `CONTRATO-PUENTE.md`.
- `ImportLog.Conflicts` siempre 0 (detección de conflictos bilaterales = futuro).
- Los datos no están scoped por usuario (si alguna vez fuera multi-usuario, es un cambio de modelo). Confirmado al verificar la Fase 10: ninguna entidad tiene `UserId`, así que cualquier cuenta autenticada ve los mismos datos. Es coherente con "local-first, un solo usuario", pero conviene tenerlo presente antes de exponer el puerto fuera de la máquina.
- **Candidatos anotados al cerrar la Fase 10:** `ReviewLog` está VACÍO (0 filas) porque la Fase 5.4 llegó después de los repasos existentes → `velocidadRepaso` seguirá en `"respaldo"` hasta acumular 20 repasos nuevos; `ActualFocusSec`/`ActualNotesSec` son NULL en las sesiones anteriores a la Fase 7 (se usa el respaldo a los minutos planeados, igual que en `/metricas`).
