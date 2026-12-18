# 📄 PRD — Fase 5: Personalización y refuerzo pedagógico (Chunker)

> 📜 **Documento histórico.** Así se trabajaba en la etapa por fases y con PRDs (julio – octubre 2026), antes de adoptar specs + TDD con OpenSpec y subagentes. Se conserva como registro de esa etapa; el método actual está en [`CLAUDE.md`](CLAUDE.md).

> **Versión objetivo:** v0.5 · **Base:** ESTADO-DEL-SISTEMA v0.4 (MVP, Fases 0–4 completas)
> **Origen:** derivado de `EVALUACION-PRINCIPIOS-LHTL.md` — cierra la brecha entre "mecánica implementada" y "principio del curso comprendido y forzado por el sistema".
> **Regla de lectura:** cada sub-fase es un **checkpoint independiente y verificable ejecutando**. Se pueden abordar en orden o saltar, pero el orden propuesto va de menor a mayor esfuerzo/riesgo.

---

## 0. Contexto y filosofía del PRD

Chunker ya implementa el núcleo del curso *Learning How to Learn* (foco/difuso, chunking, recuerdo activo, repetición espaciada). Esta fase **no agrega capacidades faltantes del MVP**: optimiza y hace *visibles y forzadas* varias herramientas del curso que hoy el usuario solo cumple si es disciplinado.

Este PRD respeta las reglas del proyecto (sección 11 del estado del sistema):

1. **Código como material de estudio:** todo código nuevo lleva comentarios que explican QUÉ concepto de LHTL implementa y POR QUÉ (no solo qué hace técnicamente).
2. **Autorización previa:** los puntos que requieren **librerías externas nuevas** están marcados con 🔐 y **no deben implementarse sin aprobación explícita**.
3. **Incremental con checkpoints:** 5 sub-fases (5.1 → 5.5), cada una verificable en navegador antes de seguir.
4. **Documentación aditiva:** al cerrar cada sub-fase se AGREGA "Novedades v0.5" a README/CONCEPTOS/ARQUITECTURA/COMANDOS sin borrar lo anterior.
5. **Datos de prueba:** identificables por valor (`*@test.local`, notas con prefijo `[TEST]`), limpiados al terminar. Nunca tocar `test@test.com`.

### Principio arquitectónico (regla de oro, sin cambios)

Las dependencias siguen apuntando hacia adentro: `API → Infrastructure → Application → Domain`. Toda la lógica nueva de "cómo se selecciona/pondera/agenda" vive en **Application** (servicios de dominio); `Domain` no gana dependencias externas; los nuevos endpoints son delgados.

---

## 1. Objetivos y no-objetivos

### Objetivos

- Hacer **visibles** los principios que hoy están implícitos (microcopys pedagógicos).
- Añadir **elaboración activa** (técnica Feynman) sobre los chunks.
- Modelar los componentes del hábito que faltan: **señal** (recordatorios) y ampliar la **recompensa**.
- Cerrar el ciclo **memoria de trabajo + subconsciente** con un planner nocturno.
- Convertir `ReviewLog` (materia prima ya acumulada) en **práctica deliberada, interleaving real y detección de ilusiones de competencia**.
- (Opcional, mayor esfuerzo) migrar a **FSRS** y añadir **vista de grafo** del conocimiento.

### No-objetivos

- No se convierte Chunker en app de exámenes (el "hard-start" se reinterpreta como "empezar por lo difícil en una sesión de estudio", no simulador de examen).
- No se añade colaboración, multi-usuario ni nube.
- No se implementa sincronización automática del vault (sigue siendo v2+; fuera de esta fase).
- No se implementan features de fitness (el ejercicio se cubre, a lo sumo, con un microtexto).

---

## 2. Mapa de sub-fases (índice)

| Sub-fase | Nombre | Principio(s) LHTL | Esfuerzo | ¿Librería nueva? |
|---|---|---|---|---|
| 5.1 | Refuerzo pedagógico visible | Foco/difuso, recuerdo activo, metáfora, enseñar a otros | Bajo | No |
| 5.2 | Señales de hábito y recordatorios | Hábitos (señal/recompensa), sueño | Bajo–Medio | No (Notification API nativa) |
| 5.3 | Planner nocturno | Memoria de trabajo, sueño/subconsciente | Bajo–Medio | No |
| 5.4 | Práctica inteligente | Práctica deliberada, interleaving, ilusiones de competencia, hard-start | Medio | No |
| 5.5 | Precisión y grafo | Repetición espaciada (FSRS), memoria visual/espacial | Alto | 🔐 Sí (requiere autorización) |
| 5.6 | Modo "siempre encendido" | Infraestructura (habilita recordatorios server-side) | Medio | No |

