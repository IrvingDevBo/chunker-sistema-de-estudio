# ⌨️ COMANDOS.md — Chunker (Fase 0)

Todos los comandos usados para construir la Fase 0, en orden, con la explicación de qué hace cada parte y **incluyendo los que fallaron** (enseñan tanto como los que funcionan). Terminal: PowerShell en Windows.

---

## 0. Verificar herramientas

```powershell
dotnet --version          # 10.0.203 — versión del SDK de .NET instalado
node --version            # v24.16.0
npm --version             # 11.13.0
dotnet --list-runtimes    # qué runtimes puede EJECUTAR esta máquina
```

`--list-runtimes` reveló que **no había runtime de .NET 8** (solo 10 y 6): un proyecto net8.0 no habría corrido. De ahí la decisión autorizada de usar .NET 10.

## 1. Solución y proyectos

```powershell
# dotnet new <plantilla> -n <nombre> -o <carpeta destino>
dotnet new sln -n Chunker -o "F:\01 Sistemas\SistemaParaEstudiar"
dotnet new classlib -n Chunker.Domain -o backend\Chunker.Domain
dotnet new classlib -n Chunker.Application -o backend\Chunker.Application
dotnet new classlib -n Chunker.Infrastructure -o backend\Chunker.Infrastructure
dotnet new webapi --use-controllers -n Chunker.Api -o backend\Chunker.Api
```

- `classlib` = biblioteca de clases (sin ejecutable): Domain/Application/Infrastructure no se ejecutan solas.
- `webapi --use-controllers` = API con controladores MVC (sin la flag, el SDK 10 genera *minimal APIs*).

### ❌ Fallo instructivo #1 — la solución no se llamaba .sln

```powershell
dotnet sln "F:\01 Sistemas\SistemaParaEstudiar\Chunker.sln" add ...
# → "No se encuentra la solución o el directorio"
```

**Causa:** el SDK 10 crea por defecto el formato nuevo **`.slnx`** (XML), no `.sln`. **Corrección:**

```powershell
dotnet sln "F:\01 Sistemas\SistemaParaEstudiar\Chunker.slnx" add backend\Chunker.Domain backend\Chunker.Application backend\Chunker.Infrastructure backend\Chunker.Api
```

### Referencias entre proyectos (la dirección ES la arquitectura)

```powershell
# dotnet add <proyecto> reference <proyecto referenciado>
dotnet add backend\Chunker.Application reference backend\Chunker.Domain
dotnet add backend\Chunker.Infrastructure reference backend\Chunker.Application
dotnet add backend\Chunker.Api reference backend\Chunker.Application backend\Chunker.Infrastructure
```

Nótese lo que **no** existe: Domain no referencia nada; nadie "externo" es referenciado por las capas internas.

## 2. Paquetes NuGet

```powershell
# dotnet add <proyecto> package <paquete>  → agrega la dependencia y restaura
dotnet add backend\Chunker.Application package FluentValidation.DependencyInjectionExtensions
dotnet add backend\Chunker.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite
dotnet add backend\Chunker.Infrastructure package System.IdentityModel.Tokens.Jwt
dotnet add backend\Chunker.Infrastructure package Microsoft.Extensions.Options.ConfigurationExtensions
dotnet add backend\Chunker.Api package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add backend\Chunker.Api package Swashbuckle.AspNetCore
```

Cada paquete va en **su** capa: FluentValidation en Application (valida DTOs), EF/JWT-emisión en Infrastructure (detalles), JwtBearer/Swagger en Api (HTTP).

### ⚠️ Vulnerabilidades detectadas al restaurar (NU1903)

La restauración avisó de dos paquetes transitivos con vulnerabilidad alta conocida:

1. `Microsoft.OpenApi 2.0.0` — venía del paquete `Microsoft.AspNetCore.OpenApi` de la plantilla webapi. Como usamos Swashbuckle, se **eliminó** esa referencia del `.csproj` (Swashbuckle trae Microsoft.OpenApi 2.7.5, parcheado).
2. `SQLitePCLRaw.lib.e_sqlite3 2.1.11` — runtime nativo de SQLite que arrastra EF Core. Se fijó la versión parcheada con referencia directa:

```powershell
dotnet add backend\Chunker.Infrastructure package SQLitePCLRaw.bundle_e_sqlite3   # → 3.0.3
```

**Lección:** NuGet audita dependencias transitivas al restaurar; una referencia directa a la versión parcheada "gana" sobre la transitiva vieja. Luego se verificó **en ejecución** que EF Core siguiera funcionando con el bundle nuevo.

### ❌ Fallo instructivo #2 — `dotnet remove` cambió en el SDK 10

```powershell
dotnet remove backend\Chunker.Api\Chunker.Api.csproj package Microsoft.AspNetCore.OpenApi
# → "No se encuentra ningún proyecto en F:\01 Sistemas\SistemaParaEstudiar"
```

El comando clásico no resolvió la ruta (en el SDK 10 la forma nueva es `dotnet package remove`). **Corrección aplicada:** editar el `.csproj` a mano y borrar la línea `<PackageReference Include="Microsoft.AspNetCore.OpenApi" ...>` — un `.csproj` es XML legible y editable; no hay que temerle.

## 3. Herramienta de migraciones (dotnet-ef local)

```powershell
dotnet new tool-manifest        # crea dotnet-tools.json (herramientas POR PROYECTO, no globales)
dotnet tool install dotnet-ef   # instala el CLI de EF Core registrándolo en el manifiesto
```

Local (no `-g`) para que cualquiera que clone el repo obtenga la misma versión con `dotnet tool restore`.

## 4. Compilar y el error de Swagger (instructivo #3)

```powershell
dotnet build "F:\01 Sistemas\SistemaParaEstudiar\Chunker.slnx"
```

### ❌ Fallo instructivo #3 — Swashbuckle 10 cambió su modelo OpenAPI

```
error CS0234: El tipo o el nombre del espacio de nombres 'Models' no existe en 'Microsoft.OpenApi'
error CS1503: no se puede convertir de 'OpenApiSecurityRequirement' a 'Func<OpenApiDocument, OpenApiSecurityRequirement>'
```

**Causa:** Swashbuckle 10 usa Microsoft.OpenApi **2.x**, que (a) movió los tipos de `Microsoft.OpenApi.Models` al namespace raíz `Microsoft.OpenApi`, y (b) cambió cómo se declara el requisito de seguridad: ahora `AddSecurityRequirement` recibe una **función** que recibe el documento, y el esquema se referencia con `OpenApiSecuritySchemeReference("Bearer", doc)`. **Corrección:** ver el bloque `AddSwaggerGen` de `Program.cs`. **Lección:** los ejemplos viejos de internet (Swashbuckle 6) ya no compilan tal cual; ante un CS0234, revisar el changelog de la versión mayor.

## 5. Migración inicial y ejecución

```powershell
# --project: dónde viven las migraciones (Infrastructure, junto al DbContext)
# --startup-project: quién tiene la configuración/connection string (Api)
dotnet ef migrations add InitialCreate --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api

# Ejecutar la API (perfil http de launchSettings.json → puerto 5225)
dotnet run --project backend\Chunker.Api --launch-profile http
```

No hace falta `dotnet ef database update`: `Program.cs` ejecuta `db.Database.Migrate()` al arrancar y aplica lo pendiente (crea `chunker.db` la primera vez).

### Pruebas de la API por terminal (verificar ejecutando)

