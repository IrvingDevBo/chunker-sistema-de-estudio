# Tasks

## 1. Guard de aislación (TDD — función pura)

- [x] 1.1 Escribir en ROJO los tests del guard como función pura (en `Chunker.Tests`, precedente `BreakCalculatorTests`): rechaza una ruta bajo la carpeta de datos real (`C:\chunker\chunker.db`), rechaza el nombre de archivo `chunker.db` (base de dev/relativa por defecto), acepta `chunker-test.db`, y NO interviene cuando el entorno no es `Testing`. Verificar que fallan a compilar/ejecutar porque la función aún no existe.
- [x] 1.2 Implementar la función pura del guard (predicado "esta cadena apunta a una base protegida") hasta que los tests de 1.1 pasen en VERDE. Reutilizar el mismo parseo de `Data Source=` que ya usa `AsegurarDirectorioSqlite`.
- [x] 1.3 Llamar al guard en `Program.cs` antes de `AsegurarDirectorioSqlite`/`Migrate`, solo cuando `app.Environment.EnvironmentName == "Testing"`, lanzando excepción con mensaje claro (análogo al fail-fast de la sección `Jwt`). Verificar por revisión de código que se invoca ANTES de crear/migrar la base; el arranque real se comprueba en el grupo 4.

## 2. Configuración del entorno `Testing`

- [x] 2.1 Crear `backend/Chunker.Api/appsettings.Testing.json` con `ConnectionStrings:Default = Data Source=chunker-test.db` y `Urls = http://localhost:5226`. Verificar que es JSON válido y que solo sobreescribe esas claves (JWT/logging se heredan de `appsettings.json`).
- [x] 2.2 Agregar un launch profile `test` en `Properties/launchSettings.json` (`ASPNETCORE_ENVIRONMENT=Testing`, `applicationUrl=http://localhost:5226`, `launchBrowser=false`). Verificar que `dotnet run --project backend/Chunker.Api --launch-profile test` selecciona el entorno `Testing`.
- [x] 2.3 Agregar `chunker-test.db` (y sus `-wal`/`-shm`) a `.gitignore`. Verificar que tras una corrida `git status` no muestra la base descartable.

## 3. Documentación

- [x] 3.1 Documentar en `COMANDOS.md` y `ESTADO-DEL-SISTEMA.md` la verificación con el profile `test` como la vía oficial (comando único, base descartable en `:5226`) y dejar anotada la trampa del proxy de Vite (fijo a `:5225` → la verificación con navegador usa el modo unificado en `:5226`). Verificar que el comando documentado corre tal cual.
- [x] 3.2 Cerrar el ítem P1.1 ("base de prueba separada de la real") en `BACKLOG.md`. Verificar que ya no figura como pendiente.

## 4. Verificación integral (una sola, API + navegador)

- [x] 4.1 Levantar en modo unificado (`build-web.ps1` + backend sirviendo `wwwroot`) con `--launch-profile test` en `:5226` y confirmar los escenarios de la spec: (a) arranca usando `chunker-test.db` sin tocar `chunker.db` ni `C:\chunker\chunker.db`; (b) borrar `chunker-test.db` y re-arrancar la recrea vacía; (c) forzar la cadena a la base real en `Testing` aborta el arranque con mensaje claro; (d) `Development` y `Production` arrancan como antes. Toda la verificación contra la base descartable, nunca la real.