> **Nota:** 5.6 no implementa un principio del curso: es la **infraestructura que hace viables los recordatorios de 5.2** sin depender del navegador. Si 5.2 se aborda con disparo server-side, **5.6 es prerrequisito**.

---

# FASE 5.1 — Refuerzo pedagógico visible

**Principios del curso:** modo foco/difuso · recuerdo activo · metáfora/analogía · enseñar a otros (Feynman).
**Cubre las fichas:** 1, 4, 10, 17 de la evaluación.
**Riesgo:** mínimo. **Backend:** ninguno (salvo el campo opcional del 5.1c, ver abajo). **Migraciones:** solo 5.1c.

## 5.1a — Componente reutilizable "¿Por qué?"

**Qué es.** Un pequeño componente de UI (acordeón/tooltip) que explica el fundamento neurocientífico de cada mecánica. Corrige el hallazgo central de la evaluación: *el usuario cumple la mecánica sin saber por qué*.

**Alcance técnico (frontend puro).**
- Nuevo componente compartido: `src/components/WhyBox.tsx` (o dentro de `src/features/shared/`).
- Props: `titulo: string`, `children: ReactNode`. Renderiza un ícono "?" que despliega el texto.
- Sin estado global, sin backend, sin librería nueva (usar solo React + CSS existente).
- Comentario en el código: explicar que este componente materializa la meta pedagógica "producto vs. proceso del aprendizaje: entender el proceso".

## 5.1b — Microtextos en las fases clave

**Qué es.** Insertar el componente `<WhyBox>` (o microcopy fijo) en tres lugares donde hoy la mecánica está muda:

| Ubicación (ruta) | Texto sugerido (editable) | Principio |
|---|---|---|
| Fase "sin pantalla" del Pomodoro (`/estudiar`) | "Camina, mira por la ventana, no revises apuntes. Estás activando el **modo difuso**: tu cerebro conecta ideas en segundo plano." | Foco/difuso |
| Fase de notas por voz (`/estudiar`) | "Sin mirar el material, di en voz alta lo que recuerdas. Recuperar desde tu memoria (**recuerdo activo**) es lo que fija el aprendizaje; releer solo da *ilusión* de competencia." | Recuerdo activo |
| Campo Metáfora en el editor de nota (`/biblioteca`) | "Una buena metáfora se recuerda mejor que una definición. Convierte el concepto en algo visual y absurdo si hace falta." | Metáfora |

**Alcance técnico.** Editar los componentes existentes de esas vistas para incluir el texto. Sin backend.

## 5.1c — Prompt Feynman ("explícalo con tus palabras")

**Qué es.** El curso afirma: *no has aprendido algo hasta que puedes enseñarlo*. Añadir un prompt de elaboración donde el usuario explique el chunk como si se lo enseñara a alguien sin conocimientos.

**Dos variantes — elegir según autorización de alcance:**

- **Variante mínima (sin migración, recomendada para empezar):** durante la fase de notas por voz, mostrar el prompt "Explica este tema como si se lo enseñaras a alguien que no sabe nada". El usuario lo dice en voz alta / lo escribe en la nota existente. **Cero cambios de esquema.**
- **Variante persistente (requiere migración):** añadir campo opcional `ExplicacionFeynman?` a la entidad `Note`. Se muestra/edita en `/biblioteca` y viaja en el frontmatter del `.md` exportado. ⚠️ **Cambio de modelo de datos → requiere confirmación** (ver §7, decisión de alcance nueva D-27).

## Checkpoint 5.1 (verificación)

- [ ] Los tres microtextos aparecen en navegador sin romper el layout (probar en Chrome y en móvil estrecho).
- [ ] El componente `<WhyBox>` es reutilizable (se usa en ≥2 sitios).
- [ ] (Si se elige variante persistente) migración aplicada al arrancar; el campo se exporta y se reimporta sin resetear la agenda SM-2.
- [ ] Documentación: agregar "Novedades v0.5.1" a README y CONCEPTOS explicando el porqué pedagógico.

---

# FASE 5.2 — Señales de hábito y recordatorios