```powershell
# Registro (Invoke-RestMethod parsea el JSON de respuesta)
$reg = Invoke-RestMethod -Method Post -Uri http://localhost:5225/api/auth/register `
  -ContentType "application/json" `
  -Body '{"email":"prueba.claude@test.local","password":"Password123!","nombre":"Usuario De Prueba"}'

# Endpoint protegido SIN token → 401 esperado
Invoke-RestMethod -Uri http://localhost:5225/api/subjects        # ❌ 401 ✔ correcto

# Con token (header Authorization: Bearer ...)
$h = @{ Authorization = "Bearer $($reg.token)" }
Invoke-RestMethod -Method Post -Uri http://localhost:5225/api/subjects -Headers $h `
  -ContentType "application/json" -Body '{"nombre":"Materia Prueba Claude","color":"#7c3aed"}'
Invoke-RestMethod -Uri http://localhost:5225/api/subjects -Headers $h
```

Se verificaron también: login OK, login con contraseña mala → 401, email duplicado → 409, DTO inválido → 400 con errores por campo, PUT, DELETE → 204 y GET de un borrado → 404.

**Limpieza de datos de prueba (regla de la plantilla):** con la API detenida se borró `chunker.db` completa — solo contenía usuarios/materias de prueba identificados por email exacto (`*@test.local`). La migración la recrea limpia en el próximo arranque.

## 6. Frontend

```powershell
npm create vite@latest frontend -- --template react-ts   # scaffold React+TS con Vite
cd frontend
npm install                        # dependencias del template
npm install axios react-router-dom # cliente HTTP + enrutado
npm run dev                        # dev server en http://localhost:5173
npm run build                      # tsc -b (typecheck) + build de producción
```

El `--` extra en `npm create` separa los argumentos de npm de los del creador de Vite (sin él, `--template` se lo queda npm).

## 7. Levantar todo (día a día)

```powershell
# Terminal 1 — backend
dotnet run --project "F:\01 Sistemas\SistemaParaEstudiar\backend\Chunker.Api" --launch-profile http

# Terminal 2 — frontend
cd "F:\01 Sistemas\SistemaParaEstudiar\frontend"; npm run dev
```

---

## Novedades v0.2 — Comandos de la Fase 1

### Migración de la Fase 1

```powershell
# Misma receta que InitialCreate: nueva migración con las tablas
# PomodoroSessions y Distractions (EF compara el modelo contra el snapshot
# de la migración anterior y genera solo el DELTA).
dotnet ef migrations add Fase1Pomodoro --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
```

Al arrancar la API, `Database.Migrate()` la aplicó sola sobre la base existente **sin tocar los datos** que ya había (así funcionan las migraciones incrementales).

### ⚠️ Detalle instructivo #4 — compilar con el servidor corriendo

`dotnet build` falla con archivos bloqueados si la API sigue ejecutándose (Windows bloquea las DLL en uso). Antes de compilar o migrar: detener el servidor. Por eso el flujo fue: detener → compilar → migrar → volver a arrancar.

### Probar el ciclo Pomodoro por API (verificar ejecutando)

```powershell
# (con $h = header Authorization del login, ver sección 5)
# Crear tema anidado bajo la materia:
Invoke-RestMethod -Method Post -Uri "http://localhost:5225/api/subjects/$($subj.id)/topics" -Headers $h `
  -ContentType "application/json" -Body '{"nombre":"Tema F1 Prueba","dificultad":3}'

# Iniciar pomodoro / anotar distracción / completar:
$pomo = Invoke-RestMethod -Method Post -Uri http://localhost:5225/api/pomodoros -Headers $h -ContentType "application/json" `
  -Body "{`"subjectId`":`"...`",`"topicId`":`"...`",`"faseFocoMin`":25,`"faseNotasMin`":5,`"faseSinPantallaMin`":3}"
Invoke-RestMethod -Method Post -Uri "http://localhost:5225/api/pomodoros/$($pomo.id)/distractions" -Headers $h `
  -ContentType "application/json" -Body '{"texto":"revisar el correo (prueba)"}'
Invoke-RestMethod -Method Post -Uri "http://localhost:5225/api/pomodoros/$($pomo.id)/complete" -Headers $h
```

Reglas verificadas: completar dos veces → **409**; distracción tras completar → **409**; `faseFocoMin: 0` → **400**.

### Truco de prueba del timer (sin esperar 25 minutos)

Como el timer se basa en **timestamps** persistidos en localStorage, para probar una transición basta retroceder el inicio de fase en DevTools → Console:

```js
const e = JSON.parse(localStorage.getItem('chunker_pomodoro'));
e.faseInicioMs -= 25 * 60 * 1000;   // "han pasado 25 minutos"
localStorage.setItem('chunker_pomodoro', JSON.stringify(e));
location.reload();
```

Es una prueba legítima de la máquina de estados: ejercita exactamente el mismo código que esperar de verdad (y de paso demuestra por qué el timer es robusto ante pestañas dormidas).

### Limpieza de datos de prueba de la Fase 1

- La materia de prueba se borró **vía API** (`DELETE /api/subjects/{id}`): la cascada se llevó temas, notas, sesiones y distracciones.
- El usuario de prueba (`fase1.prueba@test.local`) se borró **con la app detenida** mediante una mini-utilidad de consola temporal (Microsoft.Data.Sqlite) que filtró por el valor exacto `%@test.local` — nunca por id adivinado, y sin tocar la cuenta real existente.

---

## Novedades v0.3 — Comandos de la Fase 2

### Migración

```powershell
dotnet ef migrations add Fase2Chunking --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
```

Crea `Tags` (índice único de Nombre), `NoteLinks` (índice único From+To) y `NoteTags` — esta última sin clase en el dominio: EF la genera por la relación N:N con *skip navigations* y nombra sus columnas por convención (`NotesId`, `TagsId`).

### 🐞 Bug instructivo #5 — AsNoTracking + asociar entidades = INSERT duplicado

Probando la UI (no en compilación) apareció un **500** al agregar un tag a una nota que ya tenía tags:

1. `SetTagsAsync` leía los tags existentes con el repositorio genérico, que usa `AsNoTracking()` (lectura barata).
2. Al hacer `note.Tags.Add(tagExistente)`, EF **no rastreaba** ese tag → lo consideró NUEVO → generó un `INSERT INTO Tags` con un nombre ya existente → violación del índice único → 500.

**Corrección:** parámetro `tracked` en `IRepository.ListAsync(...)`; las lecturas cuyo resultado se va a *asociar* a otra entidad piden `tracked: true`. **Lecciones:** (a) `AsNoTracking` es para leer-y-descartar, no para leer-y-conectar; (b) este bug es invisible compilando — solo aparece **ejecutando** con datos que ya existen, exactamente el caso que la plantilla obliga a probar.

### Probar la exportación por API

```powershell
# (con $h del login) markdown de una nota:
Invoke-RestMethod -Uri "http://localhost:5225/api/notes/<id>/markdown" -Headers $h
# → { fileName: "titulo.md", markdown: "---`nid: ..." }
```

Verificado contra el ejemplo del PRD §9: frontmatter YAML con `id` GUID, `tags` normalizados, `**Metáfora:**`, sección `## Conecta con` con `[[wikilinks]]`, y nombre de archivo saneado (`useEffect: efectos...` → `useEffect- efectos....md`, porque `:` no es válido en nombres de archivo).

### Nota de verificación del portapapeles

El navegador embebido de verificación automática **bloquea `clipboard-write`** (requiere gesto de usuario real), así que el botón "Copiar" se validó hasta el `GET /markdown → 200` + la lógica de fallback; la escritura final al portapapeles se confirma con un click en navegador normal.

### Limpieza de datos de la Fase 2

- Materia de prueba → `DELETE /api/subjects/{id}` (cascada: temas, notas, enlaces, NoteTags).
- Usuario `fase2.prueba@test.local` → utilidad temporal con la app detenida.
- Tags de prueba → borrados **por huérfanos** (`Id NOT IN (SELECT TagsId FROM NoteTags)`), no por nombre: los tags son globales y un barrido por nombre podría tocar datos reales.

---

## Novedades v0.4 — Comandos de las Fases 3 y 4

### Migración (una sola, con nombre honesto)

