# Proposal

## Why

El backend ya expone por materia el estado de repaso (`reviewsDue`,
`nextReview`, `reviewUrgency`), el filtro de la cola por materias y el CRUD de
mezclas, pero la UI del hub no muestra nada de eso: la tarjeta de materia sigue
sin decir cuántos repasos tocan ni cuándo, y no hay forma visual de usar mezclas.
Este change hace visible esa señal y abre el uso de mezclas, respetando que la
app ORIENTA sin obligar (diseño D7 del change archivado).

## What Changes

- **Tarjeta de materia (hub):** se suma "N para repasar hoy" (`reviewsDue`) y
  "próximo: <fecha exacta>" (`nextReview`, formato fecha, nunca "mañana/ayer").
  El nombre lleva prefijo "Materia:". Se mantiene lo actual (color, descripción,
  pomodoros, métricas, botones). Sin porcentajes ni contadores de "terminado".
- **Orden del hub por urgencia:** `reviewUrgency` ORDENA la lista (más urgentes
  arriba). NO es badge ni alerta de color. "Opcional" no oculta la materia.
- **Página de lanzamiento de repaso (nueva, ruta `/mezclas`):** el botón de
  repaso del hub lleva ahí. Arriba, como acción PRIMARIA, "Repasar todo" (cola
  global barajada, equivale al `/repaso` actual). Debajo, como atajo SECUNDARIO,
  las mezclas guardadas, que lanzan la cola filtrada a esas materias. La sesión
  de repaso en sí sigue en `/repaso`.
- **Gestión de mezclas:** crear/listar/borrar en esa página, vía
  `/api/review-mixes`. Al crear, una línea del porqué: agrupar materias
  RELACIONADAS; mezclar dominios ajenos es ruido, no intercalado (LHTL ficha 7).
- **Pestaña "Videos de esta materia":** en la página de la materia
  (`/materia/:id`), usando `videos?subjectId`.
- **"Repasar esta materia":** se habilita el botón hoy deshabilitado de la
  página de la materia; inicia el repaso acotado a esa sola materia
  (`reviews/due?subjects=<id>`).

## Capabilities

### New Capabilities
- `subject-study-ui`: la UI de estudio por materia — cómo el hub presenta el
  estado de repaso de cada materia y su orden, cómo se lanza el repaso (cola
  global barajada primaria + mezclas como atajo) y cómo la página de la materia
  muestra sus videos.

### Modified Capabilities
<!-- Ninguna: scoped-review, subject-study-overview y subject-video-filter son
     contratos de backend/datos que no cambian; esta UI solo los consume. -->

## Impact

- **Frontend (se toca):**
  - `frontend/src/features/subjects/pages/DashboardPage.tsx` — tarjeta de materia
    (datos de repaso) y orden por urgencia.
  - Nueva página de lanzamiento de repaso + ruta en `frontend/src/App.tsx`
    (`/mezclas`); el botón de repaso del hub apunta ahí.
  - Nuevo servicio/consumo de `/api/review-mixes` en el feature de repaso.
  - `frontend/src/features/subjects/pages/SubjectPage.tsx` — pestaña de videos
    (consume `videos?subjectId`) y botón "Repasar esta materia" habilitado
    (lanza `/repaso` filtrado a esa materia).
- **Backend:** NO se toca (solo se consumen endpoints existentes).
- **Fuera de alcance:** `/planificar` (planner nocturno), el Puente /
  `CONTRATO-PUENTE.md`, y cualquier botón de exportar.
