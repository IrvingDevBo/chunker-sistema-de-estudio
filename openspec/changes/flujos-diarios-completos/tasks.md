# Tasks

Cada slice va primero con su test en ROJO y luego con el código en VERDE (xUnit en backend; Vitest + Testing Library en frontend; títulos de tests en español). Datos de prueba con prefijo `[TEST]` y emails `*@test.local`, siempre en una BD aislada.

## 1. Línea base (PARADA al final)

- [ ] 1.1 Levantar backend en puerto alterno con BD temporal y frontend apuntando a él; sembrar los datos `[TEST]` de SUGERENCIAS-FLUJOS.md §0.1 (sin la mezcla de `/intercalar`). Verificar: el tablero muestra las materias `[TEST]`, repasos vencidos y plan de hoy.
- [ ] 1.2 Medir T1–T15 en escritorio (clics, teclas, pantallas, decisiones, fricción) y comprobar en vivo "pausar, cerrar la pestaña más que el límite y volver → pendiente". Verificar: tabla "antes" escrita en `openspec/changes/flujos-diarios-completos/medicion.md`.
- [ ] 1.3 Revisión heurística breve (Nielsen) del tablero, `/estudiar`, `/mezclas`, `/repaso-espaciado`, `/practicar`, pantalla final de ronda, `/biblioteca` y `/bancos`, anotando solo las heurísticas que fallan; listar hallazgos nuevos. Verificar: sección "Heurísticas" y "Hallazgos" en `medicion.md`; PARAR para que Irving decida qué entra y qué va a BACKLOG.md.

## 2. Estados: fallas, "revisar" y deshacer

- [ ] 2.1 Test en rojo (backend): las fallas desde la edición suman "fallé" de ronda y "Otra vez" de `ReviewLog`; las anteriores a la edición no cuentan (spec ai-tutor-review). Verificar: el test falla.
- [ ] 2.2 Extender `GetCardsFailedSinceEditAsync` para sumar `ReviewLog` "otraVez". Verificar: 2.1 pasa y `AutoReportFailsTests` sigue en verde.
- [ ] 2.3 Test en rojo: una tarjeta con la marca "revisar" abierta aparece en el panel con origen `ReviewFlag`; con marca y 3 fallas aparece una vez con ambos orígenes; editarla la saca. Verificar: falla.
- [ ] 2.4 Agregar las tarjetas con `IsReviewRequestOpen` a `GetReportedCardsAsync` y la lista de orígenes al `ReportedCardDto` (campo al final); mostrar las etiquetas de origen en el panel de Bancos. Verificar: 2.3 pasa y el test de UI del panel muestra la etiqueta.
- [ ] 2.5 Test en rojo (backend): deshacer restaura intervalo, facilidad, repeticiones, próximo repaso y último resultado, y borra el log; deshacer un log que no es el último o con más de 60 s devuelve 409. Verificar: falla.
- [ ] 2.6 Endpoint `POST /api/cards/{id}/review/undo` y que `POST cards/{id}/review` devuelva el id del log creado. Verificar: 2.5 pasa.
- [ ] 2.7 Test en rojo (`ReviewPage`): tras calificar aparece "Deshacer" 5 s; al pulsarlo se llama al endpoint con el snapshot previo y la tarjeta vuelve; tras 5 s o al calificar otra, desaparece. Verificar: falla.
- [ ] 2.8 Implementar el botón "Deshacer" con temporizador en `ReviewPage`. Verificar: 2.7 pasa.
- [ ] 2.9 Test en rojo: el registro de sesiones incluye el estado de la sesión y muestra "interrumpido" en las incompletas (spec pomodoro). Verificar: falla.
- [ ] 2.10 Agregar `Status` a `JournalEntryDto` y la etiqueta en la UI del registro. Verificar: 2.9 pasa; `dotnet test` y `npm test` en verde.

## 3. Vista previa (PARADA antes de codificar el grupo 4 en adelante)

- [ ] 3.1 Publicar un mockup como artefacto con: tablero D1 (las 5 situaciones del ejemplo del martes), pantalla final común (pomodoro, ronda, repaso con fallas, repaso vacío), mapa de tarjetas con leyenda y la guía tras copiar (D9), más el menú "Más" agrupado. Verificar: Irving aprueba o pide cambios; si cambia algo de specs o design, aplicar `/opsx:update` antes de seguir.

