# Tasks

## 1. Backend — persistir el origen al crear la nota

- [ ] 1.1 (ROJO) Test de creación de nota: crear una nota con `pomodoroSessionId` válido la deja asociada a esa sesión; crearla sin el campo (o con un id inexistente) la deja en `null`. Verifica que el test falla antes de implementar.
- [ ] 1.2 (VERDE) Agregar `Note.PomodoroSessionId` (`Guid?`) con navegación opcional a `PomodoroSession` y config EF Core con FK `ON DELETE SET NULL`; generar la migración (columna nullable, SIN backfill); el endpoint/servicio de creación acepta `pomodoroSessionId` opcional y lo ignora (deja `null`) si no referencia una sesión existente. Verifica que 1.1 pasa en verde.

## 2. Backend — exponer el origen al leer la nota

- [ ] 2.1 (ROJO) Test del DTO/proyección de lectura: una nota con sesión expone la fecha de la sesión y el nombre del tema; una nota sin sesión expone origen vacío; una nota cuya sesión tiene el tema ya inexistente cae a solo la fecha. Verifica que el test falla antes de implementar.
- [ ] 2.2 (VERDE) Resolver el origen en el backend al leer la nota (join a `PomodoroSession` y `Topic`), exponiéndolo ya armado en el DTO de lectura (fecha + tema, o nada). NO exponer minutos ni duración. Verifica que 2.1 pasa en verde.

## 3. Frontend — enviar y mostrar el origen

- [ ] 3.1 (ROJO) Test de `NotesPhase`: al guardar la nota, `notesService.create` recibe `pomodoroSessionId: estado.sessionId`. Verifica que el test falla antes de implementar.
- [ ] 3.2 (VERDE) `NotesPhase.tsx` pasa `estado.sessionId` en el `create`; tipar el campo opcional en `notesService`; las demás vías de creación no lo envían. Verifica que 3.1 pasa en verde.
- [ ] 3.3 (ROJO) Test de la vista de nota: con origen de pomodoro muestra "Creada en un pomodoro del {fecha} ({tema})"; sin origen muestra "Creada sin pomodoro"; nunca muestra minutos. Verifica que el test falla antes de implementar.
- [ ] 3.4 (VERDE) Renderizar la línea de origen en la vista de nota (`NoteDetail` / Biblioteca) a partir del DTO. Verifica que 3.3 pasa en verde.
- [ ] 3.5 (RIDER deuda cosmética #7) Renombrar a inglés SOLO los identificadores locales en español que estas ediciones ya tocan en los archivos modificados (p. ej. en `NotesPhase`/vista de nota); no renombrar módulos fuera del alcance de este change. Verifica que la build y los tests tocados siguen en verde.

## 4. Verificación final (API + navegador, única)

- [ ] 4.1 Verificación única contra la base de prueba AISLADA (datos `*@test.local`, materia/temas con prefijo `[TEST]`, limpiar al cerrar): (a) crear una nota en un pomodoro `[TEST]` y confirmar el badge con fecha + tema; (b) crear una nota a mano en la Biblioteca y confirmar "Creada sin pomodoro"; (c) una nota preexistente muestra "Creada sin pomodoro". Nunca tocar la base real.
