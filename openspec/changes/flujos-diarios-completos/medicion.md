# Medición: línea base ("antes")

Entorno: backend en `http://localhost:5226` (perfil `test`, BD temporal `chunker-flujos-audit.db`), web compilada, datos `[TEST]`, escritorio 1920×863. Fecha: 2026-11-06. Los clics no cuentan texto escrito. Las tareas marcadas 📱 (375 px) quedan pendientes: esta línea base es solo de escritorio.

Nota de método: para no esperar 25 min se adelantó el reloj del foco editando `phaseStartMs` en `localStorage`; la pausa larga se simuló retrocediendo `PausadoEn` en la BD temporal.

## Tabla "antes"

| # | Tarea | Clics | Teclas ctrl. | Pantallas | Decisiones | Fricción | Hallazgos |
|---|---|---|---|---|---|---|---|
| T1 | Pomodoro con el primer tema del plan | 2 (`Estudiar` del plan + `Empezar foco`) | 0 | 2 | 0 (materia y tema llegan preseleccionados) | útil: 0 · inútil: 1 (el segundo clic) | El título del ítem del plan (`Avanzar Login`) lleva a `/biblioteca`; solo el botón `Estudiar` lleva al pomodoro: dos destinos en una fila. |
| T2 | Pomodoro con tema fuera del plan | 2 con el chip "Empezar por lo difícil" (o 3 eligiendo materia y tema en los selectores) | 0 | 1 | 1–2 (chip o materia+tema) | inútil: 2–3 | Los chips sugieren por dificultad, no por lo que toca hoy. |
| T3 | Ciclo Estudio: foco → nota → descanso → final | 2 (`Crear nota`, `Guardar nota`) + escribir título y texto | 0 | 1 (todo en `/estudiar`) | 1 (`Crear nota` o `Guardar en el registro`) | útil: todo (recordar, escribir) · inútil: 0 | Sin pasos muertos. La pantalla final enlaza a "Planifica qué estudiarás mañana". |
| T4 | Crear 3 tarjetas desde la final y volver | 1 (`Crear las tarjetas…`) + 1 por tarjeta (`+ Tarjeta`) = 4; más 2–3 para volver | `Tab` entre campos (`Enter`/`Ctrl+Enter` no guardan: atajo descartado en la proposal, D5) | 2 | 0 | inútil: el clic por tarjeta y el regreso | Antes de la corrección, `+ Tarjeta` devolvía 400 (claves en español, ya arreglado y commiteado). No hay `Volver` a `/estudiar`: se vuelve por el menú. |
| T5 | Empezar el repaso del día | 2 (`Repasar hoy (todo)` → `Repasar todo`) | 0 | 3 (tablero → `/mezclas` → `/repaso-espaciado`) | 1 (todo o una mezcla) | inútil: 1 (pasar por `/mezclas`) | La acción primaria del tablero era `Continuar: [materia]` aunque había 11–12 repasos vencidos. |
| T6 | Revelar y calificar 10 tarjetas | 0 | 20 (`Espacio` + `1–4` por tarjeta) | 1 | 10 (la nota de cada tarjeta, es aprendizaje) | útil: la calificación · inútil: 0 | Ya cumple el objetivo. Con `Otra vez`, la tarjeta vuelve a la cola. Sin deshacer. |
| T7 | Ronda de práctica nueva, 2 temas | 3 (2 temas + `Empezar ronda`) | 0 | 1 | 3 (temas, tamaño, turbo) | inútil: elegir tamaño y turbo cada vez | Ningún tema viene marcado (a propósito: los temas no se recuerdan, ver SUGERENCIAS-FLUJOS D7). El tamaño ya se recuerda desde el commit 15b955b; en mi corrida era la primera vez, por eso vi el 15 por defecto. |
| T8 | Repetir la ronda recién cerrada | 1 (`Practicar de nuevo`) | 0 | 1 | 0 | 0 | Ya existe. Está entre cuatro botones de copia, sin jerarquía. |
| T9 | Aprobar un tema que ya domino | 3–4 (tablero → materia → `Entrar a la materia` → `Aprobar tema`) | 0 | 3 | 1 | inútil: 2–3 (navegar) | La final de la ronda no ofrece aprobar ni enlaza a la materia. En la fila del tema no hay `Estudiar` (solo `Renombrar` y `Borrar`). No se ejecutó el clic final para conservar los datos. |
| T10 | Corregir una reportada y volver al panel | ~5: abrir (1) + `Guardar` (1) + volver por `Más` → `Bancos` (2–3) | 0 | 3 | 0 | inútil: volver | El enlace abre la tarjeta ya en edición (bien). No hay `Guardar y siguiente` ni `Volver`. |
| T11 | `Revisar con IA` desde la final de ronda hasta pegar | 1 copiar + selección de tarjetas (checkboxes) + pegar en `Actualizar preguntas` (misma pantalla) | 0 | 1 | 1 (qué tarjetas incluir, preseleccionadas) | útil: pegar el resultado · inútil: elegir entre 4 botones de copia | Cuatro acciones de copia compiten (`Copiar para evaluar`, `Copiar solo la ronda`, `Revisar con IA`, `Copiar para Revisar con IA`). No hay guía de qué hacer tras copiar. |
| T12 | Pomodoro de Trabajo + "Otro bloque" | Apertura: objetivo + estimación + `Empezar` = 1 clic más escribir; cierre: `Sí, lo logré` + `Cerrar bloque y descansar` (2); `Otro bloque` (1) | 0 | 1 | 2 (logrado, registro) | útil: objetivo y logro | **Sin 409**: `Otro bloque` arranca el foco directo. La estimación viene precargada (50) y al escribir se concatena (`5025`). La final dice "Bloque completado" y el cierre de Trabajo conserva el nombre `CIERRE`. |
| T13 | Resolver un pendiente tras cerrar y reabrir | 1 (`Cerrar sin nota`) | 0 | 1 | 1 | inútil: 0 | Ver "Prueba de pausa larga". El pendiente solo aparece al entrar a `/estudiar`; el tablero no lo muestra. |
| T14 | Sesión intercalada de 2 temas, completa | 3 (2 temas + `Intercalar`) + 2 por tarjeta (`Mostrar respuesta`, `Siguiente`) + `Terminar` | 0 (los atajos NO funcionan aquí) | 1 | 2 | inútil: 30 clics por 15 tarjetas | No se califica, no cuenta para el repaso y termina volviendo a la selección sin pantalla final. |
| T15 | Planificar mañana al terminar el día | 1 desde la final del pomodoro (enlace) o 1 desde el tablero; luego materia, tema, `+ tema`, `Guardar` (≈4–5) | 0 | 1–2 | 2–3 (materia, tema por ítem) | inútil: elegir cada tema a mano | Sin sugerencia: no propone los temas que hoy quedaron flojos. |

