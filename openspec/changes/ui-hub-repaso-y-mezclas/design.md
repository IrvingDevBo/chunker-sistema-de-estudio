# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante:

- El hub (`DashboardPage.tsx`, ruta `/`) pinta cada materia con `ListaSubjects`:
  color, nombre (link a `/materia/:id`), descripción, 🍅 pomodoros, resumen de
  métricas y botones (Empezar, 📊, Eliminar). NO muestra datos de repaso, aunque
  `GET /subjects` ya trae `reviewsDue`, `nextReview`, `lastActivity`,
  `reviewUrgency`.
- La cola global barajada vive en `/repaso` (`ReviewPage`, `getDue()` sin filtro).
  Hoy el hub entra directo a `/repaso` desde un botón secundario.
- `reviews/due` acepta `?subjects=a,b` (barajado preservado) y existe
  `/api/review-mixes` (CRUD mínimo). `videos?subjectId` también existe.
- La página de la materia (`SubjectPage.tsx`) tiene DOS botones deshabilitados
  con título "pendiente de backend": "🔁 Repasar esta materia" y "🎬 Videos". El
  backend que esperaban ya está.
- Restricciones D7 (change archivado): cola global barajada primaria; mezclas
  como atajo secundario con el porqué; urgencia como sugerencia, no obligación;
  "opcional" sin ocultar; sin porcentajes ni contadores de "terminado".

## Goals / Non-Goals

**Goals:**
- Mostrar el estado de repaso por materia en el hub y ordenar por urgencia.
- Dar un lugar visible para "Repasar todo" (primario) y las mezclas (secundario).
- Habilitar la vista de videos de la materia en su página.

**Non-Goals:**
- No se toca el backend (solo se consume lo existente).
- No se toca `/planificar` (planner nocturno) ni el Puente / `CONTRATO-PUENTE.md`.
- No hay botón de exportar.
- No se cambia la mecánica de la sesión de repaso (`/repaso` sigue igual).

## Decisions

### D1 — El dato de repaso se suma a la tarjeta existente, no se rediseña la tarjeta
Se agregan dos líneas ("N para repasar hoy", "próximo: <fecha>") al
`subject-card` actual, conservando color, descripción, pomodoros, métricas y
botones. *Por qué:* la decisión con Irving fue SUMAR, no reemplazar; mantiene
familiaridad y evita discutir qué sacar. *Fecha concreta* (no "mañana/ayer")
porque Irving lo pidió explícito y evita ambigüedad de zona horaria.

### D2 — La urgencia ordena, no decora
`reviewUrgency` se usa solo como clave de orden (vencido > aTiempo > opcional).
No se pinta badge ni color de alarma. *Por qué:* D7 — la urgencia es sugerencia,
no obligación; un badge rojo la convertiría en presión. "Opcional" no oculta la
materia: sigue en la lista, solo baja en el orden.

### D3 — Página de lanzamiento de repaso en `/mezclas`, con "Repasar todo" arriba
El botón de repaso del hub deja de ir directo a `/repaso` y va a una página nueva
(`/mezclas`). Ahí "Repasar todo" es la acción primaria y dominante (lanza
`/repaso` global); las mezclas van debajo, subordinadas. *Por qué:* da un hogar a
las mezclas (preferencia de Irving por una pantalla propia) SIN demover la cola
global — D7 exige que la barajada global siga siendo la vía recomendada.
*Alternativa descartada:* sección de mezclas dentro del hub — inflaba el hub y
mezclaba "ver materias" con "lanzar repaso".

### D4 — La sesión de repaso filtrada reusa `/repaso` con el filtro de materias
Lanzar una mezcla inicia `/repaso` pasando las materias de la mezcla (el backend
ya baraja dentro del subconjunto). *Por qué:* una sola pantalla de sesión; la
mezcla es solo "qué materias entran a la cola", no otra mecánica.

### D5 — El porqué vive en el flujo de CREAR mezcla
La línea "agrupá materias relacionadas; mezclar dominios ajenos es ruido, no
intercalado" aparece al crear una mezcla, no como cartel permanente. *Por qué:*
es donde la decisión ocurre; un cartel fijo sería ruido visual.

### D6 — La pestaña de videos habilita el botón ya existente de la página de materia
Se habilita la vista de videos de `SubjectPage` (hoy deshabilitada) consumiendo
`videos?subjectId`. *Por qué:* el acceso ya está diseñado y ubicado donde el
usuario estudia esa materia; solo faltaba el backend, que ya está.

### D7 — "Repasar esta materia" se habilita en este change
Se habilita el botón hoy deshabilitado "🔁 Repasar esta materia" de `SubjectPage`:
lanza `/repaso` filtrado a esa materia (`reviews/due?subjects=<id>`, caso de
mezcla de una sola materia). *Por qué:* el backend ya lo soporta y dejar videos
habilitado pero repaso-por-materia no sería incoherente en la misma página.
Irving pidió incluirlo. *Relación con `/mezclas`:* es el mismo repaso filtrado,
pero accesible en contexto desde la materia, sin pasar por la página de mezclas.

## Risks / Trade-offs

- **Cambiar a dónde lleva el botón de repaso del hub** (de `/repaso` directo a
  `/mezclas`) altera un flujo que el usuario ya tiene en la mano → se mitiga
  dejando "Repasar todo" como lo primero y más grande de la página nueva: un
  toque más, pero la vía recomendada sigue a la vista.
- **Orden por urgencia dependiente del dato del backend** → si `reviewUrgency`
  llega nulo/ausente, la materia debe ordenarse de forma estable (al final o
  como aTiempo), no romper la lista.
