# Proposal

## Why

Antes de usar Chunker a diario faltan los flujos que el change `quitar-fricciones-diarias` dejó fuera (SUGERENCIAS-FLUJOS.md, partes B–D). El tablero no propone la siguiente acción correcta. Cada sesión termina de una forma distinta. El panel de reportadas no ve lo que pasa en el repaso. Practicar no muestra dónde enfocarse. Y quedan callejones como el descanso que se pierde, el "Atrás" que saca del pomodoro o el `volver` sin validar. Todo se evaluó contra LHTL durante el explore.

## What Changes

**Grupo 1: estados (sin migraciones)**
- B5: el panel de reportadas suma la marca "revisar" del repaso, y los "Otra vez" del repaso cuentan para las 3 fallas desde la última edición. Cada fila lleva su etiqueta de origen (ronda, revisar, 3 fallas).
- D6: "Deshacer" la última calificación del repaso durante 5 s. Borra el `ReviewLog` y restaura la agenda previa, que envía el frontend.
- B1: la bitácora muestra las sesiones incompletas con la etiqueta "interrumpido". Se mantiene que una incompleta no suma en métricas.
- B6: ya cumplido en código. Solo se mide.

**Grupo 2: tablero, pantallas finales y práctica (con vista previa antes de codificar)**
- D1: el tablero muestra UNA acción principal por prioridad: completar solo un ciclo con el descanso vencido (B2) → cerrar pendiente → "Repasar N · ~X min" (tope de 20) → "Estudiar [tema del plan]" → continuar la última materia. Debajo, máximo 3 avisos; "Planificar mañana" aparece de noche (C12).
- D4 + C7 + C8: pantalla final común para pomodoro, ronda y repaso. Si hubo fallas, la principal es "Revisar con IA"; si no, la siguiente acción del tablero. El repaso vacío dice cuándo vence el próximo y ofrece "Ir a Practicar". "Seguir con las de mañana" baja a enlace pequeño con advertencia.
- Mapa de tarjetas al elegir qué practicar: vista por tema, ordenado por fallas, 7 estados con forma y color (`!!!`, `!!`, `!`, `?` sin practicar, `.` en camino, `+` "La recuerdas", `~` toca repasar), leyenda en la app y un consejo en el momento de elegir.
- D2: **BREAKING** se retira `/intercalar` (redirige a `/practicar`, que ya intercala 2–3 temas y tiene Turbo). La práctica gana "No me acuerdo".
- D3: el menú "Más" se agrupa en Contenido, Seguimiento y Sistema.
- C1 (resto): "Estudiar" en cada tema de la página de la materia. El hard-start ya prellenaba.

**Grupo 3: pulido**
- B7: el prompt de exportación de ronda adopta el protocolo de tutor. Las preguntas nuevas llegan sin respuesta.
- D9: tras copiar para Claude, se muestran los pasos a seguir, el área para pegar en la misma pantalla y "Ver lo que se copió" plegado.
- D8: durante el foco, el ícono y el título de la pestaña lo indican ("Foco · Chunker"; en pausa, "En pausa · Chunker"), sin tiempo ni parpadeo.
- C13: "Atrás" del navegador durante el pomodoro = pausa.
- B4: vocabulario. "Pantalla final" para el final de toda sesión; "cierre" solo para el de Trabajo.
- C5/C6/C11: un parámetro de regreso nuevo (`returnTo`, hoy no existe) validado como ruta interna. "Volver" desde crear tarjetas, "Guardar y siguiente" en reportadas y los recordatorios con destino.
- N1 (hallazgo de la medición): resolver un pomodoro pendiente borra el estado guardado; antes reaparecía una pausa fantasma de una sesión ya cerrada.

**Proceso:** medición "antes" de T1–T15 (escritorio) + revisión heurística de Nielsen al inicio; medición "después" y documentación al final.

**Fuera:** C2 "otra ronda con los mismos temas y tamaño" (a BACKLOG, prioridad alta), D10 móvil (a BACKLOG, con la idea de un Chunker instalable y sincronizado), D5 atajos nuevos (descartado; los atajos del repaso que ya existen no se tocan), C3, "Saltar descanso", el tiempo en la pestaña y el aviso de "listo para aprobar".

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `ai-tutor-review`: el panel de reportadas une las tres fuentes y cuenta "Otra vez"; el prompt de exportación de ronda sigue el protocolo de tutor; guía después de copiar.
- `review-session`: deshacer la calificación; pantalla final del repaso y repaso vacío; adelantar tarjetas como excepción.
- `practice-card-selection`: mapa de tarjetas con 7 estados, vista por tema, orden por fallas y leyenda.
- `study-phases`: "No me acuerdo" en la práctica.
- `guided-closure`: pantalla final común y regla de su acción principal.
- `subject-study-ui`: la acción principal del tablero se elige por prioridad, con avisos.
- `app-navigation`: "Más" agrupado sin Intercalar; `/intercalar` redirige; `returnTo` validado.
- `pomodoro`: ciclo con el descanso vencido se completa; "Atrás" pausa; indicador en la pestaña; incompletas etiquetadas en la bitácora.

## Impact

- Backend: `StudyService`/`StudyRepository` (panel y conteo de fallas con `ReviewLog`), un endpoint para deshacer la calificación, el estado en el DTO de bitácora, `RoundEvaluationPrompt`, el conteo de estados por tarjeta (aciertos, días distintos, último resultado) para el mapa.
- Frontend: `DashboardPage`, `ReviewPage`, `RoundsPage` y `CardPicker`, `StudyPage` (pantalla final del pomodoro), `SubjectPage`, `LibraryPage`, `BanksPage`, `AppNavigation`, `App.tsx` (redirección), un componente de pantalla final y un validador de `returnTo` compartidos, `MethodologyPage` (estados de tarjeta).
- Sin migraciones de BD. Sin librerías nuevas. Sin cambios en `CONTRATO-PUENTE.md` (si el `motivo` del puente apunta a `/intercalar`, la redirección lo cubre; si no alcanza, se para y se negocia).
- Docs: `CONCEPTOS.md` (desde D-68), `ESTADO-DEL-SISTEMA.md`, `SUGERENCIAS-FLUJOS.md`, `BACKLOG.md`.