## Prueba de pausa larga

Procedimiento: iniciar foco → `Pausar` (el servidor guarda `PausadoEn`) → retroceder `PausadoEn` 15 min (límite: 10) → ir al tablero (equivale a cerrar la pestaña) → volver a `/estudiar`.

Resultado:
- El tablero NO muestra ningún aviso del pendiente: solo `Continuar: …`.
- Al entrar a `/estudiar` aparece "POMODORO SIN CERRAR" con `Crear la nota` y `Cerrar sin nota`. El pendiente aparece, pero solo si se entra a esa ruta.
- **Bug nuevo:** tras `Cerrar sin nota` el servidor deja la sesión en `Incompleto`, pero `localStorage` conserva el estado `pausado`. Se vuelve a mostrar "PAUSADO … Reanudar" para una sesión ya cerrada, y al abrir otro tema se sigue viendo esa pausa. Hubo que borrar `chunker_pomodoro` a mano.

## Heurísticas (Nielsen): solo las que fallan

| Pantalla | Heurística | Descripción |
|---|---|---|
| Tablero | 1 Visibilidad del estado | No avisa del pomodoro pendiente ni distingue qué toca primero: la acción primaria es `Continuar: [materia]` aun con 11 repasos vencidos. |
| Tablero | 4 Consistencia | `Avanzar Login` (título) y `Estudiar` (botón) llevan a destinos distintos. `Intercalar` y `Repasar hoy (todo)` conviven con `Practicar` y `Repasar` del menú. |
| Tablero | 7 Eficiencia | El repaso del día pasa por `/mezclas` (una pantalla de más). |
| `/estudiar` (pausa) | 1 Visibilidad / 5 Prevención de errores | Tras resolver el pendiente reaparece una pausa fantasma que ofrece `Reanudar` una sesión cerrada. |
| `/estudiar` (Trabajo) | 5 Prevención de errores | La estimación precargada se concatena al escribir (`5025`) y solo entonces avisa "debe ser ≤ 480". |
| Ronda | 3 Control y libertad / 6 Reconocer antes que recordar | Con el campo vacío no se puede revelar ("Escribe tu respuesta antes de revelar"): si no recuerdas, no hay salida. |
| Final de ronda | 8 Diseño minimalista | Cuatro botones de copia, lista de tarjetas con checkboxes, importador y transcripción completa en una pantalla, sin una acción principal. |
| Final de ronda | 4 Consistencia | No ofrece aprobar el tema ni ir a repasar; el pomodoro sí ofrece acciones de seguimiento. |
| `/repaso-espaciado` | 3 Control y libertad | Sin deshacer una calificación equivocada (un `3` por un `1` ya movió el SM-2). |
| `/intercalar` | 4 Consistencia / 7 Eficiencia | Sin atajos de teclado, sin calificación y sin pantalla final, distinto del repaso y de la ronda. |
| `/biblioteca` (tarjetas) | 9 Ayudar con los errores | Cualquier 400 se muestra como "No se pudo conectar con el servidor". |
| `/bancos` | 7 Eficiencia | Reportadas: no hay `Guardar y siguiente` ni `Volver`. |
| `/materia` | 4 Consistencia | La fila del tema no tiene `Estudiar`; los temas se estudian por otra pantalla. |