**Principios del curso:** hábitos (modelo señal → rutina → recompensa → creencia) · sueño (repasar antes de dormir consolida).
**Cubre las fichas:** 13, 15 de la evaluación.
**Riesgo:** medio (depende de notificaciones del navegador). **Migración:** sí (1 entidad nueva).

## 5.2a — Entidad y CRUD de recordatorios

**Qué es.** El curso enseña que un buen hábito necesita una **señal** (cue), y que el tiempo es una señal excelente. Hoy Chunker solo tiene la **recompensa** (rachas). Falta la señal.

**Modelo de datos (nueva entidad):**

```
Reminder (Id, Type, Time, IsActive, CreatedAt)
   Tipo ∈ { RepasoNocturno, SesionDiaria }   ← enum en Domain
   Hora: TimeOnly (hora local del usuario)
   Activo: bool
```

- Entidad en `Domain` (sin dependencias externas). Repositorio genérico ya existente lo cubre.
- Migración EF Core (se aplica sola al arrancar, como el resto).

**API (nuevos endpoints, bajo `/api`, protegidos con JWT):**
- `GET /reminders` · `POST /reminders` · `PUT /reminders/{id}` · `DELETE /reminders/{id}`

**Frontend:**
- Nueva sección en una vista de **Ajustes** (o dentro del tablero `/`): configurar hora del "repaso antes de dormir" y de la "sesión diaria".

## 5.2b — Disparo de la señal (Notification API nativa)

**Qué es.** Mostrar el recordatorio a la hora fijada.

**Alcance técnico (sin librería externa):**
- Usar la **Web Notifications API** del navegador (nativa, igual que ya se usa Web Speech API para dictado). Pedir permiso una vez.
- Un hook `useRemindersWatcher()` que, con la app abierta, compara la hora actual con las horas configuradas y dispara la notificación + un **banner in-app** (fallback si el permiso fue denegado).
- Comentario en código: explicar que esto implementa el componente "señal (cue)" del modelo de hábitos de LHTL.

**⚠️ Limitación conocida (documentar, no ocultar):** las notificaciones del navegador solo disparan con la pestaña/navegador abierto. Notificaciones con app cerrada requerirían **convertir Chunker en PWA con service worker** → eso es un cambio de alcance mayor. **Propuesta:** MVP con banner in-app + Notification API; PWA queda como 🔐 decisión aparte a autorizar (D-28).

## 5.2c — Recompensa ampliada

**Qué es.** El curso dice que el hábito bueno necesita **recompensa**. Hoy solo existe la racha.

**Alcance técnico (frontend, reusa `/stats`):**
- Mensajes de logro al completar sesiones (especialmente las difíciles): "Terminaste un tema marcado como difícil — eso es práctica deliberada, lo que más cuenta."
- Sin backend nuevo; se calcula desde los datos que `/stats` ya devuelve.

## Checkpoint 5.2

- [ ] CRUD de recordatorios funciona (probado vía Swagger + UI).
- [ ] La notificación dispara a la hora configurada con la app abierta; el banner in-app aparece si no hay permiso.
- [ ] La limitación (app cerrada) está documentada en README, no oculta.
- [ ] Datos de prueba: recordatorios de la cuenta `*@test.local` limpiados al terminar.
- [ ] Documentación "Novedades v0.5.2".

---

# FASE 5.3 — Planner nocturno

**Principios del curso:** memoria de trabajo (los pendientes "acechan los 4 huecos" hasta que los escribes) · sueño/subconsciente (escribir la lista la noche anterior deja que los zombis trabajen mientras duermes).
**Cubre la ficha:** 18 de la evaluación. Complementa la bandeja de distracciones (ficha 3): esta cubre el "durante", el planner cubre el "antes".
**Riesgo:** bajo–medio. **Migración:** sí (1–2 entidades).

## 5.3a — Modelo del plan diario

```
DailyPlan (Id, Fecha, CreatedAt)                          ← 1 por día
PlanItem   (Id, DailyPlanId, SubjectId?, TopicId?, Texto) ← 1–3 ítems para mañana
```

- `Texto` permite ítems libres; `SubjectId?`/`TopicId?` permiten anclar a materia/tema real (borrado en cascada respeta la jerarquía, como el resto).
- Migración EF Core estándar.

## 5.3b — API y flujo