```powershell
# Primer intento: se llamó Fase3Repaso, pero incluía también las tablas de la
# Fase 4 (ambas fases se construyeron de corrido). Se revirtió y renombró:
dotnet ef migrations remove --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
dotnet ef migrations add Fases3y4RepasoYRoundTrip --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
```

`migrations remove` deshace la ÚLTIMA migración **si no se aplicó aún** a la BD (era el caso). Lección: el nombre de una migración es documentación — que diga la verdad.

### Verificación del ciclo SM-2 por API (salida real)

```
CARD OK: intervalo=0 (nace hoy)          → toda tarjeta nueva entra a la cola del día
REVIEW bien:    intervalo=1d  rep=1      → primer acierto: 1 día
REVIEW bien x2: intervalo=6d  rep=2      → segundo: 6 días (valores originales de SM-2)
REVIEW facil:   intervalo=20d ease=2.65  → 6 × 2.5 × 1.3 ≈ 20; ease sube
REVIEW otraVez: intervalo=0 rep=0 ease=2.45 → fallo: vuelve HOY y el ease baja
CALIF INVALIDA → 400
```

### Verificación del round-trip (la prueba reina del MVP)

1. Exportar la nota → el `.md` trae `#flashcards` con `pregunta :: respuesta ^4ca9c26d`.
2. "Editar en Obsidian" (en la prueba: string replace): cambiar el cuerpo, reescribir la respuesta de la tarjeta existente (conservando su `^marker`) y añadir una línea nueva sin marker.
3. `POST /api/import/markdown` → `notasAct=1 tarjNuevas=1 tarjAct=1`.
4. Comprobación clave: la tarjeta editada **conservó** `ease=2.45 rep=0` (su agenda tras el ciclo de repasos previo) y la nueva nació con `ease=2.5` en la cola de hoy. **El progreso de repaso sobrevivió al viaje** — exactamente lo que pide el PRD §5.9.

### 🐞 Bug instructivo #6 — records en proyecciones de GroupBy

`GET /api/stats` devolvía **500**: EF Core no puede traducir `new MateriaStatsDto(...)` (constructor posicional de un record) dentro de la proyección de un `GroupBy`. **Corrección:** proyectar a **tipo anónimo** (`new { g.Key.Name, Cantidad = g.Count() }`, eso sí es SQL) y mapear al DTO en memoria sobre las pocas filas ya agregadas. Tercer bug de la serie "compila perfecto, explota en runtime" — por eso cada endpoint se prueba ejecutando.

### Limpieza de las Fases 3-4

- Materia de prueba vía API → la cascada se llevó temas → notas → tarjetas → agendas → logs de repaso y las filas N:N.
- Video de prueba vía API; usuario `fase34.prueba@test.local` con la app detenida (utilidad temporal, filtro por `%@test.local` exacto). Comprobación final: `notas=0 tarjetas=0 pendientes=0` y solo la cuenta real en Users.

---

## Novedades v0.5.1 — Comandos de la Fase 5.1

### Adelanto D-31: ruta relativa + proxy de Vite

No hubo comandos nuevos de build; solo cambios de código:
- `frontend/src/shared/api/axiosClient.ts` → `baseURL: import.meta.env.VITE_API_URL ?? '/api'`.
- `frontend/vite.config.ts` → `server: { proxy: { '/api': 'http://localhost:5225' } }`.

Se levanta **igual que siempre** (backend `:5225` + `npm run dev`). La verificación clave fue que el registro/login siguiera funcionando: en las peticiones de red se vio `POST http://localhost:5173/api/auth/register → 200` — o sea, el navegador pega a su propio origen (`:5173`) y Vite reenvía al backend. Eso confirma el proxy.

### Verificación de la Fase 5.1 (por DOM/texto, no screenshot)

Los `computer{screenshot}` daban timeout (el repintado del timer del pomodoro cada 500 ms interfiere con la captura). **Lección:** en páginas con un intervalo activo, la verificación por `get_page_text` / `read_page` / `javascript_tool` es más fiable que la captura de imagen — y de hecho es la preferida para verificar texto y estructura. Se confirmó:
- Los 3 microtextos presentes en sus fases (notas, sin pantalla, metáfora).
- El acordeón `<WhyBox>` despliega (`aria-expanded=true`, panel visible) y se reutiliza en 2 sitios.
- Sin overflow horizontal en viewport móvil (375px): `document.documentElement.scrollWidth === window.innerWidth`.
- Consola sin errores.

### Limpieza de la Fase 5.1

- Materia `[TEST] Materia 51` vía API (`DELETE /api/subjects/{id}` → 204; cascada se llevó tema y nota de prueba).
- Usuario `fase51.prueba@test.local` con la app detenida (utilidad temporal).
- **Nota:** los datos de este proyecto NO están scoped por usuario (app de un solo usuario local), así que una cuenta de prueba VE los datos reales. Por eso todo dato de prueba lleva prefijo `[TEST]` / email `*@test.local` y se identifica por valor exacto; la cuenta y las materias reales (`test@test.com`, "Aprender a aprender") no se tocan.

---

## Novedades v0.5.3 — Comandos de la Fase 5.3

### Migración

```powershell
dotnet ef migrations add Fase53Planner --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
```

Crea `PlanDiarios` (índice único en `Fecha`) y `PlanItems` (FKs `SubjectId`/`TopicId` nullable con `ON DELETE SET NULL`).

### 🐞 Bug instructivo #7 — mutar una colección rastreada + Update() → 0 filas

El PUT de un plan (reemplazar sus ítems) devolvía **500** con `DbUpdateConcurrencyException: expected to affect 1 row(s), but actually affected 0`. Dos causas encadenadas:

1. **Primer intento:** cargué el plan rastreado, hice `plan.Items.Clear()` + re-`Add()`, y llamé `_plans.Update(plan)`. `Update()` marca TODO el grafo como `Modified` — incluidos los ítems recién agregados, que EF intenta **UPDATE-ar** (fila inexistente → 0 filas). Quitar `Update()` no bastó: mutar la colección de navegación dejaba el tracker en un estado ambiguo.
2. **Corrección definitiva:** operar EXPLÍCITAMENTE sobre la tabla — inyectar `IRepository<PlanItem>`, `Remove` los viejos y `AddAsync` los nuevos, sin tocar la navegación. Determinista y claro.

**Lección:** para "reemplazar hijos" en EF Core, borrar+insertar explícito es más predecible que `Clear()`+`Update()` sobre una entidad rastreada. Cuarto bug de la serie "compila perfecto, explota en runtime" — de nuevo apareció solo **ejecutando** (el POST funcionaba; solo el PUT fallaba).

### Verificación (API + navegador)

- API: `GET today` sin plan → 204; POST → 201 con nombres de materia/tema; POST duplicado mismo día → 409; 0 y 4 ítems → 400; PUT reemplaza ítems; **SetNull** verificado (borrar la materia deja el ítem con texto intacto y anclas null); DELETE → 204.
- Navegador: tablero muestra "Tu plan para hoy" con acceso directo; clic → Biblioteca con materia+tema preseleccionados; el límite de 3 deshabilita "+ tema"; guardar filtra filas vacías; sin overflow en móvil (375px); consola limpia.

### Limpieza de la Fase 5.3

- Planes de hoy y mañana por id + materia `[TEST] Materia 53c` vía API (cascada). Verificado: sin materias `[TEST]` remanentes, solo "Aprender a aprender".
- Usuario `fase53.prueba@test.local` con la app detenida.

---

## Novedades v0.5.2 — Comandos de la Fase 5.2

### Migración

```powershell
dotnet ef migrations add Fase52Recordatorios --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
```

Crea `Recordatorios` con índice único en `Tipo` (uno por tipo) y el enum guardado como texto.

### Verificación (API + navegador)