## Hallazgos nuevos (para decidir: entra al change o va a `BACKLOG.md`)

Ya cubiertos por el change (confirmados): final de ronda sin acción principal (D7), `Guardar y siguiente` y `returnTo` (D10), "No me acuerdo" (grupo 6), destinos del tablero (D6), deshacer (D1), `Intercalar` retirado (D13), `Estudiar` en la fila del tema (D18).

Nuevos, no cubiertos:

| # | Hallazgo | Costo estimado | Sugerencia |
|---|---|---|---|
| N1 | Pausa fantasma: tras `Cerrar sin nota` (y posiblemente tras `Crear la nota` desde un pendiente) el `localStorage` conserva `pausado` y se muestra `Reanudar`. | Pequeño: borrar el estado guardado al resolver el pendiente, con test. | Entra al change (toca el mismo flujo que D8 y D9). |
| N2 | Cualquier error 4xx se muestra como "No se pudo conectar con el servidor" (en tarjetas, y probablemente en otros formularios). | Mediano: revisar el manejo de errores del cliente. | `BACKLOG.md`. |
| N3 | Estimación precargada del pomodoro de Trabajo se concatena al escribir. | Pequeño: seleccionar el contenido al enfocar. | `BACKLOG.md`. |
| N4 | `Planificar mañana` no sugiere temas. | Mediano. | `BACKLOG.md`. |

Descartados por decisión previa (no son hallazgos): atajo `Ctrl+Enter` para guardar tarjeta (proposal, D5 "atajos nuevos descartado") y recordar los temas de la ronda (D7, "a propósito"). El tamaño de ronda ya se recuerda.

Corregido durante la medición (fuera del change, ya commiteado): `cardsService.create/update` enviaban `pregunta/respuesta/metafora` y el backend esperaba `question/answer/metaphor` (400 al crear o editar tarjetas desde la UI).

## Tabla "después"

Verificación única el 2026-11-06 en el navegador (escritorio), contra la base aislada con datos `[TEST]`. "Después" cuenta lo observado en la app ya cambiada; donde no se midió en vivo se dice. Las tareas 📱 (375 px) siguen sin medir.