**API:**
- `GET /plans/today` · `GET /plans?fecha=YYYY-MM-DD` · `POST /plans` · `PUT /plans/{id}` · `DELETE /plans/{id}`

**Frontend (nueva ruta `/planificar` o modal al cerrar la última sesión del día):**
- Al terminar la última sesión, invitar: "Antes de dormir, elige 1–3 temas para mañana. Escribirlos ahora libera tu memoria de trabajo y deja que tu subconsciente los prepare."
- El tablero `/` muestra el plan de hoy como accesos directos a esos temas.

**Comentario en código:** explicar que limitar a 1–3 ítems es intencional (memoria de trabajo ≈ 4 huecos) y que el momento nocturno es deliberado (consolidación durante el sueño).

## Checkpoint 5.3

- [ ] Crear/editar/borrar plan del día funciona.
- [ ] El límite de 1–3 ítems está aplicado en UI (no es solo texto).
- [ ] Los ítems anclados a un tema navegan directo a ese tema en `/biblioteca`.
- [ ] Documentación "Novedades v0.5.3".

---

# FASE 5.4 — Práctica inteligente (aprovecha `ReviewLog` + `*.Difficulty`)

**Principios del curso:** práctica deliberada (esforzarse en lo difícil) · interleaving (mezclar temas para ganar flexibilidad y transferencia) · ilusiones de competencia (no practicar solo lo fácil) · hard-start (empezar por lo difícil).
**Cubre las fichas:** 6, 7, 8, 9, 19 de la evaluación.
**Riesgo:** medio. **Migración:** no (usa entidades existentes). **Librería nueva:** no.

> **Clave:** toda esta sub-fase se apoya en datos que **ya se están acumulando** (`ReviewLog`) y campos que **ya existen** (`Topic.Difficulty`, `Note.Difficulty`). Es lógica de selección/ponderación en la capa **Application**, no nuevo modelo de datos.

## 5.4a — Práctica deliberada

**Qué es.** En vez de tratar todas las tarjetas due por igual, priorizar los chunks que **más se fallan**.

**Alcance técnico (Application + 1 endpoint):**
- Nuevo servicio en Application: `PracticaDeliberadaService` que consulta `ReviewLog`, calcula una **tasa de fallo** por tarjeta (proporción de `otraVez`/`dificil` sobre el total de repasos) y devuelve las tarjetas due ordenadas/ponderadas por dificultad real.
- Nuevo endpoint: `GET /reviews/deliberate` → cola due priorizada por fallo.
- Frontend: en `/repaso`, un toggle "modo práctica deliberada" que usa este endpoint.
- Comentario en código: explicar que esto materializa "practica deliberadamente lo difícil" y combate la ilusión de competencia de "practicar solo lo fácil".

## 5.4b — Hard-start (empezar por lo difícil)

**Qué es.** Reinterpretación no-examen del "hard-start-jump-to-easy": iniciar la sesión de estudio por el tema/nota más difícil, para que el modo difuso trabaje lo duro en segundo plano.

**Alcance técnico:**
- Nuevo endpoint: `GET /study/hard-start` → temas/notas ordenados por `Difficulty` desc (usa el campo existente).
- Frontend: opción en `/estudiar` "empezar por lo más difícil".

## 5.4c — Interleaving real

**Qué es.** Hoy `/reviews/due` solo **baraja** la cola. El curso pide **mezclar deliberadamente 2–3 temas relacionados** en una sesión para construir flexibilidad y transferencia (y combatir el Einstellung).

**Alcance técnico (Application + 1 endpoint):**
- Nuevo servicio `InterleavingService`: dado un punto de partida, sugiere 2–3 temas relacionados (misma `Subject`, o conectados vía `NoteLink`) y **alterna** tarjetas entre ellos en la sesión.
- Nuevo endpoint: `GET /study/interleaved?temas=id1,id2,id3` (o auto-sugerido).
- Frontend: modo de estudio que muestra explícitamente "estás intercalando estos temas: X, Y, Z" — distinguirlo visualmente del repaso espaciado normal (son dos herramientas distintas del curso).

## 5.4d — Señal anti-ilusión de competencia

**Qué es.** Detectar cuando el usuario se está engañando: una tarjeta calificada N veces seguidas como "fácil" sin ningún fallo puede indicar que está evitando el esfuerzo real.