- API: GET vacío; POST RepasoNocturno/SesionDiaria; **POST duplicado por tipo → 409**; tipo inválido y hora "25:99" → 400; PUT cambia hora/activo; DELETE → GET vacío.
- Navegador: `/ajustes` guarda (crear + editar + toggle activo); **banner in-app dispara** al forzar el chequeo con la hora fijada al minuto actual (mensaje correcto por tipo); el × cierra el banner; recompensa (5.2c) visible en el cierre del pomodoro; sin overflow móvil (375px); consola limpia.

### ⚠️ Nota de verificación — checkboxes en pruebas automatizadas

Al probar el toggle "activo" por el navegador automatizado, un `form_input`/evento sintético sobre un `<input type=checkbox>` controlado por React **no siempre** registra en el estado; y combinar un evento sintético con un clic real puede TOGGLEAR dos veces (se cancelan). **Lección:** para checkboxes controlados por React, usar UN clic real (`element.click()`, que sí dispara el `onChange`) y verificar `element.checked` justo antes de guardar. No era bug de la app — el guardado envía correctamente `activo:true` con un solo clic limpio.

### Limpieza de la Fase 5.2

- Recordatorios de prueba vía API (`DELETE /reminders/{id}`) — **importante:** los recordatorios NO están scoped por usuario, así que un recordatorio de prueba dispararía también en la cuenta real; se borran explícitamente.
- Usuario `fase52.prueba@test.local` y `fase52ui.prueba@test.local` con la app detenida.

---

## Novedades v0.5.6 — Comandos de la Fase 5.6 (modo "siempre encendido")

### Paquete (first-party, pre-aprobado por el PRD §5.6b)

```powershell
dotnet add backend\Chunker.Api package Microsoft.Extensions.Hosting.WindowsServices
```

### Build unificado (backend sirve la web)

```powershell
.\scripts\build-web.ps1   # npm run build + copia dist → backend\Chunker.Api\wwwroot
```

Verificado con curl contra `:5225` (un solo proceso, sin Vite):
```
/health          → 200
/                → sirve index.html (SPA)
/biblioteca      → 200 + index.html (fallback SPA de react-router)
/admin/shutdown  → 401 sin token (autenticado)
/api/subjects    → 401 sin token (la API NO cae en el fallback)
```

### Registro del Servicio de Windows (lo hace el USUARIO, como admin — no lo hizo Claude)

```powershell
dotnet publish backend\Chunker.Api -c Release -o C:\chunker\publish
sc create ChunkerApi binPath="C:\chunker\publish\Chunker.Api.exe" start=auto
sc start ChunkerApi
```

Por decisión del usuario (D-28 + alcance), Claude implementó solo el **código** de 5.6; el registro del servicio y la migración de la BD a ruta absoluta quedan para el usuario con estos comandos y los scripts de `scripts/`.

### 🐞/⚠️ Nota instructiva #8 — tres trampas del Servicio de Windows (working directory)

Todas nacen del mismo hecho: **un Servicio de Windows NO hereda el directorio de trabajo de la terminal** (corre desde `C:\Windows\System32`). Aparecieron al montar el servicio de verdad (no compilando):

1. **Ruta del SQLite** — `Data Source=chunker.db` (relativa) crearía una BD **vacía** en System32. **Solución:** ruta ABSOLUTA en `appsettings.Production.json` (`Data Source=C:\chunker\chunker.db`, que el Servicio de Windows carga por ser entorno Production) + copiar ahí tu `chunker.db`. `AsegurarDirectorioSqlite` crea la carpeta, no copia datos.

2. **No encuentra `appsettings.json`** → el exe fallaba al arrancar con `System.InvalidOperationException: Falta la sección 'Jwt'`. ASP.NET lee la config desde el *working directory* (System32), no desde la carpeta del exe. **Solución:** `ContentRootPath = AppContext.BaseDirectory` en `WebApplicationOptions` (Program.cs) → la config se busca SIEMPRE junto al exe, en cualquier modo.

3. **Puerto equivocado** → `launchSettings.json` (que fija `:5225`) es de DESARROLLO y **no se publica**; sin él, Kestrel usa su puerto por defecto (`:5000`) y `:5225` "no responde". **Solución:** `"Urls": "http://localhost:5225"` en `appsettings.json` (sí se publica).

**Verificado ejecutando el exe publicado desde `C:\Windows\System32` con entorno Production**: `/health` → 200, `/` sirve la SPA, `/api/subjects` → 401. Los tres arreglos son necesarios y suficientes.

### 🐞 Bug instructivo #9 — `sc` es alias de `Set-Content` en PowerShell

Al registrar el servicio, `sc create ...` en PowerShell da `Set-Content: No se encuentra ningún parámetro...`: en PowerShell `sc` es un ALIAS de `Set-Content`, no la herramienta de servicios. **Solución:** usar `sc.exe` (con extensión) y con la sintaxis de espacio-tras-igual: `sc.exe create ChunkerApi binPath= "…" start= auto`. (Los `.bat` usan `sc` sin `.exe` y funcionan porque corren en cmd, donde `sc` sí es la herramienta.)

### Toast de Windows (WinRT vía PowerShell, D-28)

Verificado un toast de prueba: `powershell.exe` carga `Windows.UI.Notifications` (WinRT) y muestra un `ToastNotification` bajo el AppId de PowerShell. Sin librería NuGet. El `ReminderBackgroundService` lo invoca a la hora fijada.

---

## Novedades v0.5.4 — Comandos de la Fase 5.4 (práctica inteligente)

### Sin migración (verificado)

```powershell
dotnet ef migrations has-pending-model-changes --project backend\Chunker.Infrastructure --startup-project backend\Chunker.Api
# → "No changes have been made to the model since the last migration."
```

### Verificación con un puerto alterno (el servicio del usuario ocupaba :5225)

Como el usuario ya tenía el Servicio de Windows corriendo en `:5225` (y sin permisos de admin para detenerlo desde aquí), la 5.4 se verificó ejecutando el exe publicado en un **puerto alterno con BD temporal**, sin tocar el servicio ni la base real:

```powershell
$env:ConnectionStrings__Default="Data Source=...\test54.db"
& "...\publish\Chunker.Api.exe" --urls http://localhost:5226
```

`--urls` (argumento de línea de comandos) gana sobre el `Urls` de appsettings; `ConnectionStrings__Default` (env var) gana sobre appsettings.Production. Así el exe sirvió API + web 5.4 en `:5226` de forma aislada.

### Escenario de prueba (fabricar `ReviewLog`)

Para probar la priorización hubo que crear tarjetas **que quedaran due** con historial: se califican terminando en `otraVez` (que reprograma para HOY). Verificado:
- **Deliberada**: tarjeta con más fallos aparece primero.
- **Anti-ilusión**: una tarjeta con 3×`facil` (forzada due con un UPDATE directo de `ProximoRepaso` en la BD temporal) muestra `ilusionCompetencia:true`; las demás `false`.
- **Hard-start**: temas ordenados por dificultad (5 antes que 1).
- **Interleaving**: alterna 2 temas; auto-sugerencia sin `temas`; 1 solo tema → 409.

**Lección:** una tarjeta con racha de "fácil" naturalmente NO está due (se agenda lejos), así que para ver la señal anti-ilusión en una prueba rápida hay que adelantar su `ProximoRepaso` a mano — en uso real, la señal salta cuando esa tarjeta vuelve a vencer semanas después.

### Limpieza de la Fase 5.4

- Todo en BD temporal (`test54.db`), borrada al terminar. El servicio del usuario y su base real (`C:\chunker\chunker.db`) no se tocaron. `wwwroot` del repo quedó con el build 5.4 (artefacto; se regenera con `build-web.ps1`).

### Verificación del apagado (prueba destructiva controlada)