| # | Tarea | Antes | Después | Qué cambió / observación |
|---|---|---|---|---|
| T1 | Pomodoro con el primer tema del plan | 2 clics | 2 clics | Igual: la acción principal "▶ Estudiar: tema" abre el setup con materia y tema elegidos y el foco no arranca solo (a propósito). No se llegó a 1. |
| T3 | Ciclo Estudio completo | 2 clics, sin pasos muertos | Igual | La pantalla final ahora usa `FinalScreen` y conserva "Crear las tarjetas de esta nota" como principal. |
| T4 | Crear 3 tarjetas desde la final y volver | 4 clics + 2–3 para volver, sin `Volver` | 4 clics + 1 ("Volver") | `returnTo=/estudiar` y el enlace ya no limpia el ciclo: al volver se restaura la pantalla final. `Ctrl+Enter` sigue sin existir (atajo descartado). |
| T5 | Empezar el repaso del día | 2 clics, 3 pantallas | **1 clic, 2 pantallas** | La acción principal del tablero ("Repasar 11 · ~6 min") va directo a la sesión. |
| T6 | Calificar 10 tarjetas | 20 teclas, 0 clics | Igual + **Deshacer** 5 s | Se verificó deshacer en vivo (progreso 4→3, misma tarjeta sin revelar). |
| T7 | Ronda con 2 temas | 3 clics | Igual | Sin cambios (los temas no se recuerdan a propósito). |
| T8 | Repetir la ronda | 1 clic | 1 clic | "Practicar de nuevo" sigue entre las secundarias; "Otra ronda con otros temas" va a `BACKLOG.md`. |
| T9 | Aprobar un tema | 3–4 clics | Igual | La final de la ronda sigue sin aprobar (LHTL ficha 6). La fila del tema ahora tiene "Estudiar". |
| T10 | Corregir una reportada y volver al panel | ~5 clics, 3 pantallas | **1 clic por tarjeta ("Guardar y siguiente") + abrir la primera** | Verificado con 4 reportadas encadenadas; la última vuelve a `/bancos`. |
| T11 | "Revisar con IA" hasta pegar | 4 botones de copia compitiendo | 1 botón principal + guía con 4 pasos y el área de pegado en la misma pantalla | Verificado en la final del repaso ("Copiado ✓", pasos, "Actualizar preguntas", "Ver lo que se copió (1312 caracteres)"). |
| T12 | Pomodoro de Trabajo | Sin 409; estimación concatenada | Igual | El hallazgo de la estimación precargada pasa a `BACKLOG.md`. |
| T13 | Resolver un pendiente tras volver | Solo aparecía al entrar a `/estudiar` | **El tablero lo muestra como acción principal ("Cerrar bloque pendiente")** | Probado con la pausa retrocedida 15 min. Al resolverlo ya no reaparece la pausa fantasma (N1). |
| T14 | Sesión intercalada | 3 clics + 2 por tarjeta, sin final | **Retirada** | `/intercalar` redirige a `/practicar` conservando la query. |
| T15 | Planificar mañana | 1 clic desde la final; ≈4–5 para llenar | Aviso "Planificar mañana" en el tablero desde las 20:00 | Solo verificado por tests (la hora real no se pudo forzar en el navegador). Sin sugerencias de temas (a `BACKLOG.md`). |

**Tareas que empeoraron:** ninguna. **No cumplidas respecto del objetivo:** T1 (objetivo 1 clic: se mantiene el setup prellenado a propósito) y T4 (sin `Ctrl+Enter`, atajo descartado).

**Verificado en vivo además:** prioridades del tablero (pendiente, repasar, plan, continuar), paso 0 con descanso vencido, panel de reportadas con orígenes, mapa por tema con sus grupos, "No me acuerdo", finales de pomodoro / ronda / repaso, menú "Más" agrupado, `returnTo` externo → tablero, "Atrás" en el foco, pestaña "Foco · Chunker" / "En pausa · Chunker", "Estudiar" desde la materia y el chip "interrumpido" del registro.

**No verificado en vivo (solo tests):** el tope "Repasar 20 de 45" (la base aislada no tiene 45 vencidas), "Planificar mañana" de noche y las notificaciones del sistema de los recordatorios.
