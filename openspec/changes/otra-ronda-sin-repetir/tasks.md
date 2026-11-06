# Tasks

Reglas para todas las tareas:
- Cada slice: primero el test en ROJO (correrlo y ver que falla por la razón esperada), luego el código en VERDE. xUnit en `backend/Chunker.Tests`; Vitest + Testing Library junto al componente (`*.test.tsx`). Títulos de tests en español.
- Nombres, textos visibles y decisiones están fijados en `design.md` (decisiones 1–6). Copiarlos tal cual. Si algo no coincide con el código real, PARAR y avisar.
- DTOs: el campo nuevo SOLO como parámetro opcional al final.
- Comandos: backend `dotnet test backend/Chunker.Tests`; frontend `npm test` dentro de `frontend/`.
- Datos de prueba con prefijo `[TEST]`, siempre en una BD aislada. Nunca tocar `C:\chunker\chunker.db`, `test@test.com` ni la materia real.

## 1. Test intermitente de NotePomodoroOrigin

- [x] 1.1 En `backend/Chunker.Tests/NotePomodoroOriginTests.cs`, el test `GetNota_Con_Sesion_Cuyo_Tema_Ya_No_Existe_Expone_Solo_La_Fecha` siembra con su propio scope: abrir conexión → `PRAGMA foreign_keys = OFF` → `SaveChangesAsync` → `PRAGMA foreign_keys = ON` en `finally` (design, decisión 6). Es caracterización: nace en verde. Verificar: `dotnet test backend/Chunker.Tests --filter NotePomodoroOriginTests` pasa 5 corridas seguidas, y la suite completa del backend pasa.
- [x] 1.2 En `BACKLOG.md`, quitar el ítem 1c y el hueco "`PRAGMA foreign_keys = OFF` sin restaurar" (resueltos; los otros 3 archivos no eran culpables: usan su propia `:memory:`). Verificar: no queda ninguna mención en el backlog.

## 2. Backend: excluir tarjetas al crear una ronda

- [x] 2.1 Test en rojo (`backend/Chunker.Tests/RoundExcludeCardsEndpointTests.cs`), contra `POST /api/rondas`: tema `[TEST]` con 25 tarjetas; ronda de tamaño 10 sin exclusión = las 10 primeras de la cola; con `excludeCardIds` = esas 10 → las 10 siguientes en el mismo orden; excluyendo 20 → ronda de 5; excluyendo las 25 → 409 con "Ya recorriste todas las tarjetas de estos temas." y sin ronda creada; dos temas excluyendo algunas → el intercalado sigue alternando (spec "Excluir tarjetas al crear una ronda por temas"). Verificar: falla.
- [x] 2.2 Agregar `List<Guid>? ExcludeCardIds = null` al final de `CreateRoundDto` y el filtro + `ConflictException` en `RoundService.CrearAsync` antes de `Seleccionar` (design, decisión 1). Verificar: 2.1 pasa y `RoundSelectionEndpointTests` / `RoundRepetirEndpointTests` siguen en verde.

## 3. Frontend: "Otra ronda" en la pantalla final

- [x] 3.1 Agregar `excludeCardIds?: string[]` a `CreateRound` y `'Seleccion'` a `RoundMode` en `frontend/src/features/rounds/types.ts` si falta (sin cambiar lo existente). Verificar: `npm run build` (tsc) sin errores.
- [x] 3.2 Test en rojo (`RoundsPage.otraRonda.test.tsx`): al cerrar una ronda por temas con 30 tarjetas en el tema y 15 vistas, la pantalla final muestra el secundario "Otra ronda · 15 sin ver"; al pulsarlo se llama a `roundsService.create` con los mismos `topicIds`, el mismo `size` y `excludeCardIds` = las 15 vistas; en la tercera ronda `excludeCardIds` incluye las de la primera y la segunda; no aparece en una ronda Turbo ni en una armada eligiendo tarjetas (spec "Otra ronda sin repetir tarjetas"). Verificar: falla.
- [x] 3.3 Implementar en `RoundsPage.tsx` el estado de la cadena, su inicio, su descarte al volver a la configuración o al elegir tarjetas, y el botón secundario (design, decisiones 2–4). Verificar: 3.2 pasa y `RoundsPage.pantallaFinal.test.tsx` / `RoundsPage.practicarDeNuevo.test.tsx` siguen en verde.
- [x] 3.4 Test en rojo (mismo archivo): con 5 sin ver y tamaño 15, la ronda nueva muestra "Quedan 5 sin ver"; al cerrar la ronda que agotó la cadena, no hay "Otra ronda" y se ve "Ya recorriste todas las tarjetas de estos temas"; si `create` responde 409, se muestra ese mismo estado en lugar de un error (specs "Ronda corta…" y "Fin de la cadena"). Verificar: falla.
- [x] 3.5 Implementar el aviso de ronda corta, el fin de la cadena y la intercepción del 409 (design, decisiones 3 y 5). Verificar: 3.4 pasa; `npm test` completo en verde.

## 4. Verificación y documentación

- [x] 4.1 Verificación única (API + navegador) con BD aislada y datos `[TEST]`: tema con 20 tarjetas, tamaño 15 → ronda 1 (15) → "Otra ronda · 5 sin ver" → ronda corta de 5 sin repetir → pantalla final con "Ya recorriste todas…"; salir y volver a `/practicar` → los temas no vienen preseleccionados y la ronda se arma como siempre. Limpiar los datos `[TEST]` al terminar. Verificar: todo se cumple en el navegador.
- [x] 4.2 Docs: en `BACKLOG.md` quitar el ítem 1 (C2) y renumerar si hace falta; en `SUGERENCIAS-FLUJOS.md` marcar C2 como ✅ en la tabla de estado más reciente con la nota "Otra ronda · N sin ver, sin repetir en la cadena". Verificar: ambos archivos reflejan el cambio.

## Workflow follow-up

- Pasada de `tester` y `tutor` según el modo de ejecución elegido.
- Archivar el change tras la revisión de Irving.
