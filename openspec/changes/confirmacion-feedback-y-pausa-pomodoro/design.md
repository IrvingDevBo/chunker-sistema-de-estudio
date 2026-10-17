# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante:

- **Confirmaciones:** 9 `window.confirm` dispersos; no hay componente de modal propio.
- **Formularios:** el patrón "el botón apagado dice qué falta" ya existe en `CierrePhase`
  ("Marca si lo lograste para continuar"); se generaliza, no se inventa.
- **Pomodoro:** el ciclo en curso se guarda en `localStorage` (`savedState.ts`); el backend
  solo tiene `POST /pomodoros` (crear) y `POST /pomodoros/{id}/complete`. **No hay endpoint
  de cancelar:** cancelar hoy borra el `localStorage` y navega, dejando la sesión del backend
  con `CompletedAt = null` para siempre. `PomodoroSession` distingue únicamente
  `CompletedAt` nulo ("a medias", indistinguible de cancelada) vs. con fecha ("completo").
  Esto hace imposible saber, al volver, que había un bloque a medio cerrar.

## Goals / Non-Goals

**Goals:**
- Que el servidor sea la **fuente de verdad** del ciclo de vida de un pomodoro, para que un
  pendiente de cierre sobreviva a recargar, reloguear o caerse el servidor.
- Mantener el compromiso del Pomodoro (LHTL): pausar tiene límite; terminar no premia el
  escape pero tampoco castiga tirando lo hecho.

**Non-Goals:**
- No se reconstruye el historial de las sesiones viejas a medias (quedan como cerradas).
- No se agregan estadísticas de pausa ni de interrupciones.
- No se cambia `CONTRATO-PUENTE.md`: el puente lee repasos/sugerencias, no el ciclo de vida
  del pomodoro (a verificar en tareas que las métricas sigan contando igual).

## Decisions

### D1 — Estado explícito en `PomodoroSession` (reemplaza el binario `CompletedAt`)

Se agrega un enum `Status` a `PomodoroSession`: `EnCurso`, `Pausado`, `PendienteDeCierre`,
`Completo`, `Incompleto`, `Cancelado`. `CompletedAt` se conserva como marca de tiempo del
cierre, pero el **estado** deja de derivarse de él.

- **Por qué:** sin estado explícito no se puede distinguir "a medias recuperable" de
  "cancelada" ni marcar "incompleto".
- **Alternativa descartada:** seguir con `CompletedAt` + banderas sueltas → combinaciones
  inválidas difíciles de validar.

### D2 — Backfill de la migración: las sesiones viejas NO reabren un pendiente

La migración mapea: `CompletedAt != null` → `Completo`; `CompletedAt == null` → `Cancelado`
(histórico, cerrado). **Ninguna sesión vieja queda `PendienteDeCierre`.**

- **Por qué (riesgo real):** sin esto, al desplegar, cada sesión a medias del pasado
  reaparecería como un pendiente que el usuario tendría que resolver — un muro de pendientes
  falsos que bloquearía estudiar. El mismo tipo de trampa que el backfill de la aprobación de
  tarjetas (`20261017013413_AprobacionDeTarjetaConBackfill`) ya resolvió para su caso.

### D3 — El límite de pausa se evalúa contra el reloj del servidor

Al pausar se guarda `PausedAt` (servidor). El límite (constante única, **10 min** por
defecto) se evalúa **al volver**: si `ahora - PausedAt > límite`, el bloque pasa a
`PendienteDeCierre`. El cliente puede mostrar una cuenta regresiva, pero el servidor decide.

- **Por qué:** así el límite también atrapa el caso "cerré la pestaña / se cortó la luz",
  no solo "dejé la pantalla abierta". Un timer solo en el cliente no sobreviviría a eso.
- **LHTL:** el límite es el anti-"snooze infinito"; mantiene vivo el compromiso del bloque.

### D4 — Tres salidas con significados distintos