## 4. Tablero "¿qué hago ahora?"

- [ ] 4.1 Test en rojo (`useNextAction` / `DashboardPage`): la prioridad pendiente → repasos (tope 20, "20 de 45") → plan de hoy → continuar → empezar (spec subject-study-ui). Verificar: falla.
- [ ] 4.2 Implementar `useNextAction` y la acción primaria del tablero; la cola de repaso acepta un tope (agregar `limit` opcional al endpoint si falta, con su test). Verificar: 4.1 pasa.
- [ ] 4.3 Test en rojo: avisos (reportadas con número, notas sin tarjetas, "Planificar mañana" solo desde las 20:00 sin plan de mañana; máximo 3). Verificar: falla.
- [ ] 4.4 Implementar los avisos y quitar los enlaces que pasan a ser redundantes (Intercalar). Verificar: 4.3 pasa.
- [ ] 4.5 Test en rojo (`StudyPage` y tablero): un ciclo guardado en descanso con el tiempo vencido llama a `complete`, avisa "se guardó como completo" y no vuelve a llamar; si aún no vence, el descanso continúa (spec pomodoro). Verificar: falla.
- [ ] 4.6 Implementar la comprobación del descanso vencido (D7). Verificar: 4.5 pasa.

## 5. Pantalla final común

- [ ] 5.1 Test en rojo (`FinalScreen`): título, resumen, una sola acción principal y secundarias debajo. Verificar: falla.
- [ ] 5.2 Crear `FinalScreen` y usarlo en `CierrePhase`. Verificar: 5.1 pasa y los tests de `CierrePhase`/A4 siguen en verde.
- [ ] 5.3 Test en rojo (`RoundsPage`): con fallas, la principal es "Revisar con IA"; sin fallas, la de `useNextAction`; "calificar en repaso" y "Repasar todo" quedan como secundarias; ningún texto dice "cierre" (spec guided-closure). Verificar: falla.
- [ ] 5.4 Llevar el final de la ronda a `FinalScreen`. Verificar: 5.3 pasa.
- [ ] 5.5 Test en rojo (`ReviewPage`): final con "repasaste N · M Otra vez", principal "Revisar con IA" si hubo fallas o marcas; repaso vacío con "Nada vence hoy · próximo: [fecha] (N)" e "Ir a Practicar"; "Seguir con las de mañana" como enlace pequeño con advertencia (spec review-session). Verificar: falla.
- [ ] 5.6 Implementar el final y el vacío del repaso (con el dato del próximo vencimiento; agregarlo al endpoint si falta, con su test). Verificar: 5.5 pasa.

## 6. Mapa de tarjetas y "No me acuerdo"

- [ ] 6.1 Test en rojo (backend, función pura): los 7 niveles y sus bordes (3 aciertos en 2 días, último a más de 1 día, 30 días en práctica, vencida, editar reinicia) (spec practice-card-selection). Verificar: falla.
- [ ] 6.2 Implementar el cálculo del nivel y agregar `Level` y sus datos a `PracticeCardStateDto`; endpoint de estado por tema. Verificar: 6.1 pasa y el test del endpoint por tema pasa.
- [ ] 6.3 Test en rojo (`CardPicker`): vista por tema ordenada por nivel con conteo por grupo, "La recuerdas" plegado pero elegible, marca de forma por nivel, leyenda, explicación al pasar el puntero, "¿Qué significan?" con enlace, consejo; sin respuestas visibles. Verificar: falla.
- [ ] 6.4 Implementar el mapa en `CardPicker` y la sección "Estados de una tarjeta" en `MethodologyPage`. Verificar: 6.3 pasa.
- [ ] 6.5 Test en rojo (`RoundsPage`): "No me acuerdo" revela y marca fallada en un paso, con su microtexto (spec study-phases). Verificar: falla.
- [ ] 6.6 Implementar "No me acuerdo". Verificar: 6.5 pasa.

## 7. Navegación: retirar Intercalar y agrupar "Más"

- [ ] 7.1 Test en rojo: `/intercalar` muestra `/practicar` conservando la query; "Más" muestra Contenido, Seguimiento y Sistema y no muestra Intercalar (spec app-navigation). Verificar: falla.
- [ ] 7.2 Redirigir `/intercalar`, agrupar "Más", apuntar Metodología a `/practicar` y borrar `InterleavePage` si nadie más lo usa (D13). Verificar: 7.1 pasa; `npm test` y `dotnet test` en verde.

