# Proposal

## Why

El hub de estudio trata todo con el mismo peso visual: hoy los números de las
estadísticas (racha, pomodoros) son el texto más grande y en negrita de la
pantalla (`--text-lg bold`), por encima de la acción principal "Empezar"
(`--text-base`). Eso contradice *Learning How to Learn* (ficha 14: nada de
métricas de producto) y, en términos de UI, invierte la jerarquía: el ojo cae en
los contadores antes que en lo que hay que hacer. Además, los pasos que **cierran
el ciclo** —convertir la nota en tarjetas tras estudiar; ir a repaso tras una
ronda— no están guiados: dependen de que el usuario los recuerde, con solo una
señal pasiva. Sin ese cierre, la práctica de recuperación (el pago del método) no
ocurre. Y hay puertas redundantes para "empezar a estudiar" con etiquetas casi
iguales que rompen el rastro de información. Este change reordena el hub para que
**estudiar domine**, para que la app siempre responda **"¿qué sigue?"**, y para
que el detalle de una materia se pueda mirar sin salir del hub.

## What Changes

- **Jerarquía del hub por tamaño:** la acción de estudio pasa a dominar (grande,
  lugar #1); las estadísticas bajan a una línea fina y apagada (`--muted`); el
  formulario "Nueva materia" se colapsa a un botón "+ Nueva materia" que expande.
- **Tarjeta de materia calma:** queda lo mínimo (nombre + filete/tinte de color,
  acción "Empezar", y un estado QUIETO —chip "⚠ N sin tarjetas" solo si hay
  pendiente, y "🔁 N para repasar hoy" si hay). "Eliminar" sale del card (acción
  destructiva). El cuerpo del card abre un modal informativo; el botón "Empezar"
  frena la propagación.
- **Modal informativo de materia (peek):** solo lectura, cierra al tocar afuera,
  **NO** reemplaza la pantalla `/materia/:id` (que conserva accesos y creación).
  Resalta lo de **retomar** (próximo repaso/vencidos, notas sin tarjeta, última
  vez + último tema), muestra el desglose por tema como conteo, y lo informativo
  (pomodoros, bloques, videos) calmo. Una sola puerta: "Entrar a la materia →".
- **Puerta canónica "Continuar":** el CTA genérico del hub se reconvierte en
  "▶ Continuar: [última materia]" (usando la última actividad); si no hay nada,
  cae a "Empezá a estudiar — elegí una materia". Resuelve las puertas duplicadas.
- **Cierre guiado de estudio:** al terminar un pomodoro, acción principal en teal
  "✍️ Crear las tarjetas de esta nota" (sin forzar: siguen "otro pomodoro" /
  "terminar").
- **Cierre guiado de ronda:** en el cierre de ronda, una secuencia corta visible
  que termina en "Calificá en repaso" (destacado), porque la ronda no escribe en
  SM-2 por sí sola.
- **Vista nota-protagonista:** vista enfocada donde el texto de la nota domina y
  se crean/ven sus tarjetas; incluye un pipeline de cierre por nota ("estudiada ·
  nota · tarjetas pendientes", etapas, no barra de progreso).
- **Pegar lote de tarjetas** (`pregunta :: respuesta`) en una nota existente
  (flujo pegar → **revisar** → guardar) y **"+ Nueva nota"** directo en la
  materia, para quien estudió offline.
- **Backend:** `subject-study-overview` expone además el **último tema** estudiado
  por materia (la última fecha ya se exponía como `LastActivity`).

## Capabilities

### New Capabilities
- `guided-closure`: el paso de cierre guiado al final de cada flujo de estudio
  —tras un pomodoro, ofrecer crear las tarjetas de la nota; tras una ronda,
  llevar a calificar en repaso— de forma prominente pero no obligatoria, para que
  la práctica de recuperación efectivamente ocurra.
- `note-card-authoring`: la autoría de tarjetas con la nota como protagonista
  —ver la nota completa, crear tarjetas una a una o pegando un lote, ver el estado
  de cierre de la nota, y crear notas nuevas en una materia sin pasar por un
  pomodoro.

### Modified Capabilities
- `subject-study-ui`: la jerarquía visual del hub (estudiar domina, métricas
  calmas, "Nueva materia" colapsada), la tarjeta de materia calma con su estado
  quieto, el modal informativo de materia, y la puerta canónica "Continuar".
- `subject-study-overview`: además de la última actividad (fecha) ya expuesta, la
  materia expone el **último tema** en el que se estudió, para "dónde lo dejé".

## Impact

- **Frontend (la mayor parte):** `DashboardPage` (jerarquía, tarjeta calma, modal,
  "Continuar", "+ Nueva materia" colapsado), `SubjectPage` (conteo por tema,
  "Eliminar"), `StudyPage` (cierre guiado), `RoundsPage` (secuencia de cierre),
  `LibraryPage`/`NoteDetail`/`CardsEditor` (vista protagonista, pegar lote, nueva
  nota), tipos `Subject` (exponer `lastActivity` y el último tema). CSS
  `index.css` (tamaños/jerarquía, estilos del modal, pipeline, estados quietos),
  respetando el sistema de color ya existente (acento teal racionado, estados,
  `--accent-fill`, colores calmos para lo informativo).
- **Backend (acotado):** `subject-study-overview` agrega "último tema por materia"
  al agregado de materia (`SubjectAggregate` → `SubjectDto`), mismo patrón que
  `LastActivity`. Reusa endpoints existentes para todo lo demás: `/subjects`
  (incluye `lastActivity`), notas sin tarjeta, métricas por tema, `cards/lote`,
  `POST /notes`, export markdown de nota, importación en bloque.
- **Sin cambios** en el contrato del puente ni en la base de datos (ningún campo
  nuevo persistido: el último tema se deriva por consulta, como la última
  actividad).
