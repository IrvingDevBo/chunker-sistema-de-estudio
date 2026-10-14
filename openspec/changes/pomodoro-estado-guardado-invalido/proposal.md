# Proposal

## Why

El estado del ciclo de estudio se guarda en `localStorage` (clave `chunker_pomodoro`)
para sobrevivir a un F5. Al pasar el frontend a nombres en inglés (`6454005`), los
ciclos guardados con la forma anterior (`fase`, `subjectNombre`, `focoMin`,
`completados`…) dejaron de tener los campos que el código espera. `StudyPage` los
toma como un ciclo en curso, no encuentra ninguna fase conocida y renderiza un
`<main>` vacío: la pantalla queda en el fondo oscuro, sin formulario y sin mensaje.
Hoy la única salida es borrar la clave a mano en DevTools. Lo ve cualquiera que
tuviera un ciclo a medias al momento del refactor.

## What Changes

- Al leer el estado persistido, se valida su forma: `phase` debe ser una de las fases
  conocidas y deben estar los campos mínimos que cada fase usa. Si no cumple, se
  descarta (se borra la clave) y `StudyPage` muestra el formulario de setup.
- `StudyPage` nunca renderiza una pantalla vacía: si no reconoce la fase, cae al
  formulario de setup en vez de a un `<main>` sin contenido.
- Los ciclos guardados con la forma anterior **se descartan, no se migran**
  (decisión por defecto; ver Decisiones abiertas).
- Los ciclos guardados con la forma actual siguen funcionando igual: sin regresión en
  foco, notas, descanso ni cierre.
- La preferencia de modo guardada (`chunker_modo_sesion`) se valida al leerla: si el
  valor no es una modalidad conocida, se usa la modalidad por defecto. Es el mismo patrón
  de cast sin validar, dentro de la misma feature, y se endurece acá.
- **Fuera de alcance:** la sesión que quedó abierta en el backend (`e23fd23c-…`) no se
  completa ni se borra automáticamente. Es un dato de la base del servicio y se decide
  aparte.
- **Fuera de alcance:** la sesión persistida del usuario (`chunker_user`, en la capacidad
  de sesión/auth) tiene el mismo patrón de cast sin validar, pero sus campos NO se
  renombraron en el refactor a inglés, así que no hay bug vivo hoy. Es otra capacidad: va
  como change aparte o ítem de backlog, no se mezcla acá.

## Capabilities

### New Capabilities
- `pomodoro`: el ciclo de estudio (foco, notas, descanso sin pantalla, cierre) y su
  estado persistido en el navegador: qué se restaura al volver a la página y qué se
  descarta.

### Modified Capabilities
<!-- Ninguna: la capacidad es nueva. -->

## Impact

- **Frontend, comportamiento:**
  `frontend/src/features/pomodoro/hooks/usePomodoroTimer.ts` (`leerEstado`: validación y
  descarte), `frontend/src/features/pomodoro/pages/StudyPage.tsx` (fallback a setup si la
  fase no es reconocida), `frontend/src/features/pomodoro/types.ts` (si hace falta una
  lista de fases válidas compartida), `frontend/src/features/pomodoro/components/SetupForm.tsx`
  (validar la modalidad guardada en vez del cast directo).
- **Backend:** ninguno. La API `/api/pomodoros` y sus contratos no cambian.
- **Tests:** el frontend no tiene runner de tests. Se agrega Vitest (decisión confirmada)
  para testear la validación como función pura con tests en rojo antes del código.
- **Datos:** la clave `chunker_pomodoro` del navegador se borra si tiene forma inválida.
  No toca tablas de la base.

## Decisiones tomadas

1. **Ciclos con forma anterior: descartar, no migrar.** Un ciclo a medias de hace
   semanas no vale migrarlo, y la migración agrega código que se retira después. Costo:
   se pierde el ciclo en curso de ese navegador.
2. **Test runner: Vitest.** Se agrega como devDependency con un script `test`; se
   testean las funciones puras de validación con tests en rojo antes del código.

## Decisiones abiertas

1. **¿Caducidad del ciclo restaurado?** Un estado con la forma actual pero con
   `phaseStartMs` de hace días es válido y hoy se restauraría; al entrar, una fase de
   cuenta atrás tendría el tiempo agotado y auto-avanzaría. No crashea. Pendiente decidir
   si un ciclo más viejo que cierto umbral se descarta en vez de reanudarse. Es decisión
   de producto; mientras no se resuelva, el comportamiento es el actual (se reanuda).