## 8. Revisar con IA: prompt de tutor y guía tras copiar

- [ ] 8.1 Test en rojo (backend): el prompt de exportación de ronda pide explicar y verificar, no redactar respuestas, preguntas nuevas sin respuesta y declarar la incertidumbre (spec ai-tutor-review). Verificar: falla.
- [ ] 8.2 Reescribir `RoundEvaluationPrompt`. Verificar: 8.1 pasa y los tests de exportación siguen en verde.
- [ ] 8.3 Test en rojo (`CopyForAiGuide`): tras copiar muestra "Copiado", los pasos, el área de pegar y "Ver lo que se copió" cerrado con el texto exacto. Verificar: falla.
- [ ] 8.4 Crear `CopyForAiGuide` y usarlo en la nota, los finales de ronda y repaso, y el panel de reportadas. Verificar: 8.3 pasa.

## 9. Pomodoro: "Atrás" y la pestaña

- [ ] 9.1 Test en rojo (`StudyPage`): en el foco, `popstate` pausa y muestra la pantalla de pausa; fuera del foco no interfiere (spec pomodoro). Verificar: falla.
- [ ] 9.2 Implementar la entrada centinela y el manejo de `popstate` (D8). Verificar: 9.1 pasa.
- [ ] 9.3 Test en rojo (`useTabIndicator`): "Foco · Chunker" e ícono de foco; "En pausa · Chunker" e ícono atenuado; sin minutos; restaura al terminar. Verificar: falla.
- [ ] 9.4 Implementar el hook y los dos íconos SVG. Verificar: 9.3 pasa.

## 10. "Volver", reportadas en cadena y recordatorios

- [ ] 10.1 Test en rojo (`safeReturnPath`): acepta `/estudiar`; rechaza `https://…`, `//…`, `\…` y vacío → `/`. Verificar: falla.
- [ ] 10.2 Implementar `safeReturnPath` y usarlo en todas las pantallas que leen `volver`. Verificar: 10.1 pasa y una búsqueda de `get('volver')` no deja lecturas sin validar.
- [ ] 10.3 Test en rojo: desde la pantalla final del pomodoro, crear tarjetas abre la nota con `volver` y "Volver" regresa a la pantalla final (spec guided-closure). Verificar: falla.
- [ ] 10.4 Implementar el regreso a la pantalla final. Verificar: 10.3 pasa.
- [ ] 10.5 Test en rojo: desde el panel de reportadas, "Guardar y siguiente" abre la siguiente reportada y tras la última vuelve al panel (spec app-navigation). Verificar: falla.
- [ ] 10.6 Implementar "Guardar y siguiente". Verificar: 10.5 pasa.
- [ ] 10.7 Test en rojo (`useRemindersWatcher`): clic en la notificación de sesión diaria navega al setup con el primer tema del plan; la de repaso nocturno, al repaso. Verificar: falla.
- [ ] 10.8 Implementar `onclick` de las notificaciones. Verificar: 10.7 pasa.
- [ ] 10.9 Vocabulario (B4): buscar "cierre" en textos visibles de pomodoro de estudio, ronda y repaso y cambiar a "pantalla final" donde corresponda. Verificar: búsqueda limpia y `npm test` en verde.

## 11. Verificación integral, medición y documentación

- [ ] 11.1 Verificación única ejecutando (API + navegador) sobre la BD aislada: recorrer T1–T15 con los cambios, el deshacer, el panel con orígenes, el mapa, el descanso vencido, "Atrás", la pestaña, `volver` externo rechazado. Verificar: todo se observa en el navegador; tabla "después" junto a la "antes" en `medicion.md`, explicando cualquier tarea que empeoró.
- [ ] 11.2 Limpiar los datos `[TEST]` y la BD temporal. Verificar: no quedan registros `[TEST]`; `test@test.com` y la materia real no se tocaron.
- [ ] 11.3 Registrar en `CONCEPTOS.md` las decisiones del change, numeradas desde D-68, y actualizar `ESTADO-DEL-SISTEMA.md` y la tabla de estado de `SUGERENCIAS-FLUJOS.md`. Verificar: los tres documentos reflejan lo implementado.

## Workflow follow-up

- Pasada del `tester` y del `tutor` según el modo de ejecución elegido.
- Archivar el change tras la revisión de Irving (sincroniza las specs).
