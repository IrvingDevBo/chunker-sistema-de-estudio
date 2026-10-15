# 📌 BACKLOG.md — Chunker

> **Para qué sirve:** ideas candidatas y huecos conocidos para próximos PRDs. Tipo 📸 Snapshot (se edita: se agregan ideas nuevas, se borran las que se implementan o se descartan — ver `INVENTARIO-DOCUMENTOS.md`).
>
> Los ítems **"ya cubierto / no volver a proponer"** y **"dejó fuera a propósito"** NO viven aquí: son guardrails para el chat que genera PRDs nuevos y se quedan en `ESTADO-DEL-SISTEMA.md` §13, junto al resto del contexto de esa fase.

---

## Candidatos

- **Fase 5.5 — FSRS + vista de grafo**: entrenar FSRS con `ReviewLog` real y agregar vista de grafo de `NoteLink`. Bloqueada hasta autorizar librerías (D-29/D-30) y acumular semanas de `ReviewLog`.
- **Búsqueda en transcripciones** (SQLite FTS5) — del PRD original, aún fuera.
- **Heatmap de actividad** — del PRD original, aún fuera.
- **"Materias que evito"** — del PRD original, aún fuera.
- **Sincronización automática del vault** (plugin Local REST API de Obsidian) — del PRD original, aún fuera.
- **Palacio de memoria** — del PRD original, aún fuera.
- **Exportar `Card.Metaphor` a Obsidian** sin romper el contrato `Pregunta :: Respuesta ^marker` del plugin Spaced Repetition (decisión pendiente desde la Fase 7). Hoy la metáfora vive solo en la app (y la reimportación la conserva).
- **Puente ronda → repaso** (Fase 11): llevar a `/repaso` precargadas las tarjetas falladas en una ronda. Se discutió y se pospuso a propósito — primero conviene ver si el panel de reportadas ya genera suficiente tracción. Candidato natural de la próxima fase.
- **Renombrar "bitácora"** (Fase 12) por una palabra más cotidiana. Transversal (UI, campo `Journal`, fase `cierre`, rutas `/subjects/{id}/bitacora`, docs) — no se hace suelto.
- **Deuda cosmética: identificadores locales en español** — hacer oportunistamente (no amerita una fase dedicada).
- **App bilingüe (i18n) con botón de idioma** — semilla: `GLOSARIO.md` ya tiene la tabla español↔inglés de los términos de dominio renombrados.
- **Sistema de color pensado para estudiar (roles, no decoración).** Hoy la paleta es un morado por defecto: el acento se usa en ~38 lugares, el color de la materia es solo un punto de 14px, y materias, proyectos y estados comparten lenguaje visual. Pendiente: (1) definir roles de color (acción principal = morado solo en "Empezar"; identidad de la materia = filete o tinte suave; proyecto = tono propio, p. ej. teal; estados con significado fijo: ámbar pendiente, rojo vencido/destructivo, verde hecho, azul información); (2) evaluar 2–3 paletas candidatas con mockups antes de elegir (p. ej. una "calma" de azules y verdes apagados sobre fondo grisáceo cálido, una "enfoque" monocromática con un único acento cálido para empezar, y una de contraste alto); (3) decidir si el usuario puede elegir paleta (preset) o si la app trae una sola. Restricciones: el modo "sin pantalla" (descanso visual) se mantiene oscuro a propósito (LHTL, ficha 1: modo foco ↔ modo difuso); todo par de texto debe pasar WCAG AA; y el color elegido por el usuario para una materia no puede romper el contraste (usar tinte transparente). Requiere explore + propose (decisión de producto y de diseño).

### Datos por materia para el hub (backend — spec + TDD)
> Pendientes abiertos al redactar el change `navegacion-por-materia` (tablero como hub de materias/proyectos). El change hace la UI con datos existentes; estos cinco necesitan backend nuevo y van en un change aparte, después de cerrar el de navegación.
- **Repasos pendientes por materia** y **próximo repaso por materia**: hoy solo existen en global (`/stats`) o por tarjeta (`NextReview`). Para mostrarlos en la tarjeta del hub hace falta agregarlos por materia.
- **Filtro de materia en la cola de repaso** (`reviews/due`, `reviews/due-count`): habilita "Repasar esta materia" en la pantalla de detalle. Hoy la cola mezcla todo a propósito (no quitar esa, que es el intercalado — LHTL ficha 7).
- **Orden de tarjetas por última actividad**: necesita la fecha del último pomodoro por materia, para que lo que estás estudiando quede arriba y lo olvidado baje.
- **Videos por materia**: `GET /videos` es global; falta filtrar por materia para "Videos de esta materia".
- **Sugerencia de "qué materia repasar después"**: hoy esa lógica solo existe en el Puente, en global. Llevarla a nivel materia toca el algoritmo de sugerencias.
- *Descartado a propósito:* racha por materia. La racha queda **global** (recompensa del hábito, "don't break the chain" — LHTL ficha 13); las estadísticas por materia son solo informativas.

## Huecos conocidos

- No hay UI para **borrar/renombrar temas** (solo crear y fijar dificultad).
- **Re-importar la evaluación de Claude** de una ronda (parsear su feedback de vuelta) — quedó fuera de la Fase 6 a propósito.
- **Candidatos anotados al cerrar la Fase 9:** empujar los `Pendiente` de trabajo a Google Tasks; registrar en el calendario las sesiones YA hechas (bitácora); barrer eventos huérfanos en Google si se borró la tarjeta entre sincronizaciones (el evento lleva el `cardId` en sus propiedades extendidas justo para eso).
- **Candidatos anotados al cerrar la Fase 8 (revisitados en la Fase 12):** vista "diario del día" cruzando bitácoras de todos los proyectos/materias (se descartó a propósito en la Fase 12 para no mezclar Estudio y Trabajo — sigue siendo candidato); recordatorio del techo diario (~4 h de foco sumando estudio + trabajo); extender la apertura con objetivo también al modo Estudio.
- `Note.Difficulty` se captura pero **no se usa** en ninguna selección (a diferencia de `Topic.Difficulty`). *Lección del bug #11: al reutilizar un campo, verificar que algo lo escriba y algo lo lea.*
- `ImportLog.Conflicts` siempre 0 (detección de conflictos bilaterales = futuro).
- Los datos no están scoped por usuario (si alguna vez fuera multi-usuario, es un cambio de modelo). Confirmado al verificar la Fase 10: ninguna entidad tiene `UserId`, así que cualquier cuenta autenticada ve los mismos datos. Es coherente con "local-first, un solo usuario", pero conviene tenerlo presente antes de exponer el puerto fuera de la máquina.
- **Candidatos anotados al cerrar la Fase 10:** `ReviewLog` está VACÍO (0 filas) porque la Fase 5.4 llegó después de los repasos existentes → `velocidadRepaso` seguirá en `"respaldo"` hasta acumular 20 repasos nuevos; `ActualFocusSec`/`ActualNotesSec` son NULL en las sesiones anteriores a la Fase 7 (se usa el respaldo a los minutos planeados, igual que en `/metricas`).
- **infra:** separar base de prueba de la real para verificaciones (`appsettings.Test` o connection string aparte / base descartable); hoy :5299 usa la base real.