**Alcance técnico (Application, sin endpoint nuevo — se adjunta a la respuesta de tarjetas):**
- En el servicio de repaso, marcar (flag calculado, no persistido) las tarjetas con racha de "fácil" sin fallos.
- Frontend: sugerencia suave "esta tarjeta te resulta siempre fácil — ¿la pregunta es demasiado sencilla? Considera reformularla o subir su dificultad."

## Checkpoint 5.4

- [ ] `/reviews/deliberate` devuelve tarjetas priorizadas correctamente contra un `ReviewLog` de prueba.
- [ ] `/study/interleaved` alterna entre 2–3 temas y la UI lo comunica.
- [ ] Hard-start ordena por `Difficulty` existente (sin campo nuevo).
- [ ] La señal anti-ilusión aparece solo cuando se cumple la condición (probar con datos `[TEST]`).
- [ ] **Ningún cambio de esquema** en esta sub-fase (verificar que no se generaron migraciones).
- [ ] Documentación "Novedades v0.5.4" + registrar en CONCEPTOS cómo `ReviewLog` pasa de bitácora a insumo activo.

---

# FASE 5.5 — Precisión (FSRS) y grafo del conocimiento 🔐

**Principios del curso:** repetición espaciada (mayor precisión de agenda) · memoria visual/espacial (grafo de conexiones).
**Cubre las fichas:** 5 (mejora), 11 de la evaluación.
**Riesgo:** alto. **⚠️ Requiere autorización explícita: ambas sub-fases introducen librerías externas nuevas.**

> **Nota de alineación:** esta sub-fase es **mejora, no corrección**. SM-2 ya cumple el principio del curso (existe un algoritmo que agenda por olvido). FSRS aumenta la *precisión*, no la fidelidad al curso. Priorízala solo tras semanas de uso real, cuando `ReviewLog` tenga volumen suficiente para que FSRS aporte.

## 5.5a — Migración a FSRS 🔐

**Qué es.** Reemplazar/complementar SM-2 con FSRS, entrenado sobre el `ReviewLog` acumulado.

**Puntos que requieren tu decisión ANTES de codificar:**
1. 🔐 **Librería externa:** ¿usar un port de FSRS para .NET (ej. una lib de NuGet) o **implementarlo desde cero como material de estudio**? La regla del proyecto pide autorizar librerías externas; y dado que "código como material de estudio" es un valor central, implementarlo a mano puede ser preferible pedagógicamente. **Decisión pendiente (D-29).**
2. **Convivencia con SM-2:** propuesta = mantener SM-2 y añadir FSRS como modo seleccionable (no borrar lo que funciona), para poder comparar.
3. **Cambio de esquema:** FSRS necesita nuevos campos en `ReviewSchedule` (p. ej. `Stability`, `Difficulty` en el sentido FSRS). Migración con backfill desde `ReviewLog`.

**Alcance técnico (si se autoriza):**
- Lógica del algoritmo en Application (servicio `FsrsSchedulerService`), aislada tras la misma interfaz que usa hoy el repaso, para poder intercambiar SM-2 ↔ FSRS sin tocar la API.
- El endpoint `POST /cards/{id}/review` no cambia su contrato externo.

## 5.5b — Vista de grafo del conocimiento 🔐

**Qué es.** Aprovechar `NoteLink` para dibujar el "segundo cerebro" como grafo. Toca el sistema de **memoria visual/espacial** que el curso valora.

**Puntos que requieren tu decisión:**
1. 🔐 **Librería de grafo:** requiere una lib de visualización (ej. `react-force-graph`, `d3`, o similar). **Decisión pendiente (D-30).**

**Alcance técnico (si se autoriza):**
- Nuevo endpoint: `GET /notes/graph` → `{ nodes: [{id, titulo, subjectId}], edges: [{from, to}] }` (usa `Note` + `NoteLink` existentes).
- Nueva ruta frontend `/grafo`: render interactivo; clic en un nodo navega a la nota en `/biblioteca`.

## Checkpoint 5.5

- [ ] (FSRS) Solo se implementa tras autorización D-29; SM-2 sigue disponible; agenda no se rompe al migrar.
- [ ] (Grafo) Solo tras autorización D-30; el endpoint reusa entidades existentes sin duplicar datos.
- [ ] Documentación "Novedades v0.5.5" + diagrama Mermaid del nuevo flujo de agenda en ARQUITECTURA.

---

# FASE 5.6 — Modo "siempre encendido" (infraestructura local)