`POST /admin/shutdown` (autenticado) llamó `IHostApplicationLifetime.StopApplication()`; `/health` pasó a `000` (sin respuesta) y el indicador del frontend a rojo "servidor caído". Reencendido con `preview_start` (equivalente a `sc start` en dev). El usuario de prueba se borró aprovechando que el apagado dejó la app detenida.

### Limpieza de la Fase 5.6

- Usuario `fase56.prueba@test.local` con la app detenida (la dejó detenida el propio apagado).
- `wwwroot` quedó poblado con el build (artefacto del modo unificado); se regenera con `build-web.ps1`. No afecta el desarrollo (ahí se usa Vite en `:5173`).

## Novedades v0.6 — Comandos de la Fase 6 (bancos y rondas)

**Migración** (2 entidades nuevas: `PracticeRound`, `RoundAnswer` + la tabla de unión `RoundTopic`; el cambio de `Card.Answer` a 8000 NO reescribe la tabla en SQLite):
```powershell
cd backend
dotnet ef migrations add Fase6Rondas -p Chunker.Infrastructure -s Chunker.Api
# se aplica sola al arrancar (db.Database.Migrate() en Program.cs)
```

**Verificación aislada** (el servicio/instancia del usuario ocupaba `:5225`; se verificó en `:5226` con BD temporal, sin tocar `C:\chunker\chunker.db`):
```bash
# instancia dev en 5226 con BD temporal (sirve API + web compilada)
ASPNETCORE_ENVIRONMENT=Development \
ConnectionStrings__Default="Data Source=<scratch>/fase6-test.db" \
dotnet run --project backend/Chunker.Api --no-launch-profile --urls http://localhost:5226
```
Se ejercieron por HTTP los 27 casos de la Fase 6 (lote, rondas PorTema/Intercalada/Turbo, exportación, señal de dominio) + verificación en el navegador (escritorio y móvil). Consola limpia.

> Nota: el proxy de Vite (`vite.config.ts`) apunta fijo a `:5225`, así que para verificar contra la instancia aislada NO se usó `vite dev` (habría escrito en la base real); se usó el modo unificado (`build-web.ps1` + el backend sirviendo `wwwroot`) en `:5226`.

## Novedades v0.7 — Comandos de la Fase 7 (cronómetro y metáfora)

**Migración** (sin entidades nuevas: 3 campos en `PomodoroSessions` + 1 en `Cards`):
```powershell
cd backend
dotnet ef migrations add Fase7CronometroYMetafora -p Chunker.Infrastructure -s Chunker.Api
```

### ⚠️ Nota #10 — el default que genera EF para un enum nuevo NO sirve
Al añadir `PomodoroSession.Mode` (enum guardado como texto), EF generó la columna con
`defaultValue: ""` para las filas existentes. Una cadena vacía **no convierte** al enum:
al leer cualquier sesión histórica, EF Core lanzaría una excepción de conversión.

**Solución:** editar la migración a mano y poner el valor real de las filas históricas
(todas eran de temporizador):
```csharp
migrationBuilder.AddColumn<string>(
    name: "Modo", table: "PomodoroSessions", type: "TEXT",
    maxLength: 20, nullable: false,
    defaultValue: "Temporizador");   // ← NO "" (el default de EF)
```
Lección: al añadir una columna NOT NULL con conversión de tipo, **revisa siempre el
`Up()` generado**: el default de EF es el del tipo CLR, no el de tu dominio.

**Verificación aislada** (misma regla de siempre: puerto alterno y BD temporal):
```bash
ASPNETCORE_ENVIRONMENT=Development \
ConnectionStrings__Default="Data Source=<scratch>/fase6-test.db" \
dotnet run --project backend/Chunker.Api --no-launch-profile --urls http://localhost:5226
```
Se reutilizó a propósito la BD temporal de la Fase 6 (ya poblada) para que la migración
se aplicara **sobre datos existentes**, no sobre una base vacía. 33 aserciones por HTTP +
recorrido completo en el navegador (escritorio y móvil).

## Novedades v0.8 — Comandos de la Fase 8 (modo trabajo)

**Migración** (1 entidad nueva + 6 campos; de 15 a 16 entidades):
```powershell
cd backend
dotnet ef migrations add Fase8ModoTrabajo -p Chunker.Infrastructure -s Chunker.Api
```

### ⚠️ La trampa del default del enum, otra vez (ver nota #10)
`Subject.Type` volvió a generarse con `defaultValue: ""`, cadena que **no convierte** al
enum `SubjectType` y haría fallar la lectura de todas las materias existentes. Corregido
a mano a `defaultValue: "Estudio"`. Ya van dos fases seguidas con el mismo tropiezo:
**al añadir una columna NOT NULL con conversión de tipo, revisa siempre el `Up()`.**

### Nota #11 — comprobar un backfill SIN copiar la base de producción
```powershell
dotnet ef migrations script Fase7CronometroYMetafora Fase8ModoTrabajo -p Chunker.Infrastructure -s Chunker.Api
# → ALTER TABLE "Subjects" ADD "Tipo" TEXT NOT NULL DEFAULT 'Estudio';
```
`migrations script` imprime el SQL LITERAL que se ejecutará sobre la base real al
arrancar. Es la forma más directa de verificar un default/backfill antes de desplegar,
sin necesitar una copia de los datos de producción.

**Verificación aislada** (regla de siempre: puerto alterno y BD temporal):
```bash
ASPNETCORE_ENVIRONMENT=Development \
ConnectionStrings__Default="Data Source=<scratch>/fase6-test.db" \
dotnet run --project backend/Chunker.Api --no-launch-profile --urls http://localhost:5226
```
41 aserciones por HTTP + ciclo de trabajo completo en el navegador (escritorio y móvil).
Datos de prueba con prefijo `[TEST]`, borrados al terminar.

## Novedades v0.9 — Comandos de la Fase 9 (puente a Google Calendar)

**Dependencia nueva** (única de la fase, versión fijada):
```powershell
cd backend\Chunker.Infrastructure
dotnet add package Google.Apis.Calendar.v3 --version 1.75.0.4206
```

**Migración** (1 entidad nueva, sin tocar ninguna existente):
```powershell
cd backend
dotnet ef migrations add Fase9PuenteCalendario -p Chunker.Infrastructure -s Chunker.Api
```

### Nota #12 — comprobar si un tipo "viene en .NET" ANTES de diseñar con él
El PRD daba por hecho que `System.Security.Cryptography.ProtectedData` (DPAPI) venía
incluido. Se comprobó en 30 segundos compilando un archivo de prueba:
```bash
# archivo temporal que solo usa el tipo, y build del proyecto
dotnet build backend/Chunker.Infrastructure/Chunker.Infrastructure.csproj
# → error CS1069: 'ProtectedData' ... se ha reenviado al ensamblado
#   'System.Security.Cryptography.ProtectedData' (= hace falta el paquete NuGet)
```
El error **CS1069** es la pista exacta: "el tipo existe pero está en otro ensamblado".
Se resolvió con ASP.NET Data Protection (ya en el framework) y un `FrameworkReference`.

### Nota #13 — usar el framework de ASP.NET desde una biblioteca, sin paquetes
```xml
<ItemGroup>
  <FrameworkReference Include="Microsoft.AspNetCore.App" />
</ItemGroup>
```
Da acceso a Data Protection, `IHttpClientFactory`, etc. desde un proyecto
`Microsoft.NET.Sdk` normal. Ojo: deja **redundantes** paquetes que antes hacían falta
(salió `warning NU1510` por `Microsoft.Extensions.Options.ConfigurationExtensions`, que
se quitó para volver a 0 advertencias).

