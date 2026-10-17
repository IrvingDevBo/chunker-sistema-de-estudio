# Design

## Context

Ver `proposal.md` — Why, para la motivación. Lo que importa acá es el estado
actual del código:

- **La práctica ya está aislada del calendario.** `RoundService` no toca
  `ReviewSchedule` ni `ReviewLog`; su propio comentario lo declara. El único lugar
  que aplica SM-2 es `CardService.Review` (`Sm2Scheduler.Apply`), que es el botón
  del repaso. O sea: la mitad del modelo de dos fases ya existe, sin nombre.
- **El espaciado es SM-2 por tarjeta** en `Sm2Scheduler`, variante de 4 botones.
  No se toca.
- **Una tarjeta nace agendada para hoy** (`CreateInitial` → `NextReview = UtcNow`,
  en `CardService` líneas 82 y 232, y en `CourseImportService`). Es el defecto que
  este change corrige: entra a la retención el día que se creó.
- **El backdating ya está resuelto.** `CreateInitial(cardId, firstReview)` existe
  desde la carga en bloque de curso, con su justificación anti-ilusión escrita. La
  resiembra al aprobar lo reusa tal cual.
- **Las consultas de vencidas están centralizadas.** `ICardRepository.ListDueAsync`
  y `CountDueAsync` para la cola, y las agregaciones de `SubjectService` para el
  hub. Ahí entra el filtro, en pocos sitios.
- **Rutas actuales:** `/rondas` → `RoundsPage`, `/repaso` → `ReviewPage`,
  `/mezclas` → `ReviewLaunchPage`, `/bancos` → `BanksPage`.

## Goals / Non-Goals

**Goals**
- Que la frontera entre las dos fases sea mecánica, no solo documentada.
- Que el despliegue no cambie en nada lo que el usuario ve hoy en su repaso.
- Que el filtro de aprobación viva en un solo lugar por consulta, para que
  `SuggestionService` y `CalendarSynchronizer` lo hereden sin tocarlos.

**Non-Goals**
- No se cambia el algoritmo de espaciado ni sus intervalos.
- No se toca el contrato del puente (ver la decisión 4).
- No se aprueba nada automáticamente, en ninguna variante.

## Decisions

### 1. El estado de aprobación vive en `Card`, la acción vive en `Topic`

**Qué:** `Card` gana una fecha de aprobación nullable (nulo = en práctica).
Aprobar un tema es una operación que sella esa fecha en las tarjetas en práctica
de ese tema.

**Por qué, y no el estado en `Topic`:** un tema acumula notas nuevas con cada
pomodoro. Si el estado viviera en el tema, al aprobarlo una vez todas las tarjetas
futuras de ese tema entrarían directo a la retención sin pasar por la práctica —
exactamente el defecto que este change existe para corregir. Con el estado en la
tarjeta, lo nuevo siempre nace en práctica y el tema simplemente reporta "3
tarjetas sin aprobar".

**Por qué una fecha y no un booleano:** la fecha es el ancla de la resiembra
(decisión 2) y además deja rastro de cuándo graduó cada tarjeta, útil para
entender el historial después. Un booleano obligaría a una segunda columna.

