# Design

## Context

Ver `proposal.md` — Why. El estado se lee en `readSavedState()`
([usePomodoroTimer.ts](../../../frontend/src/features/pomodoro/hooks/usePomodoroTimer.ts)),
que hoy solo rellena `mode` e `isWork` y devuelve el objeto aunque la forma sea vieja.
`StudyPage` decide qué renderizar por `estado.phase`; si ninguna rama coincide, cae en un
`<main>` vacío ([StudyPage.tsx](../../../frontend/src/features/pomodoro/pages/StudyPage.tsx)).

## Goals / Non-Goals

- **Goal:** que un estado guardado con forma no reconocida se descarte al leerlo, y que
  la página nunca quede vacía aunque llegue un estado raro a memoria.
- **Non-Goal:** migrar ciclos antiguos (ver decisión abierta 1 en proposal).
- **Non-Goal:** tocar el backend ni la sesión registrada en él.

## Decisions

### D1 — La validación vive en `readSavedState`, como función pura

`readSavedState` valida la forma y devuelve `null` si no es válida (y borra la clave).
- **Elegida:** una función pura `isValidSavedState(value: unknown): value is PomodoroState`
  que chequea `phase` contra la lista de fases conocidas y los campos mínimos de esa
  fase. `readSavedState` la usa antes de devolver.
- **Alternativa A — validar solo `phase`:** más simple, pero un estado con `phase`
  correcta y campos viejos (p. ej. sin `subjectName`) seguiría rompiendo el render.
  Rechazada.
- **Alternativa B — esquema con una librería (zod):** agrega una dependencia de
  runtime para una validación de dos campos. Rechazada por costo.

### D2 — Defensa en `StudyPage`, no solo en la lectura

Si la fase en memoria no coincide con ninguna rama, `StudyPage` muestra `SetupForm`.
Es la red de seguridad: `readSavedState` evita el caso habitual; esto evita la pantalla
vacía si aparece un estado inválido por otra vía.

### D2b — Lectura separada del efecto (función pura)

`readSavedState` mezcla dos cosas: leer `localStorage` y decidir si el valor sirve. Para
testear la decisión sin navegador, se extrae `parseSavedState(raw: string | null)`:
función pura que devuelve el ciclo o `null` (JSON inválido o forma no reconocida), sin
tocar el storage. `readSavedState` queda como un envoltorio que lee, llama a la función pura
y borra la clave si devolvió `null`.

### D3 — Vitest como runner de tests del frontend (confirmado)

Se agrega Vitest como devDependency con un script `test`. Se testean las funciones
puras (`isValidSavedState`, `parseSavedState`, `normalizeMode`) con tests que nacen
en rojo. La pantalla (fallback de `StudyPage` y descarte visible) no tiene test unitario:
se verifica en navegador con base aislada, y se marca como desvío del TDD en tasks.md.

### D4 — Validar la modalidad guardada (mismo patrón, misma feature)

`SetupForm` lee `chunker_modo_sesion` con `as SessionMode ?? 'Temporizador'`; el `??`
solo atrapa `null`, así que un valor no reconocido pasa igual y se arrastra a la sesión.
Se extrae `normalizeMode(raw: string | null): SessionMode` (función pura): devuelve el
valor si es una modalidad conocida, y `'Temporizador'` en otro caso. `SetupForm` la usa
en lugar del cast. `chunker_user` tiene el mismo patrón pero es otra capacidad y no tiene
bug vivo (campos no renombrados): queda fuera, como dice el proposal.

## Risks / Trade-offs

- [Se pierde el ciclo en curso de un navegador con forma vieja] → aceptado (decisión
  abierta 1). Costo bajo: es un ciclo a medias de un navegador.
- [Vitest agrega una devDependency] → solo afecta al build de tests, no al bundle de
  producción. Si se prefiere cero dependencias, D3 cae a verificación en navegador.

## Open Questions

- **Caducidad del ciclo restaurado.** Un ciclo con forma actual pero `phaseStartMs` de
  hace días es válido y se reanuda; en una fase de cuenta atrás auto-avanzaría. Pendiente
  decidir si se descarta por antigüedad. No bloquea el resto del change: hoy se reanuda.