**Naturaleza:** infraestructura, no principio del curso. **Habilita** que los recordatorios de 5.2 disparen sin depender del navegador.
**Riesgo:** medio (toca despliegue local, no la app en sí). **Migración:** no. **Librería nueva:** no (salvo el toast de Windows, ya cubierto por D-28 en 5.2).

> **Motivación.** Con el diseño original, un recordatorio depende de que la **pestaña del navegador** esté abierta (la notificación la dispara JS en el cliente). Esta sub-fase mueve el "siempre encendido" al **backend como Servicio de Windows**, de modo que los recordatorios solo dependan de que la **PC esté encendida** — que es lo que se busca. También unifica backend y frontend en un solo proceso para simplificar prender/apagar.

## 5.6a — Un solo proceso: el backend sirve el frontend compilado

**Qué es.** Hoy en desarrollo hay dos procesos: backend en `:5225` y Vite en `:5173`. Para el modo "siempre encendido" conviene **un único proceso**: compilar el frontend a estáticos y que el backend los sirva.

**Alcance técnico:**
- Build del frontend: `npm run build` genera `dist/` (HTML/CSS/JS estáticos), que se copia a `backend/Chunker.Api/wwwroot/`.
- Backend sirve esos archivos:
  ```csharp
  app.UseDefaultFiles();          // "/" → index.html
  app.UseStaticFiles();           // sirve wwwroot (el build de Vite)
  // ... auth, controllers ...
  app.MapFallbackToFile("index.html");  // SPA fallback para react-router (AL FINAL)
  ```
- Resultado: `http://localhost:5225` entrega **API + web** desde un solo proceso y un solo puerto.
- **El modo Vite (`:5173`) se conserva para desarrollo** (hot-reload); solo el modo "siempre encendido" usa el build unificado.

**Ruta relativa de la API (requisito para que funcione en ambos modos).** La URL del backend en axios deja de estar hardcodeada y pasa a ser relativa `/api`. En desarrollo, un proxy de Vite la redirige al backend; en producción local, `/api` es el mismo origen. Elimina el CORS de este modo y evita romper la web al cambiar de puerto.
- `frontend/src/.../api.ts` (axios central): `baseURL: "/api"`.
- `frontend/vite.config.ts` (solo dev):
  ```typescript
  server: { proxy: { "/api": "http://localhost:5225" } }
  ```
- Alternativa por variable de entorno (si se prefiere sobre el proxy): `VITE_API_URL` con `import.meta.env.VITE_API_URL ?? "/api"`.

**Scripts del proyecto (nueva carpeta `scripts/` en la raíz del repo).** Para que el ciclo quede en un comando:
- `scripts/build-web.ps1` — compila el frontend y lo copia a `wwwroot`.
- `scripts/deploy.ps1` — build-web + `dotnet publish -c Release` + reinicio del Servicio de Windows.
- `iniciar-chunker.bat` / `detener-chunker.bat` — accesos directos de escritorio (`sc start/stop ChunkerApi`) para no entrar a `services.msc`.

> **Decisión de alcance nueva (D-31):** en producción local backend y frontend se unifican en un proceso/puerto (backend sirve el build de Vite, API en ruta relativa `/api`); en desarrollo siguen separados con proxy de Vite. Registrar en CONCEPTOS (contradice el supuesto de "puertos separados" de §3 del estado del sistema, por eso se documenta explícitamente).

> **Bug instructivo a registrar en COMANDOS.md:** como Servicio de Windows, el directorio de trabajo no es el de la terminal, así que la ruta del SQLite debe ser **absoluta** (p. ej. `C:\chunker\chunker.db`) o el servicio creará una base nueva vacía en otro lado.

## 5.6b — Backend como Servicio de Windows

**Qué es.** Que el backend arranque solo al encender la PC y siga vivo (sin terminal abierta) hasta apagarla.

**Alcance técnico (sin librería externa; usa el hosting nativo de .NET):**
```csharp
builder.Host.UseWindowsService();   // Microsoft.Extensions.Hosting.WindowsServices (parte del SDK)
```
- Publicar: `dotnet publish -c Release`.
- Registrar el servicio (una vez): `sc create ChunkerApi binPath="C:\ruta\Chunker.Api.exe" start=auto`.
- Controlar: `sc start ChunkerApi` / `sc stop ChunkerApi`, o desde `services.msc`.
- Alternativa sin publicar como servicio: **Programador de tareas de Windows** con disparador "al iniciar sesión". Menos limpio pero cero cambios de código.