**Alternativa descartada:** aprobación por nota. La nota es la unidad de escritura,
no de dominio del material; el usuario razonó en voz alta sobre temas ("cuando de
un tema van a estar todas bien"), y el tema ya es la unidad de dificultad y de
selección de práctica.

### 2. Aprobar resiembra solo las tarjetas sin historial

**Qué:** al aprobar, las tarjetas con `Repetitions = 0` y sin `LastResult` quedan
con `NextReview` anclado a la fecha de aprobación. Las que ya tienen historial no
se tocan.

**Por qué:** una tarjeta creada hace tres semanas y nunca repasada tiene
`NextReview` tres semanas atrás. Sin resiembra, al aprobarla aparecería con tres
semanas de atraso y el hub la marcaría `vencido` por una espera que el usuario
nunca eligió. Resembrar desde la aprobación es coherente con lo que ya decidió la
carga en bloque de curso: la fecha se mueve, las calificaciones no se fabrican.

**Por qué no tocar las que tienen historial:** su agenda es un dato real, ganado
con repasos reales. Reescribirla sería destruir el estado de la memoria.

### 3. El filtro de aprobación va en el repositorio, no en los servicios

**Qué:** la condición "aprobada" se agrega dentro de `ListDueAsync`,
`CountDueAsync` y las agregaciones por materia, no en cada llamador.

**Por qué:** `SuggestionService` (que alimenta el puente) y
`CalendarSynchronizer` (que empuja a Google Calendar) consumen esas mismas
consultas. Si el filtro vive abajo, los dos lo heredan sin modificarse y no hay
forma de que una ruta se olvide del filtro. Si viviera en los servicios, habría
cuatro sitios que mantener en sincronía — el mismo error que el proyecto ya
documentó al centralizar el prompt de evaluación en el backend.

### 4. El contrato del puente no cambia

**Qué:** `CONTRATO-PUENTE.md` queda con los mismos campos y significados. Solo se
agrega una línea aclaratoria.

**Por qué:** el contrato define campos y semántica, no números. `tipo: repaso` y
`urgencia: vencido` siguen queriendo decir lo mismo; lo que cambia es qué tarjetas
califican, que es el algoritmo interno de Chunker. El contrato anticipa
explícitamente ese tipo de cambio: dice que el planificador no interpreta
`motivo`, justamente para que Chunker pueda cambiar su algoritmo por dentro (y
nombra la migración a FSRS como ejemplo) sin romper al otro lado. Los números que
ve el planificador bajarán al desplegar, por diseño.

### 5. El renombrado incluye las rutas, y eso rompe enlaces

**Qué:** `/rondas` y `/repaso` se renombran junto con la navegación, los títulos y
la documentación.

**Por qué no dejar las rutas viejas:** `BACKLOG.md` ya diagnosticó este patrón al
hablar de renombrar "bitácora": *"no se hace suelto"*, porque un renombrado a
medias deja el nombre viejo asomando en una ruta o un texto. Dejar `/repaso`
apuntando a la fase renombrada mantendría viva la ambigüedad que este change
existe para matar.

**Mitigación:** es una app personal de un solo usuario en localhost; el costo real
es un marcador del navegador. No se agregan redirecciones.

### 6. El empujón a calificar al cerrar la práctica se reemplaza

**Qué:** hoy, al cerrar una ronda, `RoundsPage` ofrece "🔁 Calificá en repaso" con
el texto *"La ronda sola no entra a la agenda de repaso"*. Ese botón se quita.

**Por qué:** invita a calificar tarjetas respondidas hace cinco minutos. Calificar
con memoria fresca infla los intervalos con información falsa — es la ilusión de
competencia (LHTL ficha 6) incorporada al flujo. En su lugar va el estado de
aprobación del tema: al cerrar la práctica, lo que corresponde es aprobar si está
listo, no ir a calificar.

## Risks / Trade-offs

**El backfill marca como aprobadas tarjetas que no lo estaban** → Asumido a
propósito. Es el mismo criterio que `BACKLOG.md` ya eligió para la marca de
pomodoro por nota: etiquetar lo viejo con el valor que preserva el comportamiento
y aceptar que algunas queden mal, porque de aquí en adelante es correcto.
Reversible con la acción de devolver a la práctica.

**El filtro en el repositorio puede degradar consultas** → El filtro es una
columna de `Card` ya cargada en esas consultas, no un join nuevo. `BACKLOG.md` ya
anota que el colapso por materia trae todas las tarjetas; esto no lo empeora. Si
se nota, se mide, no se adivina.

**El usuario podría no aprobar nunca y quedarse sin repaso** → Es el riesgo real
del gate manual: si no aprueba, la retención no arranca y la app parece vacía. Lo
mitiga el conteo de tarjetas en práctica visible en el tema, que hace evidente que
hay material esperando. Si en el uso resulta insuficiente, la aprobación
automática queda como candidato, no como parte de este change.

**Renombrar en la documentación se puede quedar a medias** → El renombrado toca
cinco documentos. Se cierra con un barrido de búsqueda de los términos viejos como
última tarea, no confiando en haberlos visto al pasar.

## Migration Plan

1. Migración de esquema: agregar la fecha de aprobación a `Card`, nullable.
2. Backfill en la misma migración: sellar la fecha de aprobación de **todas** las
   tarjetas existentes. Sin esto, el primer arranque deja el repaso en cero.
3. Desplegar backend y frontend juntos: el frontend nuevo muestra estado de
   aprobación que el backend viejo no expone, y el backend nuevo filtra una cola
   que el frontend viejo presentaría sin explicación.

**Rollback:** revertir el código y dejar la columna. Una columna que nadie lee es
inerte; borrarla perdería las fechas de aprobación ya sembradas, que no se pueden
reconstruir.

**Verificación:** contra la base aislada y descartable que exige `CLAUDE.md`,
nunca la real, con los datos de prueba marcados (`[TEST]`, `*@test.local`).
