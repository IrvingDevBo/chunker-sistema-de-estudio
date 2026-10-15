# Proposal

## Why

Hoy no existe una configuración de verificación de primera clase: cada verificación final (API + navegador) se arma a mano con variables de entorno y un puerto alterno (`ConnectionStrings__Default="…test.db" … --urls http://localhost:5226`, ver `COMANDOS.md`). Es frágil y un descuido apunta a la base real (`C:\chunker\chunker.db`), justo lo que la regla *Datos de prueba* de `CLAUDE.md` prohíbe. Como esta es una fundación que protege los datos en toda verificación futura, va antes que cualquier feature nueva.

## What Changes

- Se introduce un **entorno `Testing` dedicado** (`ASPNETCORE_ENVIRONMENT=Testing`) con su `appsettings.Testing.json`: cadena de conexión a una **base descartable** (fuera de la ruta real y de la de desarrollo) y puerto alterno (`5226`), de modo que verificar sea **un solo comando repetible**, sin recordar variables de entorno.
- Se agrega un **launch profile `test`** que fija ese entorno, para arrancar la verificación con un comando único (`dotnet run … --launch-profile test`).
- **Guard de seguridad por código**: al arrancar en entorno `Testing`, el backend **se niega a iniciar** (falla ruidosamente) si la cadena de conexión resuelve a la base real o a la de desarrollo. La aislación queda **forzada**, no confiada a la convención.
- Se documenta en `COMANDOS.md`/`ESTADO-DEL-SISTEMA.md` la verificación con el nuevo entorno como la vía oficial, y se deja anotada la trampa del proxy de Vite (apunta fijo a `:5225`): la verificación con navegador usa el modo unificado en `:5226`.
- La base descartable queda **gitignored** y se puede borrar entre corridas sin perder nada.

## Capabilities

### New Capabilities
- `testing-environment`: cómo el sistema se ejecuta en modo verificación de forma aislada — selección de entorno, base de datos descartable, puerto alterno y la garantía de que una verificación nunca toca la base real ni la de desarrollo.

### Modified Capabilities
<!-- Ninguna: no cambian requisitos de capacidades existentes. -->

## Impact

- **Backend (`Chunker.Api`)**: `Program.cs` (guard de arranque en entorno `Testing`); nuevo `appsettings.Testing.json`; `Properties/launchSettings.json` (perfil `test`).
- **Config/infra**: `.gitignore` (ruta de la base descartable); sin migraciones nuevas (no cambia el esquema).
- **Docs**: `COMANDOS.md`, `ESTADO-DEL-SISTEMA.md`, `BACKLOG.md` (cerrar el ítem P1.1).
- **Sin impacto** en el comportamiento de producción ni de desarrollo: el entorno `Testing` es nuevo y aislado; los entornos `Development` y `Production` quedan igual.