**Verificación aislada** — además del puerto alterno y la BD temporal, se redirigió la
carpeta de datos para **no tocar `C:\chunker`**:
```bash
ASPNETCORE_ENVIRONMENT=Development \
ConnectionStrings__Default="Data Source=<scratch>/fase9-test.db" \
Google__DatosPath="<scratch>/google-test" \
Google__ClientId="...falso..." Google__ClientSecret="...falso..." \
dotnet run --project backend/Chunker.Api --no-launch-profile --urls http://localhost:5226
```
Comprobado al terminar: `C:\chunker` sin ningún archivo de Google.

---

## Novedades v0.10 — Comandos de la Fase 10 (puente al planificador)

### Confirmar que la fase NO toca el esquema

El PRD exigía cero migraciones. No basta con "no creé ninguna": hay que probar que el modelo y la última migración siguen coincidiendo.

```bash
dotnet ef migrations has-pending-model-changes --project backend/Chunker.Infrastructure --startup-project backend/Chunker.Api
```

> `No changes have been made to the model since the last migration.`

### Verificar sobre una COPIA de la base real

Los datos de verdad son los que revelan los problemas de verdad (los 17 repasos vencidos, el `ReviewLog` vacío). Pero la base real no se toca nunca: se copia y se levanta en otro puerto.

```bash
cp /c/chunker/chunker.db "$SCRATCH/fase10-test.db"
```

```bash
ConnectionStrings__Default="Data Source=$SCRATCH\fase10-test.db" dotnet run --project backend/Chunker.Api --no-launch-profile --urls http://localhost:5226
```

### Los casos de aceptación del endpoint, de un tirón

```bash
echo "sin token:      $(curl -s -o /dev/null -w '%{http_code}' http://localhost:5226/api/puente)"
```

```bash
echo "ambas false:    $(curl -s -o /dev/null -w '%{http_code}' "http://localhost:5226/api/puente?incluirEvidencia=false&incluirSugerencias=false" -H "Authorization: Bearer $TOK")"
```

Resultado obtenido: `401` sin token · `400` con las dos mitades en false · `400` pidiendo evidencia de `2099-01-01` · `400` pidiendo sugerencias de `2020-01-01` · `400` con una fecha no parseable · `200` sin parámetros.

### ⚠️ El build falla con MSB3021/MSB3027 si el servidor de verificación sigue vivo

El error dice *"El archivo se ha bloqueado por: Chunker.Api (14888)"*. `POST /api/admin/shutdown` no siempre basta (el `dotnet run` puede relanzar). Hay que averiguar **quién** tiene el archivo antes de matar nada — en esta máquina también corre el Servicio de Windows con la base real:

```bash
powershell -Command "Get-CimInstance Win32_Process -Filter \"ProcessId=14888\" | ForEach-Object { \$_.CommandLine }"
```

Solo si la línea de comandos incluye `--urls http://localhost:5226` es el proceso de verificación:

```bash
powershell -Command "Stop-Process -Id 14888 -Force"
```

### Ver el JSON del contrato formateado

Sin Python en esta máquina, Node hace de `json.tool`:

```bash
curl -s http://localhost:5226/api/puente -H "Authorization: Bearer $TOK" | node -pe "JSON.stringify(JSON.parse(require('fs').readFileSync(0)),null,2)"
```

### Comprobar la página en móvil sin poder tomar capturas

El panel del navegador no estaba visible, así que la captura fallaba (*"the Browser pane is not displayed"*). La evidencia equivalente se obtiene leyendo el DOM: si nada sobresale del viewport, no hay desborde horizontal.

```js
[...document.querySelectorAll('main *')].filter(e => e.getBoundingClientRect().right > window.innerWidth + 1)
```

> `[]` a 375 px de ancho, y `document.documentElement.scrollWidth === window.innerWidth`.

---

## Novedades v0.11 — Comandos de la Fase 11 (cerrar el ciclo)

### ⚠️ Borrar el archivo de una migración NO deshace su rastro

Al añadir una columna que faltaba hubo que rehacer la migración. El primer intento fue borrar el `.cs` a mano y volver a generarla:

```bash
rm -f backend/Chunker.Infrastructure/Migrations/*Fase11MarcasDeRonda*.cs
```

Resultado: la migración nueva salió con **una sola columna** en vez de cuatro. El motivo es que `migrations add` también actualiza `ChunkerDbContextModelSnapshot.cs`, que describe el modelo "ya migrado". Borrar el archivo de la migración deja el snapshot adelantado, y el siguiente diff solo ve lo que cambió *desde* ese estado falso.

La forma correcta es dejar que EF revierta ambas cosas:

```bash
dotnet ef migrations remove --project backend/Chunker.Infrastructure --startup-project backend/Chunker.Api
```

(Si ya se borró a mano, hay que quitar del snapshot las propiedades sobrantes antes de regenerar. Se verifica mirando el SQL, no el archivo `.cs`.)

### Ver el SQL real antes de tocar nada

Una migración se juzga por el SQL que ejecuta, no por lo que parece en C#. Aquí interesaba confirmar que eran `ALTER TABLE ADD` y **no** una reconstrucción de la tabla (SQLite reescribe la tabla entera para ciertos cambios, y eso sobre datos reales es otra conversación):

```bash
dotnet ef migrations script Fase9PuenteCalendario Fase11MarcasDeRonda --project backend/Chunker.Infrastructure --startup-project backend/Chunker.Api
```

```
ALTER TABLE "RespuestasRonda" ADD "MarcadaEn" TEXT NULL;
ALTER TABLE "RespuestasRonda" ADD "MetaforaConProblema" INTEGER NOT NULL DEFAULT 0;
ALTER TABLE "RespuestasRonda" ADD "Observacion" TEXT NULL;
ALTER TABLE "RespuestasRonda" ADD "PreguntaConProblema" INTEGER NOT NULL DEFAULT 0;
```

Cuatro `ADD`, sin reconstrucción, y los booleanos con `DEFAULT 0` — sin la trampa del `defaultValue: ""` que apareció con los enums en las Fases 7 y 8.

### Comprobar si un endpoint lo llama alguien

Antes de dar por hecho que una capacidad del backend está disponible en la app, conviene buscar quién la invoca. Así se encontró el bug #17 (`PUT /cards/{id}` existía desde la Fase 3, sin ninguna pantalla que lo usara):

```bash
grep -rn "cards/\${id}\|cardsService.update" frontend/src --include=*.ts --include=*.tsx
```

Cero resultados = el endpoint está huérfano.

### Medir un resaltado que dura 2 segundos

El resaltado temporal de la tarjeta enlazada no se puede comprobar leyendo el DOM después: para cuando llega la comprobación, ya expiró. La primera medición dio "nunca se aplicó", que era falso.

Se resuelve instalando un `MutationObserver` **antes** de navegar (usando navegación SPA, que no recarga el contexto de JS):

```js
window.__vistos = []; window.__t0 = Date.now();
new MutationObserver(() => { if (document.querySelector('.resaltada')) window.__vistos.push(Date.now()); })
  .observe(document.body, { subtree: true, attributes: true, attributeFilter: ['class'] });
document.querySelector('.reportadas-card li a').click();
```

Resultado: aplicado a los **56 ms**, ausente a los 7,8 s. Confirmado sin depender de la suerte del muestreo.

### Escribir en un input controlado por React desde la consola

Asignar `input.value = 'x'` no dispara el `onChange` de React (React lee del *value tracker* interno). Para simular escritura de verdad hay que usar el setter nativo del prototipo y luego emitir el evento:

```js
const set = Object.getOwnPropertyDescriptor(window.HTMLTextAreaElement.prototype, 'value').set;
set.call(ta, '[TEST] respuesta'); ta.dispatchEvent(new Event('input', { bubbles: true }));
```

### Verificar que la página no scrollea en horizontal (y que la tabla sí)

En móvil, una tabla ancha debe scrollear **dentro de su caja**; la página nunca. Son dos comprobaciones distintas y conviene no confundirlas:

