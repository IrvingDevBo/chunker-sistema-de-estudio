# 🚀 Instrucciones para Claude Code — Fase 5 de Chunker

> 📜 **Documento histórico.** Así se trabajaba en la etapa por fases y con PRDs (julio – octubre 2026), antes de adoptar specs + TDD con OpenSpec y subagentes. Se conserva como registro de esa etapa; el método actual está en [`CLAUDE.md`](CLAUDE.md).

> ## ✅ ESTADO DE EJECUCIÓN (actualizado 2026-07-14)
>
> **Este encargo ya se ejecutó casi por completo.** No re-implementar:
>
> | Sub-fase | Estado |
> |---|---|
> | Adelanto ruta relativa `/api` + proxy Vite | ✅ hecho |
> | 5.1 Refuerzo pedagógico | ✅ hecho y verificado |
> | 5.3 Planner nocturno | ✅ hecho y verificado |
> | 5.2 Recordatorios | ✅ hecho y verificado |
> | 5.6 Modo "siempre encendido" | ✅ hecho (código) — el usuario registró el Servicio de Windows |
> | 5.4 Práctica inteligente | ✅ hecho y verificado |
> | **5.5 FSRS + grafo** | 🔒 **NO iniciada** — sigue bloqueada por D-29/D-30 y falta de datos |
>
> **Decisiones resueltas:** D-27 (Feynman sin persistir), D-28 (toast WinRT/PowerShell, sin librería), D-31 (unificar en producción). **Siguen pendientes:** D-29 (librería FSRS) y D-30 (librería de grafo) — solo aplican a 5.5.
>
> El estado actual del sistema está en **`ESTADO-DEL-SISTEMA.md` (v0.5)**, que es la fuente de verdad. Este archivo queda como registro del encargo original.

---

> **Cómo usar este paquete:** coloca estos archivos en la raíz del repo de Chunker (o pásalos como contexto) y pide a Claude Code que lea PRIMERO este archivo, luego `ESTADO-DEL-SISTEMA.md`, y luego `PRD-FASE-5.md`. Trabaja una sub-fase a la vez.

---

## Archivos del paquete y su rol

| Archivo | Rol |
|---|---|
| `INSTRUCCIONES-CLAUDE-CODE.md` | Este archivo. Orden de trabajo, reglas y decisiones ya tomadas. |
| `ESTADO-DEL-SISTEMA.md` | Contexto completo del sistema tal como está construido (v0.4, Fases 0–4). **Fuente de verdad del estado actual.** |
| `PRD-FASE-5.md` | Especificación de todo lo que se va a construir (sub-fases 5.1 a 5.6). |
| `EVALUACION-PRINCIPIOS-LHTL.md` | Justificación pedagógica de cada feature (por qué existe cada cosa). Consultar al escribir los comentarios educativos del código. |
| `scripts/` | Scripts del modo "siempre encendido" (5.6), ya escritos. Copiarlos a `<repo>/scripts/` cuando se llegue a esa sub-fase; no reescribirlos, solo ajustar rutas/nombres si difieren del repo real. |

---

## Orden de trabajo (NO alterar sin consultar)

1. **Sub-fase 5.1** — Refuerzo pedagógico visible (microtextos, componente `<WhyBox>`, prompt Feynman en variante MÍNIMA sin migración).
2. **Sub-fase 5.3** — Planner nocturno.
3. **Sub-fases 5.2 + 5.6 juntas** — Recordatorios + modo "siempre encendido". Son dos mitades del mismo objetivo.
4. **Sub-fase 5.4** — Práctica inteligente (deliberada, interleaving, hard-start, anti-ilusión).
5. **Sub-fase 5.5** — NO iniciar. Requiere autorizaciones pendientes (D-29, D-30) y semanas de datos de uso.

**Regla de parada:** al terminar cada sub-fase, DETENERSE. Verificar ejecutando (backend por Swagger + frontend en navegador), actualizar la documentación, y esperar confirmación del usuario antes de continuar con la siguiente.

**Adelanto permitido desde ya (previo incluso a 5.1):** cambiar la API a ruta relativa — axios con `baseURL: "/api"` + proxy en `vite.config.ts` (`server: { proxy: { "/api": "http://localhost:5225" } }`). Es barato, no rompe el flujo actual y deja listo el terreno para 5.6.

