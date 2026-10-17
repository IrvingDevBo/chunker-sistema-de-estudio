# Tasks

> Cadencia y modo de ejecución los elige Irving al iniciar el apply. Por defecto:
> modo B (TDD versátil) y cadencia por grupo. La verificación ejecutando
> (API + navegador) es **única y al final** (grupo 8), contra la base aislada.

## 1. La invariante de la práctica, caracterizada

- [x] 1.1 Test de caracterización (nace VERDE, es comportamiento existente):
  responder una tarjeta en una ronda NO modifica su `ReviewSchedule` ni agrega
  filas a `ReviewLog`. Cubre los escenarios "Fallar en la práctica no adelanta el
  repaso", "Acertar en la práctica no alarga el intervalo" y "Practicar el mismo
  tema dos veces en un día". Verificar: `dotnet test --filter
  FullyQualifiedName~Practica` en verde sin tocar código de producción.
- [x] 1.2 Documentar en `CONCEPTOS.md` que esta invariante ahora es un requisito
  con test, no una propiedad accidental de `RoundService`. Verificar: la entrada
  existe y referencia el test por nombre.

## 2. El estado de aprobación en la tarjeta

- [x] 2.1 Test (ROJO): una tarjeta creada por `CardService.CreateAsync`, por
  `CreateLoteAsync` y por la importación nace **en práctica** (`ApprovedAt` nulo).
  Verificar: los tres tests fallan por campo inexistente.
- [x] 2.2 Agregar `ApprovedAt` (`DateTime?`) a `Card` y exponerlo en `CardDto`.
  Verificar: los tests de 2.1 pasan a verde.
- [x] 2.3 Migración con **backfill**: sellar `ApprovedAt` en todas las tarjetas
  existentes (ver `design.md`, Migration Plan paso 2). Verificar: aplicar la
  migración sobre una copia descartable de la base y comprobar con una consulta
  que no queda ninguna tarjeta con `ApprovedAt` nulo.
- [x] 2.4 Documentar el campo y el criterio del backfill en
  `ESTADO-DEL-SISTEMA.md` (esquema) y `GLOSARIO.md` (término "aprobada"/
  "en práctica"). Verificar: ambas entradas existen.

## 3. Aprobar un tema y devolverlo a la práctica

- [x] 3.1 Test (ROJO): aprobar un tema sella `ApprovedAt` en sus tarjetas en
  práctica, deja intactas las ya aprobadas y registra la fecha. Verificar: falla
  por operación inexistente.
- [x] 3.2 Implementar la aprobación en el servicio de temas. Verificar: 3.1 verde.
- [x] 3.3 Test (ROJO) de la resiembra: al aprobar, una tarjeta con
  `Repetitions = 0` y sin `LastResult` queda con `NextReview` anclado a la fecha
  de aprobación; una con historial conserva intervalo, factor y fecha; ninguna
  gana calificaciones en `ReviewLog`. Verificar: falla.
- [x] 3.4 Implementar la resiembra reusando `Sm2Scheduler.CreateInitial(cardId,
  firstReview)` (ver `design.md`, decisión 2). Verificar: 3.3 verde.
- [x] 3.5 Test (ROJO): devolver un tema a la práctica pone `ApprovedAt` en nulo y
  **conserva** intervalo, factor de facilidad e historial. Verificar: falla.
- [x] 3.6 Implementar la reversión. Verificar: 3.5 verde.
- [x] 3.7 Endpoints de aprobar y devolver a la práctica, con sus tests de API
  (404 en tema inexistente). Verificar: `dotnet test` del proyecto de API en verde.
- [x] 3.8 Documentar los endpoints en `COMANDOS.md` y la decisión "estado en la
  tarjeta, acción en el tema" en `CONCEPTOS.md`. Verificar: ambas existen.

## 4. El filtro de aprobación en las consultas de vencidas

- [x] 4.1 Test (ROJO): `ListDueAsync` sin filtro excluye las tarjetas en práctica
  aunque estén vencidas, y `CountDueAsync` devuelve el mismo número que filas trae
  la cola. Verificar: falla porque hoy las incluye.
- [x] 4.2 Agregar la condición de aprobación **dentro del repositorio** (ver
  `design.md`, decisión 3). Verificar: 4.1 verde.
- [x] 4.3 Test (ROJO): con filtro por materias, la cola y el conteo excluyen las
  tarjetas en práctica; una materia con todas sus tarjetas en práctica devuelve
  vacío **sin error**. Verificar: falla.
- [x] 4.4 Completar el filtro en las sobrecargas con materias y temas. Verificar:
  4.3 verde.
- [x] 4.5 Test de integración: `SuggestionService` y `CalendarSynchronizer`
  heredan el filtro sin modificarse — una tarjeta en práctica y vencida no genera
  sugerencia ni evento de calendario. Verificar: los dos tests en verde sin haber
  tocado esos servicios.

## 5. El hub por materia y el conteo por tema

- [x] 5.1 Test (ROJO): los repasos pendientes por materia cuentan solo tarjetas
  aprobadas, y el próximo repaso por materia ignora las que están en práctica
  (escenario "El próximo repaso ignora las tarjetas en práctica"). Verificar: falla.
- [x] 5.2 Aplicar el filtro en las agregaciones por materia. Verificar: 5.1 verde.
- [x] 5.3 Test (ROJO): un tema expone cuántas de sus tarjetas están en práctica
  (8 aprobadas + 3 en práctica → reporta 3; todas aprobadas → reporta 0).
  Verificar: falla.
- [x] 5.4 Implementar el conteo y exponerlo en el DTO del tema. Verificar: 5.3 verde.
- [x] 5.5 Actualizar en `CONTRATO-PUENTE.md` la línea aclaratoria de que la cola
  de vencidos considera solo tarjetas aprobadas — **sin cambiar campos ni
  semántica** (ver `design.md`, decisión 4). Verificar: la línea existe y ningún
  campo del contrato cambió.

## 6. Renombrado transversal de las dos fases

- [x] 6.1 Renombrar las rutas y la navegación: la fase de práctica y el repaso
  espaciado con sus nombres nuevos. Verificar: los tests de router/navegación en
  verde y ninguna ruta vieja resuelve.
- [x] 6.2 Test (ROJO): cada vista se identifica con su nombre nuevo (escenarios
  "Entrar a la fase de práctica" y "Entrar a la fase de repaso"). Verificar: falla
  con los títulos viejos; luego verde al renombrar títulos y encabezados.
- [x] 6.3 Renombrar los identificadores locales en español de los archivos
  tocados (deuda cosmética que `CLAUDE.md` manda hacer de paso, no en una fase
  propia). Verificar: `dotnet test` y los tests del frontend en verde.
- [x] 6.4 Actualizar los nombres en `ESTADO-DEL-SISTEMA.md`, `CONCEPTOS.md`,
  `ARQUITECTURA.md`, `GLOSARIO.md` y `COMANDOS.md`. Verificar: una búsqueda de los
  términos viejos en esos documentos no devuelve resultados que designen a las
  fases.

## 7. Textos explicativos y el próximo repaso visible

- [x] 7.1 Test (ROJO): al entrar a la práctica se ve el texto que explica que ahí
  se responden y mejoran las tarjetas y que **no** altera el calendario.
  Verificar: falla.
- [x] 7.2 Test (ROJO): al entrar al repaso espaciado se ve el texto que explica
  que trae solo tarjetas aprobadas y que el sistema elige cuáles tocan.
  Verificar: falla.
- [x] 7.3 Implementar los dos textos de entrada. Verificar: 7.1 y 7.2 verdes.
- [x] 7.4 Quitar del cierre de la práctica el botón que empuja a calificar en el
  repaso, y su texto (ver `design.md`, decisión 6). Verificar: el test del cierre
  de ronda se actualiza y queda verde; el botón ya no existe en el DOM.
- [x] 7.5 Test (ROJO): tras calificar una tarjeta se muestra cuándo vuelve; en la
  lista de tarjetas de una nota, cada aprobada muestra su próximo repaso y las que
  están en práctica se indican como tales, sin fecha. Verificar: falla.
- [x] 7.6 Implementar la visibilidad del próximo repaso usando
  `CardDto.NextReview`, que ya viaja en la respuesta. Verificar: 7.5 verde.
- [x] 7.7 Acción de aprobar y devolver a la práctica en la vista del tema, con el
  conteo de tarjetas en práctica visible. Verificar: test de la vista en verde.

## 8. Verificación integrada (única, al final)

- [x] 8.1 Suite completa en verde: `dotnet test` y los tests del frontend.
  Verificar: cero fallos y el total de tests no bajó respecto al inicio del change.
- [x] 8.2 Verificación ejecutando contra la **base aislada y descartable**
  (nunca la real; datos `[TEST]` y `*@test.local`): crear un tema con tarjetas,
  comprobar por API que no aparecen en la cola de vencidos, aprobar el tema,
  comprobar que aparecen con la fecha anclada a la aprobación, devolverlo a la
  práctica y comprobar que desaparecen conservando intervalo e historial.
- [x] 8.3 Verificación en navegador del recorrido completo: entrar a cada fase y
  leer su texto, aprobar un tema desde su vista, calificar en el repaso espaciado
  y ver el próximo repaso. Verificar: el recorrido se completa sin errores de
  consola.
- [x] 8.4 Barrido final de los términos viejos en todo el repo (código, textos y
  documentación), para que el renombrado no quede a medias (ver `design.md`,
  riesgo 4). Verificar: la búsqueda no devuelve ocurrencias que designen a las
  fases.
- [x] 8.5 Limpiar los datos de prueba creados en 8.2 y 8.3. Verificar: la base
  aislada queda sin registros `[TEST]`.

## Workflow follow-up

- Pasada del `tutor` al cerrar el change, para que el código siga siendo material
  de estudio (comentarios QUÉ/POR QUÉ).
- Anotar en `BACKLOG.md` los candidatos que este explore dejó fuera: selección de
  tarjetas una por una al armar la práctica, mezclas por tema, el formato de ida y
  vuelta con la IA con su importador por marcador, el autoreporte a las 3 fallas,
  y el evento de Google Calendar por tema en vez de por tarjeta.
- Archivar el change con `/opsx:archive` una vez que Irving haya commiteado.