## 5.6c — Recordatorios server-side (ata el cabo de 5.2)

**Qué es.** Con el backend corriendo 24/7 como servicio, mover la programación del recordatorio del navegador al servidor.

**Alcance técnico:**
- `BackgroundService` (`IHostedService`) en el backend con un `PeriodicTimer` que cada minuto revisa la tabla `Reminder` (de 5.2a) y, a la hora configurada, dispara la notificación.
- Mostrar un *toast* nativo de Windows: 🔐 requiere librería (`CommunityToolkit.WinUI.Notifications`) o invocación WinRT vía PowerShell — **es la misma decisión D-28**, aquí se resuelve.
- Comentario en código: explicar que este `BackgroundService` es el que hace que la "señal (cue)" del hábito funcione sin navegador.

> **Sustituye** el enfoque de 5.2b (Notification API en el cliente). Si se implementa 5.6, la notificación de 5.2 pasa a ser server-side. Si NO se implementa 5.6, 5.2 se queda con el banner in-app dependiente del navegador. **5.2 y 5.6 son las dos mitades del mismo objetivo.**

## 5.6d — Estado del servidor (health check) y apagado controlado

**Qué es.** Saber si el server está vivo desde la web, y poder apagarlo.

**Alcance técnico (sin librería externa):**
- **Estado (nativo):**
  ```csharp
  builder.Services.AddHealthChecks();
  app.MapHealthChecks("/health").AllowAnonymous();  // anónimo: consultable sin login
  ```
  Frontend: hook `useServerStatus()` que hace ping a `/health` cada ~10 s y pinta un indicador (verde/rojo) en el header. Útil porque, al servir el frontend el propio backend, si el server está caído la web tampoco carga — el indicador cobra sentido pleno solo si se mantiene el modo Vite de desarrollo, o como verificación tras un apagado.
- **Apagado (autenticado + confirmación):**
  ```csharp
  // POST /admin/shutdown — solo autenticado; NO anónimo
  app.MapPost("/admin/shutdown", (IHostApplicationLifetime vida) =>
  {
      vida.StopApplication();
      return Results.Ok(new { mensaje = "Apagando servidor..." });
  }).RequireAuthorization();
  ```
  Botón en la UI con **diálogo de confirmación**. ⚠️ Este botón **solo apaga**: una vez apagado, para reencender hay que usar `sc start ChunkerApi` (o `services.msc`, o un `.bat` de acceso directo). El navegador no puede levantar un proceso inexistente.

> **Trampa a comunicar en la UI:** dejar claro junto al botón que reencender se hace fuera de la web. Recomendado crear `iniciar-chunker.bat` (`sc start ChunkerApi`) en el escritorio para no entrar a `services.msc` cada vez.

## Checkpoint 5.6

- [ ] `npm run build` + backend sirviendo `dist/`: `http://localhost:5225` entrega la web completa (rutas de react-router funcionan por el fallback).
- [ ] Servicio `ChunkerApi` registrado, arranca al encender la PC y sobrevive al cierre de sesión/terminal.
- [ ] El `BackgroundService` dispara un recordatorio de prueba a la hora configurada **con el navegador cerrado** (verificación clave de esta fase).
- [ ] `/health` responde 200 y el indicador de estado cambia a rojo al detener el servicio.
- [ ] El botón de apagado requiere autenticación + confirmación; documentado cómo reencender.
- [ ] Datos de prueba (recordatorios `*@test.local`) limpiados.
- [ ] Documentación "Novedades v0.5.6": pasos de publicación, comandos `sc`, y la decisión D-31.

---

## 6. Resumen de cambios por capa (visión global)

| Capa | 5.1 | 5.2 | 5.3 | 5.4 | 5.5 | 5.6 |
|---|---|---|---|---|---|---|
| **Domain** (entidades) | (opc.) `Note.ExplicacionFeynman?` | `Reminder` | `DailyPlan`, `PlanItem` | — | campos FSRS en `ReviewSchedule` | — |
| **Application** (servicios) | — | — | — | `PracticaDeliberada`, `Interleaving`, señal anti-ilusión | `FsrsScheduler` | `ReminderBackgroundService` |
| **Infrastructure** (EF) | (opc.) 1 migración | 1 migración | 1 migración | — | 1 migración + backfill | — |
| **API** (endpoints) | — | `/reminders` CRUD | `/plans` CRUD | `/reviews/deliberate`, `/study/hard-start`, `/study/interleaved` | `/notes/graph` | `/health`, `/admin/shutdown` |
| **Frontend** (rutas) | microtextos en `/estudiar`,`/biblioteca` | Ajustes + banner | `/planificar` | toggles en `/repaso`,`/estudiar` | `/grafo` | indicador de estado + botón apagar |
| **Despliegue** | — | — | — | — | — | build unificado + Servicio de Windows |
| **🔐 Autorización** | (opc.) D-27 | D-28 (toast) | — | — | D-29 (FSRS lib), D-30 (grafo lib) | D-28 (toast), D-31 (unificar) |

