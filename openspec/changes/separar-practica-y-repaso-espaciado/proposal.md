# Proposal

## Why

Hoy Chunker tiene dos pantallas que muestran las mismas tarjetas —`/rondas` y
`/repaso`— sin que ninguna explique para qué sirve cada una. En el explore del
2026-10-16 quedó claro que esa ambigüedad es el problema central: ni los nombres
ni los textos dicen que son **dos fases distintas del aprendizaje**, y la propia
app empuja a calificar en el repaso inmediatamente después de cerrar una ronda,
que es justo cuando la memoria está fresca y la calificación miente.

Peor: una tarjeta recién creada nace agendada para HOY
(`Sm2Scheduler.CreateInitial` pone `NextReview = UtcNow`), así que entra al reloj
de **retención** el mismo día en que se creó, sin haber sido aprendida todavía.
Eso es sobre-espaciar material nuevo, el error que la investigación del espaciado
señala junto al cramming: un intervalo largo sobre algo que no se encodeó solo
produce fallos repetidos.

La separación entre **adquirir** (practicar intensivo, sin tocar el calendario) y
**retener** (espaciado creciente) es la distinción que el método sostiene. Este
change la hace explícita y la vuelve mecánica, no solo documentada.

## What Changes

- **Renombrado transversal de las dos fases.** `/rondas` pasa a ser
  **"Practicar y mejorar tarjetas"** y `/repaso` pasa a ser **"Repaso
  espaciado"**, en rutas, navegación, títulos, textos y documentación.
  **BREAKING**: las rutas `/rondas` y `/repaso` cambian, así que cualquier enlace
  guardado deja de resolver.

- **Texto explicativo al entrar a cada fase.** Cada vista declara qué se hace
  ahí, qué NO se hace, y cómo se relaciona con la otra. En particular, la fase de
  práctica aclara que no mueve el calendario (se puede machacar a diario), y el
  repaso espaciado aclara que trae solo tarjetas ya aprobadas.

- **Aprobación manual, con la acción por tema y el estado por tarjeta.** El
  usuario aprueba un tema cuando considera que sus tarjetas ya son buenas y las
  sabe responder, y eso aprueba las tarjetas de ese tema que estaban en práctica.
  El estado vive en la **tarjeta**, no en el tema, porque un tema acumula notas
  nuevas con cada pomodoro: si viviera en el tema, las tarjetas nuevas de un tema
  ya aprobado entrarían directo a la retención, que es justo lo que este change
  evita. Las tarjetas en práctica no entran al repaso espaciado ni a sus conteos.
  La aprobación se puede revertir sin perder agenda ni historial.

- **Al aprobar, el primer repaso se ancla a la fecha de aprobación.** Las tarjetas
  sin historial de repaso se resiembran desde ese día (reusando la sobrecarga de
  backdating que ya existe), para que el primer repaso cuente desde que el tema
  graduó y no desde que la tarjeta se creó. Las que ya tienen historial conservan
  su agenda intacta, y nunca se fabrican calificaciones.

- **Las tarjetas que ya existen quedan aprobadas.** Muchas llevan meses de
  historial real: ponerlas en práctica vaciaría el repaso el día del despliegue.
  El usuario puede devolver a la práctica los temas que no estaban listos.

- **Próximo repaso visible por tarjeta.** Tras calificar y en las listas de
  tarjetas se muestra cuándo vuelve esa tarjeta. El dato ya viaja en
  `CardDto.NextReview`; hoy simplemente no se muestra.

- **Sin cambios en el contrato del puente.** Los campos y significados que
  `CONTRATO-PUENTE.md` define quedan idénticos: `tipo: repaso` y
  `urgencia: vencido` siguen queriendo decir lo mismo. Lo único que cambia es qué
  tarjetas califican como vencidas, que es el algoritmo interno de Chunker — el
  mismo tipo de cambio que el contrato ya anticipa para la migración a FSRS. Los
  números que ve el planificador bajarán al desplegar esto, por diseño.

## Capabilities

### New Capabilities

- `study-phases`: el modelo de dos fases del estudio. Qué hace cada fase, cómo se
  distinguen para el usuario, cuándo una tarjeta pasa de la práctica al repaso
  espaciado (aprobación y resiembra de la agenda), y la visibilidad del próximo
  repaso de cada tarjeta.

### Modified Capabilities

- `scoped-review`: la cola de repaso y su conteo pasan a incluir únicamente
  tarjetas aprobadas. El filtrado por materias, el barajado entre ellas y las
  mezclas guardadas no cambian.
- `subject-study-overview`: los repasos pendientes y el próximo repaso por
  materia pasan a considerar solo tarjetas aprobadas.

## Impact

**Backend**
- `Card`: campo nuevo para la aprobación (fecha nullable; nulo = en práctica).
  Requiere migración **con backfill**: las tarjetas existentes quedan aprobadas.
- `Topic`: operación nueva de aprobar y devolver a la práctica, más el conteo de
  tarjetas en práctica.
- `Sm2Scheduler`: sin cambios; se reusa `CreateInitial(cardId, firstReview)` para
  la resiembra.
- Consultas de vencidas: `ICardRepository.ListDueAsync`/`CountDueAsync` y las de
  `subject-study-overview` deben filtrar por tarjeta aprobada.
- `SuggestionService` y `CalendarSynchronizer` heredan el filtro al consumir esas
  consultas; no se tocan sus reglas.

**Frontend**
- Rutas y navegación: `/rondas` y `/repaso` renombradas.
- `RoundsPage` y `ReviewPage`: textos de entrada nuevos; se revisa el empujón a
  "Calificá en repaso" del cierre de ronda, que hoy invita a calificar con
  memoria fresca.
- Vista de tema: acción de aprobar y estado de aprobación.

**Docs**
- `ESTADO-DEL-SISTEMA.md`, `CONCEPTOS.md`, `GLOSARIO.md`, `ARQUITECTURA.md`:
  nombres nuevos y el concepto de aprobación.
- `CONTRATO-PUENTE.md`: sin cambio de contrato; se agrega una línea aclaratoria
  de que la cola de vencidos considera solo tarjetas aprobadas.
- `BACKLOG.md`: se cierra este tramo y se anotan los candidatos que quedan
  (selección por tarjeta, mezclas por tema, lazo con la IA, autoreporte a las 3
  fallas, y evento de calendario por tema en vez de por tarjeta).

**Fuera de alcance** (van a changes propios, ya discutidos en el explore):
selección de tarjetas una por una al armar la práctica, mezclas por tema, el
formato de ida y vuelta con la IA con su importador por marcador, y el
autoreporte de tarjetas a las 3 fallas.
