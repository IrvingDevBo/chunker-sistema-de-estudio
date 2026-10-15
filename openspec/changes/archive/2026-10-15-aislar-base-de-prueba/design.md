# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante:

- La selección de configuración ya es por `ASPNETCORE_ENVIRONMENT`: `Development` (launch profile `http`/`https`) y `Production` (Servicio de Windows). `appsettings.Production.json` fija la base real `Data Source=C:\chunker\chunker.db`; `appsettings.json` trae la relativa `Data Source=chunker.db` (en dev cae junto al binario).
- El `ContentRootPath` es `AppContext.BaseDirectory` (carpeta del exe/bin), así que una cadena relativa resuelve junto al binario que corre (`Program.cs`).
- Migraciones automáticas al arrancar: `AsegurarDirectorioSqlite(...)` + `db.Database.Migrate()` crean la base si falta (`Program.cs`).
- Las verificaciones se hacen hoy a mano con `ConnectionStrings__Default=…` y `--urls http://localhost:5226` (`COMANDOS.md`). El proxy de Vite apunta fijo a `:5225`.

## Goals / Non-Goals

**Goals:**
- Un entorno `Testing` que haga la aislación (base descartable + puerto alterno) **por configuración fija**, verificable con un comando único.
- Que la aislación esté **forzada por código**: imposible arrancar en `Testing` contra la base real o la de desarrollo.
- Cero cambios de comportamiento en `Development` y `Production`.

**Non-Goals:**
- Tocar el proxy de Vite ni hacer seguro `vite dev` (la verificación con navegador usa el modo unificado en `:5226`).
- Sembrar datos de prueba (`*@test.local`, `[TEST]`) — eso es otra regla, no esta fase.
- Cambiar el esquema de la base (no hay migraciones nuevas).

## Decisions

### 1. Entorno `Testing` dedicado (vs. formalizar env-var + script)
Se agrega `appsettings.Testing.json` y un launch profile `test` (`ASPNETCORE_ENVIRONMENT=Testing`, `applicationUrl=http://localhost:5226`). ASP.NET ya compone `appsettings.{Environment}.json` sobre `appsettings.json`, así que es **aditivo** y no toca Dev/Prod. Verificar pasa a ser `dotnet run --project backend/Chunker.Api --launch-profile test`, sin recordar variables. Alternativa descartada: encapsular el env-var + `--urls` en un script — sigue dependiendo de pasar la cadena correcta y es más fácil de saltearse.

### 2. Base descartable: ruta relativa propia
`appsettings.Testing.json` fija `Data Source=chunker-test.db` (relativa → cae junto al binario de `dotnet run`, carpeta `bin` regenerable). Es un archivo distinto de la `chunker.db` de dev y nunca es la ruta real absoluta. Se puede borrar entre corridas; las migraciones la recrean. Se ignora en `.gitignore`. Alternativa descartada: `%TEMP%` — `appsettings` no expande variables de entorno, obligaría a una ruta absoluta por máquina.

### 3. Guard de arranque en `Testing`
En `Program.cs`, **antes** de `AsegurarDirectorioSqlite`/`Migrate`, si `app.Environment.EnvironmentName == "Testing"` se inspecciona el `Data Source` resuelto y se **lanza excepción (no arranca)** si: (a) es una ruta absoluta bajo la carpeta de datos real (`C:\chunker`), o (b) su nombre de archivo es `chunker.db` (la base de dev/relativa por defecto). Así, aunque alguien sobreescriba la cadena, no se puede verificar contra datos reales. Fuera de `Testing` el guard no interviene. Es análogo al fail-fast que ya existe para la sección `Jwt` ausente.

### 4. Reúso de la mecánica existente
El guard reutiliza el mismo parseo de `Data Source=` que ya tiene `AsegurarDirectorioSqlite`; el puerto se fija por el profile igual que hoy. No se introduce ninguna dependencia nueva.

## Risks / Trade-offs

- **Alguien corre `Development` en vez de `test` al verificar** → la base de dev (`chunker.db` en `bin`) ya está separada de la real (`C:\chunker\chunker.db`), así que no se corrompe la real; el guard protege específicamente a `Testing`. Mitigación: documentar el profile `test` como la vía oficial.
- **El guard bloquea un caso legítimo** (p. ej. querer una base de prueba llamada `chunker.db`) → se evita usando un nombre distinto (`chunker-test.db`); el mensaje de error lo explica.
- **Ruta relativa en `bin` es poco visible** → se documenta dónde queda y que es seguro borrarla; `.gitignore` evita commitearla.

## Migration Plan

- Puramente aditivo: nuevos `appsettings.Testing.json`, profile `test`, guard en `Program.cs`, línea en `.gitignore`. Sin migración de datos ni de esquema.
- Rollback: borrar los archivos/entradas nuevos y el bloque del guard; Dev/Prod quedan como estaban.