---

## 7. Decisiones de alcance nuevas (a registrar en CONCEPTOS)

El apéndice de decisiones de alcance del proyecto tiene 26 registradas. Esta fase propone añadir:

- **D-27** — ¿Persistir la explicación Feynman como campo de `Note` (migración) o mantenerla solo como prompt en pantalla (sin persistencia)? *Recomendación: empezar sin persistencia; persistir solo si aporta valor tras uso real.*
- **D-28** — Notificaciones de recordatorio: ¿cliente (Notification API, depende del navegador) o server-side (toast de Windows vía `CommunityToolkit.WinUI.Notifications` o WinRT/PowerShell)? El toast server-side **requiere librería o invocación nativa**. *Recomendación: si se implementa 5.6, ir server-side con toast; si no, banner in-app en el navegador.*
- **D-29** — FSRS: ¿librería externa de NuGet o implementación propia como material de estudio? *Recomendación: implementación propia, coherente con "código como material de estudio", solo cuando haya volumen en `ReviewLog`.*
- **D-30** — Grafo: ¿qué librería de visualización? *Recomendación: evaluar `react-force-graph` (d3 por debajo); autorizar antes de instalar.*
- **D-31** — Modo "siempre encendido": unificar backend + frontend en un proceso/puerto en producción local (backend sirve el build de Vite), manteniéndolos separados en desarrollo. *Recomendación: sí; simplifica prender/apagar y es prerrequisito de los recordatorios server-side. Contradice el supuesto de "puertos separados" de §3 del estado del sistema, por eso se registra.*

---

## 8. Criterios de aceptación globales

- Cada sub-fase se **verifica ejecutando** (backend por Swagger + frontend en navegador Chrome y en viewport móvil), no solo compilando.
- Ninguna librería externa se instala sin autorización (D-28/29/30); ningún cambio de despliegue sin D-31.
- La regla de oro arquitectónica se mantiene: `Domain` sin dependencias externas; lógica de selección/agenda en `Application`.
- Todo dato de prueba es identificable (`*@test.local`, notas `[TEST]`) y se limpia al cerrar cada checkpoint; la cuenta `test@test.com` no se toca.
- La documentación es **aditiva**: se agregan bloques "Novedades v0.5.x" a los 4 documentos, sin borrar lo previo; ARQUITECTURA gana los diagramas Mermaid de los flujos nuevos (recordatorios, práctica deliberada, interleaving, agenda FSRS si aplica).

---

## 9. Orden de ejecución recomendado

1. **5.1** (refuerzo pedagógico) — máximo retorno pedagógico, riesgo casi nulo, sin backend. Empieza aquí.
2. **5.3** (planner) — feature pequeña y acotada, 1 migración.
3. **5.2 + 5.6 juntas** (recordatorios + modo siempre encendido) — son **dos mitades del mismo objetivo**: 5.2 crea la entidad/CRUD/UI del recordatorio, 5.6 hace que dispare sin navegador. Hacer 5.2 sola deja los recordatorios dependientes de la pestaña abierta; hacerlas juntas cierra el cabo. Si por ahora te basta con el banner in-app, puedes posponer 5.6.
4. **5.4** (práctica inteligente) — el corazón de la personalización; convierte `ReviewLog` en valor. Sin migraciones, todo en Application.
5. **5.5** (FSRS + grafo) — **solo tras semanas de uso** y con autorizaciones D-29/D-30. Es mejora, no corrección.

> **Excepción a la independencia entre sub-fases:** 5.6 es la infraestructura que da sentido pleno a los recordatorios de 5.2. Todas las demás sub-fases sí son independientes entre sí.

> **Regla de parada:** al final de cada sub-fase, detente, verifica en navegador y actualiza la documentación antes de avanzar.
