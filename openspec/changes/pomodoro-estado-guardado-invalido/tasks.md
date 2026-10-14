# Tasks

Cadencia (CLAUDE.md): por cada slice de comportamiento, primero el test (rojo), luego el
código (verde). Un commit por tarea al aprobarla. La verificación ejecutando (navegador)
es una sola, al final (tarea 3.1).

Desvío explícito: el fallback de `StudyPage` y el descarte visible son comportamiento de
pantalla. No tienen test unitario en este change (ver design.md, D3); se verifican en
navegador en la tarea 3.1.

## 0. Infraestructura de tests

- [x] 0.1 Agregar Vitest como devDependency del frontend y un script `test` en
  `frontend/package.json`. **Verificar:** `npm test` corre y termina sin error con cero
  tests (o con un smoke test trivial).

## 1. Validación del estado guardado (slice: forma del ciclo)

- [ ] 1.1 TEST ROJO: escribir tests de `esEstadoValido` y `parsearEstadoGuardado`
  (funciones aún no existen, así que fallan). Casos: ciclo con forma actual y `phase`
  `foco` → válido; `phase` desconocida → inválido; nombres de la versión anterior
  (`fase`, `subjectNombre`, `focoMin`) sin `phase` → inválido; JSON no parseable → `null`.
  **Verificar:** `npm test` falla por esas funciones, no por error de sintaxis.
- [ ] 1.2 Implementar `esEstadoValido` (chequea `phase` contra las fases conocidas y los
  campos mínimos de esa fase) y `parsearEstadoGuardado(raw)` (D2b). Hacer que
  `leerEstado` use `parsearEstadoGuardado` y borre la clave cuando devuelve `null`.
  **Verificar:** los tests de 1.1 pasan; `npm run build` compila.

## 2. Validación de la modalidad guardada (slice: preferencia de modo)

- [ ] 2.1 TEST ROJO: tests de `normalizarModo(raw)` (función aún no existe). Casos:
  `'Cronometro'` → `'Cronometro'`; `'Temporizador'` → `'Temporizador'`; valor no
  reconocido → `'Temporizador'`; `null` → `'Temporizador'`. **Verificar:** `npm test`
  falla por esa función, no por error de sintaxis.
- [ ] 2.2 Implementar `normalizarModo` (D4) y usarla en `SetupForm` en lugar del cast
  `as SessionMode ?? 'Temporizador'`. **Verificar:** los tests de 2.1 pasan; `npm run build`
  compila.

## 3. Fallback de la pantalla de estudio (slice: nunca vacía)

- [ ] 3.1 Implementar en `StudyPage`: si `estado.phase` no coincide con ninguna rama de
  render, mostrar `SetupForm` en vez del `<main>` vacío. **Verificar:** `npm run build`
  compila y `npm run lint` no reporta errores nuevos; la verificación de comportamiento
  queda en 4.1.

## 4. Verificación final (una sola, ejecutando)

- [ ] 4.1 Contra un backend aislado (base nueva en el scratchpad, nunca `:5225` ni la base
  real) y el frontend en un puerto de prueba: (a) cargar en `localStorage` un ciclo con la
  forma vieja (`fase`, `subjectNombre`…) y entrar a `/estudiar` → se ve el formulario de
  setup y la clave se borró; (b) crear un ciclo desde la app, recargar `/estudiar` → se
  restaura en su fase; (c) poner una modalidad basura en `chunker_modo_sesion` → el setup
  cae a Temporizador. Datos `[TEST]` y `*@test.local` solo en esa base; limpiar al cerrar.
  **Verificar:** capturas de (a), (b), (c) y consola sin errores de la app.