`Pausar` (suave, reanudable, con límite) · `Terminar/emergencia` (→ `PendienteDeCierre`,
conserva el foco hecho) · `Cancelar` (el actual: descarta el bloque, `Cancelado`). Cancelar
se mantiene para el descarte deliberado; es la única destructiva de las tres.

### D5 — Al entrar a estudiar, el servidor manda

`/estudiar` consulta al servidor si hay una sesión `EnCurso`/`Pausado`/`PendienteDeCierre`
(endpoint nuevo, p. ej. `GET /pomodoros/pendiente`). Si hay `PendienteDecierre`, se obliga a
resolverlo (crear nota o cerrar sin nota → `Incompleto`) y **no deja empezar otro**. El
`localStorage` queda como caché de UX (fase/reloj para reanudar fluido), subordinado al
servidor; las reglas existentes de validar/descartar el estado guardado se mantienen.

### D6 — Endpoints nuevos

`POST /pomodoros/{id}/pause`, `POST /pomodoros/{id}/resume`, `POST /pomodoros/{id}/terminate`
(→ pendiente), `GET /pomodoros/pendiente`. El cierre del pendiente reusa el flujo de nota
existente; "cerrar sin nota" marca `Incompleto` vía `complete` con una señal, o un endpoint
`.../close-without-note` (a decidir en la tarea, sin cambiar la spec).

### D8 — Consistencia visual: reusar el sistema de diseño, no inventar

El `ConfirmDialog` reusa el patrón de modal que ya existe (`.peek-backdrop` + `.peek-modal`,
`role="dialog"`, `aria-modal`, Escape y clic afuera que cierran), y los tokens de color
(`--accent`, `--surface`, `--danger`). La variante destructiva usa `--danger` en **rojo
persistente**, NO la clase `button.ghost.danger` actual (que solo se tiñe en `:hover`,
el defecto que `DISENO.md` marcó: "la intención destructiva es invisible"). Las salidas
nuevas del pomodoro usan los estilos de botón existentes (Cancelar = destructivo; Pausar y
Terminar = estilos normales/ghost), sin tokens nuevos. El grupo C (asteriscos, unidad
"minutos", etiqueta "Color") es solo texto con los tokens actuales.

- **Por qué:** la paleta (teal `--accent`, estados `--danger`/`--amber`/`--green`/`--info`,
  modo claro/oscuro) ya está fijada en `index.css`; el change no la toca, solo la consume.

### D7 — "Incompleto" no cuenta como bloque logrado

Un bloque `Incompleto` conserva su tiempo de foco medido pero **no** cuenta como ciclo
completo en rachas/métricas (igual que hoy `CompletedAt=null` no cuenta). Verificar que las
consultas de métricas y del puente sigan filtrando por "completo" y no por "existe la fila".

## Risks / Trade-offs

- **Migración mal calibrada reabre pendientes falsos** → D2: las viejas a medias van a
  `Cancelado`, nunca a `PendienteDeCierre`. Verificar contra la base de prueba aislada.
- **Desfase cliente/servidor en el límite de pausa** → D3: el servidor es la verdad; el
  cliente solo muestra. Si difieren, gana el servidor al volver.
- **Doble fuente (localStorage + servidor) se contradice** → D5: el servidor manda; el
  `localStorage` es caché y se descarta si no coincide con el pendiente del servidor.
- **Romper métricas/puente con el campo nuevo** → D7: el `Status` es aditivo; las consultas
  se ajustan para leer `Status == Completo` donde antes miraban `CompletedAt != null`.

## Migration Plan

1. Migración EF Core: agrega `Status` (y `PausedAt` nullable) con backfill D2.
2. Desplegar backend; verificar en base aislada que ninguna sesión histórica quedó
   `PendienteDeCierre`.
3. Frontend consume los endpoints nuevos; `localStorage` pasa a caché subordinada.
- **Rollback:** el `Status` es additivo y `CompletedAt` se conserva, así que revertir el
  frontend deja el backend funcional con la semántica vieja (deriva de `CompletedAt`).