```js
({ paginaDesborda: document.documentElement.scrollWidth > window.innerWidth,
   tablaScrollea: (b => b.scrollWidth > b.clientWidth)(document.querySelector('.tabla-scroll')) })
```

> `{ paginaDesborda: false, tablaScrollea: true }` a 375 px — que es exactamente lo buscado.

---

## Novedades v0.12 — Comandos de la Fase 12 (bitácora de Estudio)

### Auditar quién LEE un campo antes de escribirlo desde otro sitio

La comprobación que decidió si esta fase era segura. Antes de dejar que el modo Estudio escribiera en un campo del modo Trabajo, hay que saber si alguna consulta asume implícitamente de quién es:

```bash
grep -rn "Journal\|bitacora" backend --include=*.cs | grep -v "Migrations/"
```

Resultado: solo el DTO, el mapeo y la escritura. **Nadie lo lee**, así que ninguna consulta podía romperse. Un `grep` de diez segundos convierte "creo que no rompe nada" en "sé que no rompe nada".

### Confirmar que subir un `HasMaxLength` NO toca el esquema

En SQLite las columnas `TEXT` no tienen límite físico, así que cambiar la longitud declarada suele ser solo metadato. "Suele" no basta:

```bash
dotnet ef migrations has-pending-model-changes --project backend/Chunker.Infrastructure --startup-project backend/Chunker.Api
```

> `No changes have been made to the model since the last migration.`

Ni siquiera generó una migración vacía: EF no ve diferencia alguna. La Fase 12 no toca la base.

### ⚠️ `build-web.ps1` imprime OK aunque `vite build` haya fallado

El síntoma fue que la página seguía sirviendo la versión anterior pese a un despliegue "correcto". El script no comprueba el código de salida de `vite build`: si la compilación falla, copia el `dist/` **anterior** y anuncia éxito.

Para ver el error real hay que compilar a mano:

```bash
npx vite build
```

> `✗ Build failed — Unterminated string  src/features/notes/pages/LibraryPage.tsx:200`

Y ojo: **`tsc --noEmit` pasaba sin quejarse** mientras esto fallaba. No son el mismo chequeo.

### Comprobar QUÉ código se está sirviendo de verdad

No basta con recargar y mirar la pantalla. Se comprueba el contenido del bundle que el servidor entrega:

```bash
grep -l "bitacora-card" backend/Chunker.Api/wwwroot/assets/*.js
```

Y desde el navegador, qué hash pide realmente la página (el `index.html` cacheado puede seguir apuntando al bundle viejo aunque en disco ya esté el nuevo):

```js
[...document.querySelectorAll('script[src]')].map(s => s.src.split('/').pop())
```

### Llegar a la pantalla de "foco terminado" sin esperar 25 minutos

El estado del ciclo se persiste en `localStorage`, así que se puede adelantar el reloj retrasando el inicio de la fase actual y recargando:

```js
const e = JSON.parse(localStorage.getItem('chunker_pomodoro'));
e.faseInicioMs = Date.now() - 26 * 60 * 1000;
localStorage.setItem('chunker_pomodoro', JSON.stringify(e));
location.reload();
```

Sirve igual para saltarse el descanso y comprobar que el `complete` del final llega sin `409`. Es una manipulación del cliente, no de la base: el backend recibe exactamente lo que recibiría en un ciclo real.

## Novedades v0.9 — Comandos del change "aislar-base-de-prueba"

Hasta ahora cada verificación final se armaba a mano con variables de entorno (`ConnectionStrings__Default=...`, `--urls http://localhost:5226`, ver secciones de Fases 6/7/9/10 arriba). Desde este change hay un entorno `Testing` de primera clase: un solo comando repetible, sin recordar nada.

```powershell
.\scripts\build-web.ps1                                         # web → wwwroot
dotnet run --project backend\Chunker.Api --launch-profile test  # :5226, entorno Testing, chunker-test.db
```

- `appsettings.Testing.json` fija `Data Source=chunker-test.db` + puerto `5226`; se hereda JWT/logging de `appsettings.json`.
- El launch profile `test` (`Properties/launchSettings.json`) fija `ASPNETCORE_ENVIRONMENT=Testing` y `applicationUrl=http://localhost:5226`.
- `chunker-test.db` (y `-wal`/`-shm`) **ya queda gitignored** por la regla genérica `*.db` del `.gitignore` — no hizo falta agregar nada.
- **Guard por código** (`TestingDatabaseGuard`, en `Chunker.Application.Services`): si en entorno `Testing` la cadena de conexión resolviera a `C:\chunker` (base real) o al nombre `chunker.db` (base de dev), el arranque **aborta con excepción** antes de migrar. Es una función PURA testeada en `Chunker.Tests/TestingDatabaseGuardTests.cs` — no depende de que quien verifica recuerde no apuntar a la base real.

⚠️ **Trampa del proxy de Vite:** `vite.config.ts` apunta fijo a `:5225`. Para verificar con navegador **no se usa `vite dev`** (si el Servicio de Windows está corriendo en `:5225`, el proxy pegaría ahí, contra la base real) — se usa el modo unificado de arriba, en `:5226`.

## Novedades — Comandos del change "carga-en-bloque-de-curso"

Carga en bloque de un curso estudiado offline: `POST /api/import/course` y la sección "Cargar un curso estudiado offline" en la página Importar. Verificación final contra la base aislada (`:5226`, entorno `Testing`).

```powershell
.\scripts\build-web.ps1                                         # web → backend/Chunker.Api/wwwroot
dotnet run --project backend\Chunker.Api --launch-profile test  # :5226, entorno Testing, chunker-test.db
```

⚠️ **Trampa del `wwwroot` con `dotnet run`:** `Program.cs` fija `ContentRootPath = AppContext.BaseDirectory` (la carpeta `bin`), no la del proyecto. `build-web.ps1` copia el build a `backend/Chunker.Api/wwwroot`, pero `dotnet run` sirve estáticos desde `bin/Debug/net10.0/wwwroot`, así que la web da 404 (`/`, `/index.html`, `/importar`) aunque la API responda. Solución para verificar: copiar `wwwroot` a la carpeta `bin` y **reiniciar** la API (el proveedor de estáticos se crea al arrancar; copiar sin reiniciar sigue dando 404):
```bash
BIN=$(ls -d backend/Chunker.Api/bin/*/net*/ | head -1)
rm -rf "$BIN/wwwroot" && cp -r backend/Chunker.Api/wwwroot "$BIN/wwwroot"
```
Los `bin/` son artefactos gitignored (no se commitean).

- Login en la verificación de navegador: en la pestaña de prueba `localStorage` estaba bloqueado (`SecurityError`), así que se entró por el formulario de `/login` con el usuario `@test.local` de prueba, no inyectando el token.
- Al cerrar: detener solo la API del puerto 5226 (`Get-NetTCPConnection -LocalPort 5226`) y borrar `chunker-test.db` (+ `-wal`/`-shm`). No tocar el proceso de :5225.

## Novedades — Comandos del change "separar-practica-y-repaso-espaciado"

Aprobar un tema y devolverlo a la práctica (el estado de aprobación vive en la tarjeta, la acción se ejerce sobre el tema):

- `POST /api/topics/{id}/approve` → **204**. Aprueba las tarjetas del tema que estaban en práctica (quedan en el repaso espaciado) y resiembra el primer repaso de las que no tenían historial. **404** si el tema no existe.
- `POST /api/topics/{id}/return-to-practice` → **204**. Devuelve las tarjetas aprobadas del tema a la práctica, conservando intervalo, factor e historial. **404** si el tema no existe.

```powershell
# Aprobar un tema (sin cuerpo):
Invoke-RestMethod -Method Post -Uri "http://localhost:5226/api/topics/$temaId/approve" -Headers $h
# Devolverlo a la práctica:
Invoke-RestMethod -Method Post -Uri "http://localhost:5226/api/topics/$temaId/return-to-practice" -Headers $h
```