---

## Reglas del proyecto (obligatorias, heredadas de las fases 0–4)

1. **Código como material de estudio:** todo código nuevo lleva comentarios que explican QUÉ concepto implementa (técnico y/o del curso *Learning How to Learn*) y POR QUÉ se usa. Consultar `EVALUACION-PRINCIPIOS-LHTL.md` para el fundamento pedagógico de cada feature.
2. **Pedir autorización ANTES de:** instalar librerías externas no aprobadas, cambiar el alcance, agregar features no especificadas en el PRD.
3. **Trabajo incremental con checkpoints:** cada sub-fase tiene su checklist en el PRD. Verificar EJECUTANDO (no solo compilando), incluido el navegador (Chrome y viewport móvil).
4. **Documentación aditiva:** al cerrar cada sub-fase, AGREGAR bloque "Novedades v0.5.x" a README.md, CONCEPTOS.md, ARQUITECTURA.md (con Mermaid si hay flujos nuevos) y COMANDOS.md. NUNCA borrar contenido previo.
5. **Datos de prueba:** emails `*@test.local`, notas con prefijo `[TEST]`. Limpiarlos al cerrar cada checkpoint. NUNCA tocar la cuenta real `test@test.com`.
6. **Regla de oro arquitectónica:** dependencias hacia adentro (`API → Infrastructure → Application → Domain`). `Domain` sin dependencias externas. Lógica de selección/ponderación/agenda en `Application`. `Program.cs` es el único composition root.

---

## Decisiones YA tomadas (no re-litigar)

- **D-27:** el prompt Feynman va en variante mínima (solo prompt en pantalla durante notas por voz, SIN campo nuevo en `Note`, SIN migración). Persistirlo se decidirá tras uso real.
- **D-31 (APROBADA):** en producción local, backend y frontend se unifican — el backend sirve el build de Vite desde `wwwroot`, API en ruta relativa `/api`, un solo proceso en `:5225`. En desarrollo siguen separados (Vite `:5173` con proxy). Registrar en CONCEPTOS.
- Recordatorios: el disparo será **server-side** (`BackgroundService` + Servicio de Windows, sub-fase 5.6c), no Notification API del navegador. El banner in-app queda como complemento visual cuando la web esté abierta.
- Los scripts de despliegue ya existen en `scripts/` (build-web.ps1, deploy.ps1, iniciar/detener-chunker.bat). Usarlos, no recrearlos.
- SM-2 se mantiene; FSRS es 5.5 y está BLOQUEADA hasta autorización.

## Decisiones PENDIENTES (preguntar al usuario cuando se llegue al punto)

- **D-28:** cómo mostrar el toast nativo de Windows desde el `BackgroundService` — ¿librería `CommunityToolkit.WinUI.Notifications` (requiere autorización de librería) o invocación WinRT vía PowerShell (sin librería)? Preguntar al iniciar 5.6c.
- **D-29 / D-30:** librería FSRS y librería de grafo. Solo aplican a 5.5, que no se inicia.

---

## Contexto técnico mínimo (detalle completo en ESTADO-DEL-SISTEMA.md)

- Backend: .NET 10, Clean Architecture 4 capas, EF Core 10 + SQLite (migraciones auto al arrancar), JWT, FluentValidation, Swagger. Puerto `5225`.
- Frontend: React 19 + Vite + TypeScript, feature folders, axios central con interceptores, Context API, react-router. Puerto dev `5173`.
- Levantar: `dotnet run --project backend\Chunker.Api --launch-profile http` + `cd frontend; npm run dev`.
- ⚠️ Al llegar a 5.6: como Servicio de Windows, la ruta del SQLite DEBE ser absoluta (`C:\chunker\chunker.db`) o el servicio creará una base vacía en otro directorio. Registrar como bug instructivo en COMANDOS.md.

---

## Primer mensaje sugerido para Claude Code

> Lee INSTRUCCIONES-CLAUDE-CODE.md, ESTADO-DEL-SISTEMA.md y PRD-FASE-5.md en ese orden. Luego: (1) aplica el adelanto permitido de la ruta relativa `/api` + proxy de Vite, verifica que el modo desarrollo sigue funcionando, y (2) implementa la sub-fase 5.1 completa. Detente en el checkpoint 5.1 y muéstrame la verificación antes de seguir.