- La cola de repaso (`GET /api/reviews/due`) y los conteos por materia pasan a incluir **solo tarjetas aprobadas**: una tarjeta en práctica y vencida no aparece.
- Verificación final contra la base aislada (`:5226`, entorno `Testing`), nunca la real; datos `[TEST]` y `*@test.local`.

## Novedades — Comandos del change `confirmacion-feedback-y-pausa-pomodoro`

**Migración con backfill** (design.md D2: ninguna sesión histórica puede quedar
`PendienteDeCierre`, porque ese estado exige una decisión del usuario que una fila
vieja no puede dar):
```powershell
cd backend
dotnet ef migrations add EstadoDePomodoroConBackfill -p Chunker.Infrastructure -s Chunker.Api
```
El `Up()` agrega `Estado`/`PausadoEn` y corre un `UPDATE` que reproduce EXACTAMENTE la
regla vieja de inferencia (`CompletedAt != null → Completo`, si no → `Cancelado`) para
que ninguna sesión pasada cambie de sentido al desplegar. Mismo cuidado que ya exigió
`AprobacionDeTarjetaConBackfill` — verificar el SQL real con
`dotnet ef migrations script`, no solo leer el `.cs`.

### 🐞 Bug encontrado por el `tester` — `AddDistractionAsync` seguía mirando `CompletedAt`, no `Status`

**Causa:** el cambio de alcance de esta fase (design.md D1) reemplaza el binario
`CompletedAt` nulo/con fecha por un enum `PomodoroStatus` explícito con seis valores.
`AddDistractionAsync` (anotar una distracción durante el foco) había quedado con su
guarda ORIGINAL — `if (session.CompletedAt != null) throw ConflictException` — que ya
no alcanza: con el estado nuevo, una sesión `Pausada` o `PendienteDeCierre` **también**
tiene `CompletedAt == null` (solo `Completo`/`Incompleto`/`Cancelado` lo setean), así
que el código viejo seguía aceptando distracciones en una sesión pausada o pendiente de
cierre, donde el usuario no está activamente enfocado.

**Corrección:** la guarda pasa a leer el campo de primera clase que esta misma fase
introdujo: `if (session.Status != PomodoroStatus.InProgress) throw ConflictException`.
Deja un comentario explícito en el código (`PomodoroService.cs`) anclando el porqué,
para que no se repita el mismo descuido en el próximo lugar que siga mirando
`CompletedAt` de memoria.

**Lección:** al migrar un campo de "¿existe un valor?" a "¿tiene el valor correcto?",
no basta con corregir las consultas que el `design.md` lista explícitamente (D7 ya
señalaba métricas/racha/puente) — hay que auditar TODO lector del campo viejo, incluidos
los que viven en el mismo servicio y no en una capa de reporting. Un `grep` de
`CompletedAt` sobre `Chunker.Application`/`Chunker.Infrastructure` antes de cerrar la
fase es más barato que depender de que el tester lo encuentre.

## Novedades — polish-ui-and-ux

**Notas de toda una materia, con el nombre del tema** (`GET /api/subjects/{id}/notes`).
Alimenta la Biblioteca cuando se filtra solo por materia. Devuelve `NoteDto[]`; cada nota
trae `topicName` (en las demás rutas de notas ese campo va `null`).
```bash
# $TOK = token del login (ver sección 5); $SUBJECT = id de una materia
curl -s http://localhost:5226/api/subjects/$SUBJECT/notes -H "Authorization: Bearer $TOK"
# → [{"id":"...","title":"...","topicName":"[TEST] Tema", "createdAt":"2026-10-24T00:30:00Z", ...}]
# materia inexistente → 404
```

**Cola de repaso** (`GET /api/reviews/due`): cada tarjeta suma dos campos (camelCase en el JSON).
- `isNew` (`bool`): tarjeta con pocas repeticiones.
- `intervalPreview` (`{ again, hard, good, easy }`, días hasta el próximo repaso según cada
  calificación): solo viene si `isNew` es `true`; en las maduras es `null`.
```bash
curl -s http://localhost:5226/api/reviews/due -H "Authorization: Bearer $TOK"
# → [{"cardId":"...","isNew":true,"intervalPreview":{"again":0,"hard":1,"good":1,"easy":2}, ...}]
```

**Campos nuevos en DTOs existentes** (aditivos, con valor por defecto; no rompen a quien ya los lee):
- `HardStartTopicDto` (temas sugeridos para empezar por lo difícil): `cards` (total de tarjetas
  del tema) y `cardsInPractice` (las que siguen sin aprobar). Practicar los usa para el chip
  "aprobado" / "N en práctica" y para avisar si la ronda pedida supera lo disponible.
- `NoteDto.topicName`: solo lo rellena `GET /api/subjects/{id}/notes`.

**Fechas en UTC con `Z`.** Todo `DateTime` que sale de la API se serializa como instante UTC
(`2026-10-24T00:30:00Z`), gracias a un conversor de EF (`UtcKindDateTimeConverter` en
`ChunkerDbContext`) que marca el `Kind` al leer. El frontend las convierte a hora local en
`shared/dates/dates.ts`. Los DTOs del puente (`DateTimeOffset`/`DateOnly`) NO cambian de formato.
Verificación sin levantar el servidor (usa la fábrica en memoria de los tests):
```powershell
cd backend
dotnet test Chunker.Tests --filter "FullyQualifiedName~UtcDateTime|FullyQualifiedName~SubjectNotesEndpoint|FullyQualifiedName~CardDueIntervalPreview|FullyQualifiedName~TopicCardsInPractice"
# → Correctas: 14
```
La verificación de estos `curl` contra la base aislada `:5226` queda para la tarea 14.2.

## Novedades — Comandos del change `unify-design-system-across-app`

Bugs que aparecieron al verificar (causa → corrección):
- **"¿por qué?" y "quitar" salían como botón y se manchaban de teal al pasar el puntero.** El
  relieve de base tiene especificidad ~(0,9,1) y pisaba `.porque-trigger`; además
  `button:hover:not(:disabled)` ganaba a `.porque-trigger:hover`. → se excluyeron de la lista de
  `:not()` y sus reglas de hover llevan `:not(:disabled)` para igualar la especificidad.
- **Marca del checkbox descentrada.** `.check input { width: 1.05rem }` ganaba por orden a la
  regla global y dejaba la casilla en 16,8px con la marca puesta para 18px. → se borró esa regla
  y la marca se centra con `left: 50%` / `translate(-50%, -50%)`.
- **Casilla de 93px en la pantalla de mezclas.** `.row-form input { flex: 1 1 180px }` la
  estiraba. → esa regla excluye `checkbox` y `radio`. Las etiquetas con casilla van en fila
  (`label:has(> input[type='checkbox'])`).
- **Enlaces del desplegable "Más" subrayados.** Al pasar `.app-nav a` a `.app-nav > a` dejaron de
  heredar `text-decoration: none`. → se fijó en `.app-nav-menu a`.
- **Opción elegida de Estudiar: texto ilegible.** El subtítulo `.muted` quedaba gris sobre el teal
  sólido. → `.modo-opcion span` hereda el color.

Verificación contra la base aislada (el procedimiento de siempre no alcanzó):
```bash
dotnet run --project backend/Chunker.Api --launch-profile test   # :5226, entorno Testing
```
El backend en `Testing` solo sirve la web si `wwwroot` existe **al arrancar**; si no, `/` da 404 y
hay que reiniciarlo. Alternativa sin tocarlo: un Vite temporal con el proxy apuntando a `:5226`
(config fuera del repo, `server.proxy` de `/api`, `/health` y `/admin` a `http://localhost:5226`)
en otro puerto. `scripts/build-web.ps1` puede terminar con error por el aviso de tamaño de chunk
de Vite (sale por stderr); el build en sí funciona.
