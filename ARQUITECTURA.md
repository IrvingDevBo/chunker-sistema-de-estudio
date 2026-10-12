# 🏛️ ARQUITECTURA.md — Chunker (Fase 0)

## Qué tipo de arquitectura es (honestamente)

Un **monolito modular**: un solo proceso backend (.NET) con Clean Architecture interna + una SPA (React). **No** son microservicios y no deberían serlo: es una app personal local-first; separar en servicios agregaría red, orquestación y fallos distribuidos sin ganar nada. La disciplina de capas da los mismos beneficios de mantenibilidad que se buscan con microservicios, al costo correcto.

---

## 1. Backend — capas y regla de dependencias

```mermaid
flowchart TB
    subgraph API["Chunker.Api (capa externa)"]
        C[Controllers<br/>Auth, Subjects]
        MW[ExceptionHandlingMiddleware]
        PRG[Program.cs<br/>composition root]
    end
    subgraph INF["Chunker.Infrastructure"]
        DB[(SQLite<br/>chunker.db)]
        CTX[ChunkerDbContext<br/>EF Core + IUnitOfWork]
        REPO[Repository&lt;T&gt; / UserRepository]
        SEC[PasswordHasher PBKDF2<br/>JwtTokenGenerator]
    end
    subgraph APP["Chunker.Application"]
        SVC[AuthService / SubjectService]
        VAL[Validadores FluentValidation]
        DTO[DTOs + Mappings]
        IFACE[Interfaces:<br/>IRepository, IUnitOfWork,<br/>IPasswordHasher, IJwtTokenGenerator]
    end
    subgraph DOM["Chunker.Domain (núcleo)"]
        ENT[Entity, User, Subject,<br/>Topic, Note]
    end

    C --> SVC
    MW -.envuelve.- C
    PRG -.registra DI.- INF
    SVC --> IFACE
    SVC --> DTO
    SVC --> VAL
    REPO -.implementa.-> IFACE
    SEC -.implementa.-> IFACE
    CTX --> DB
    REPO --> CTX
    APP --> DOM
```

**Regla de oro:** las flechas de dependencia solo apuntan hacia adentro (API→App→Domain; Infrastructure implementa contratos de Application). Domain no tiene ni un `using` de framework.

**Por qué así:** la lógica de estudio (chunking, SM-2 en Fase 3) vivirá en el centro, testeable sin BD ni HTTP; los detalles (SQLite, JWT) son reemplazables en los bordes.

## 2. Frontend — features y flujo de datos

```mermaid
flowchart LR
    subgraph app["Composición (main.tsx)"]
        BR[BrowserRouter] --> AP[AuthProvider<br/>Context API] --> RT[Routes]
    end
    subgraph auth["features/auth"]
        LP[LoginPage / RegisterPage]
        PR[ProtectedRoute]
        UA[useAuth]
        AS[authService]
    end
    subgraph subjects["features/subjects"]
        DP[DashboardPage]
        US[useSubjects]
        SS[subjectsService]
    end
    subgraph shared["shared/api"]
        AX[axiosClient<br/>interceptores JWT]
    end

    RT --> LP
    RT --> PR --> DP
    LP --> UA --> AP
    DP --> US --> SS --> AX
    AS --> AX
    AX -->|HTTP + Bearer| API[(Chunker.Api :5225)]
```

Cada feature es autocontenida (páginas + hooks + servicios + tipos). Lo único compartido es el cliente axios, que centraliza el token: las features no saben que existe la autenticación.

## 3. Flujo clave: registro/login y request autenticada

```mermaid
sequenceDiagram
    participant U as Usuario
    participant R as React (5173)
    participant A as API (5225)
    participant S as AuthService
    participant D as SQLite

    U->>R: completa formulario de registro
    R->>A: POST /api/auth/register
    A->>S: RegisterAsync(dto)
    S->>S: FluentValidation (400 si falla)
    S->>D: ¿email existe? (409 si sí)
    S->>S: PBKDF2 hash + salt
    S->>D: INSERT User (Unit of Work)
    S-->>A: AuthResponseDto(token JWT firmado)
    A-->>R: 200 { token, userId, email, nombre }
    R->>R: localStorage ← token · Context ← usuario
    Note over R: navega al dashboard (ruta protegida pasa)

    U->>R: crea una materia
    R->>A: POST /api/subjects<br/>(interceptor adjunta Bearer token)
    A->>A: JwtBearer valida firma/emisor/expiración<br/>→ 401 si no cuadra ([Authorize])
    A->>D: INSERT Subject
    A-->>R: 201 Created + SubjectDto
```

## 4. Flujo del error (middleware global)

```mermaid
flowchart LR
    REQ[Request] --> MW[ExceptionHandlingMiddleware]
    MW --> CTRL[Controller → Servicio]
    CTRL -->|ValidationException| E400[400 + errores por campo]
    CTRL -->|UnauthorizedException| E401[401]
    CTRL -->|NotFoundException| E404[404]
    CTRL -->|ConflictException| E409[409]
    CTRL -->|Exception| E500[500 genérico<br/>detalle solo al log]
    CTRL -->|OK| RES[Respuesta normal]
```

Los servicios lanzan excepciones **semánticas** (idioma de negocio); un único middleware las traduce a HTTP con formato uniforme `{ mensaje, errores }`. El frontend tiene el simétrico: `getApiErrorMessage` + interceptor de response para 401.

## 5. Modelo de datos (Fase 0)

```mermaid
erDiagram
    USER {
        guid Id PK
        string Email UK
        string PasswordHash
        string Nombre
        datetime CreatedAt
    }
    SUBJECT {
        guid Id PK
        string Nombre
        string Descripcion
        string Color
        datetime CreatedAt
    }
    TOPIC {
        guid Id PK
        guid SubjectId FK
        string Nombre
        int Dificultad
        datetime CreatedAt
    }
    NOTE {
        guid Id PK
        guid TopicId FK
        string Titulo
        string Cuerpo
        string Metafora
        int Dificultad
        string ContentHash
        datetime CreatedAt
        datetime UpdatedAt
    }
    SUBJECT ||--o{ TOPIC : "1:N (cascada)"
    TOPIC ||--o{ NOTE : "1:N (cascada)"
```

Los `Id` son **Guid** a propósito: viajan en el frontmatter de los `.md` exportados a Obsidian y anclan el round-trip sin perder progreso de repaso (PRD §5.9). `Note.ContentHash` (SHA-256) detectará conflictos al reimportar. `Topic` y `Note` ya existen en el esquema aunque su CRUD llega en fases 1–2: así la migración inicial refleja el modelo base completo del PRD.

## 6. Puertos y comunicación

| Pieza | URL | Notas |
|---|---|---|
| API | `http://localhost:5225` | perfil `http` de launchSettings |
| Swagger | `http://localhost:5225/swagger` | solo en Development |
| Frontend dev | `http://localhost:5173` | Vite; permitido por CORS en la API |

CORS está restringido exactamente a `http://localhost:5173` (no `*`): el token viaja por header, y limitar el origen es parte de la higiene aunque sea local.

---

## Novedades v0.2 — Fase 1

### 7. Máquina de estados del ciclo Pomodoro (frontend)

```mermaid
stateDiagram-v2
    [*] --> Setup: /estudiar sin ciclo activo
    Setup --> Foco: POST /api/pomodoros<br/>(registra StartedAt)
    Foco --> Notas: tiempo agotado (auto + beep)
    Foco --> [*]: cancelar (CompletedAt queda null)
    Notas --> SinPantalla: guardar nota (POST /api/notes)<br/>o "descansar sin nota" (MANUAL)
    SinPantalla --> Terminado: tiempo agotado (auto + beep)<br/>POST /pomodoros/{id}/complete
    Terminado --> Foco: "otro pomodoro"<br/>(POST /api/pomodoros nuevo)
    Terminado --> [*]: "terminar por hoy"
```

**Dónde vive cada cosa:** la mecánica del tiempo y las transiciones en `usePomodoroTimer` (hook); la orquestación (beeps, llamadas API, qué renderizar) en `EstudiarPage`; cada fase es su propio componente (`FocusPhase`, `NotesPhase`, `BreakPhase`). El backend NO tiene timer: solo registra hechos (`StartedAt`, `CompletedAt`, distracciones) — el tiempo es asunto de la UI.

**Robustez:** el estado del ciclo (fase + timestamp de inicio) se persiste en localStorage; el tiempo restante es `duración − (Date.now() − inicio)`. F5, cambio de pestaña o suspensión no lo afectan (verificado en ejecución).

### 8. Modelo de datos ampliado (Fase 1)

```mermaid
erDiagram
    SUBJECT ||--o{ TOPIC : "1:N"
    TOPIC ||--o{ NOTE : "1:N"
    SUBJECT ||--o{ POMODORO_SESSION : "1:N"
    TOPIC ||--o{ POMODORO_SESSION : "1:N"
    POMODORO_SESSION ||--o{ DISTRACTION : "1:N"
    POMODORO_SESSION {
        guid Id PK
        guid SubjectId FK
        guid TopicId FK
        int FaseFocoMin
        int FaseNotasMin
        int FaseSinPantallaMin
        datetime StartedAt
        datetime CompletedAt "null = abandonada"
    }
    DISTRACTION {
        guid Id PK
        guid PomodoroSessionId FK
        string Texto
        datetime CreatedAt
    }
```

Las duraciones se guardan EN la sesión (no solo en la config): si mañana cambias 25→30, el histórico sigue diciendo la verdad de cada sesión pasada. Todas las relaciones nuevas borran en cascada (el histórico pertenece a su materia/tema).

---

## Novedades v0.3 — Fase 2

### 9. Modelo de datos del chunking completo

```mermaid
erDiagram
    NOTE ||--o{ NOTE_LINK : "From (salientes)"
    NOTE ||--o{ NOTE_LINK : "To (entrantes)"
    NOTE }o--o{ TAG : "N:N vía NoteTags (tabla gestionada por EF)"
    NOTE_LINK {
        guid Id PK
        guid FromNoteId FK
        guid ToNoteId FK "único (From,To)"
    }
    TAG {
        guid Id PK
        string Nombre UK "normalizado en minúsculas"
    }
```

`NoteLink` es una relación de Notes consigo misma (dos FKs con roles From/To). `NoteTags` no tiene clase en el dominio: EF la administra (skip navigations).

### 10. Flujo de exportación a Obsidian

```mermaid
sequenceDiagram
    participant U as Usuario (Biblioteca)
    participant R as React
    participant A as API
    participant X as NoteMarkdownExporter (función pura)
    participant O as Obsidian

    U->>R: click "📋 Copiar markdown"
    R->>A: GET /api/notes/{id}/markdown
    A->>A: NoteRepository.GetWithDetailsAsync<br/>(Include tags, enlaces, tema→materia)
    A->>X: Generar(nota)
    X-->>A: frontmatter YAML + cuerpo + [[wikilinks]]
    A-->>R: { fileName, markdown }
    R->>R: navigator.clipboard.writeText (con fallback)
    U->>O: pegar en una nota nueva del vault
    Note over O: el id del frontmatter ancla el<br/>round-trip de la Fase 4
```

La generación vive en el backend (una sola fuente de verdad del formato, decisión 14 en CONCEPTOS.md); el frontend solo transporta el texto al portapapeles.

---

## Novedades v0.4 — Fases 3 y 4 (MVP completo)

### 11. Modelo de datos del repaso y las referencias

```mermaid
erDiagram
    NOTE ||--o{ CARD : "1:N (una nota genera tarjetas)"
    CARD ||--|| REVIEW_SCHEDULE : "1:1 (agenda anclada a la tarjeta)"
    CARD ||--o{ REVIEW_LOG : "1:N (historial para FSRS v2)"
    NOTE }o--o{ VIDEO_REFERENCE : "N:N vía NoteVideoReferences"
    CARD {
        guid Id PK "^marker = 8 hex del Id"
        guid NoteId FK
        string Pregunta
        string Respuesta
    }
    REVIEW_SCHEDULE {
        guid Id PK
        guid CardId FK "índice único = 1:1"
        int Intervalo "días"
        double EaseFactor "2.5 inicial, mín 1.3"
        int Repeticiones
        datetime ProximoRepaso
    }
    IMPORT_LOG {
        guid Id PK
        string ArchivoNombre
        datetime Fecha
        int NotasActualizadas
        int TarjetasAgregadas
        int TarjetasActualizadas
    }
```

### 12. Flujo del round-trip completo (app ↔ Obsidian)

```mermaid
sequenceDiagram
    participant A as App (Biblioteca)
    participant O as Obsidian (vault)
    participant I as ImportService

    A->>A: exportar nota (id GUID en frontmatter,<br/>tarjetas con ^marker)
    A->>O: copiar/pegar .md
    Note over O: editas el cuerpo, corriges una tarjeta,<br/>agregas "pregunta :: respuesta" nueva
    O->>I: /importar (pegar o subir .md)
    I->>I: MarkdownParser.Parse (función pura)
    I->>I: nota por id → ¿difiere? gana el .md
    I->>I: tarjeta con ^marker conocido →<br/>actualiza Q/A, CONSERVA agenda SM-2
    I->>I: tarjeta sin ^marker → se crea, entra HOY
    I-->>A: resumen + ImportLog por archivo
```

### 13. Flujo del repaso espaciado

```mermaid
flowchart LR
    B[Biblioteca:<br/>crear tarjeta] -->|nace agendada HOY| Q[(Cola del día<br/>mezclada entre materias)]
    Q --> P[Pregunta sola<br/>recuerdo activo]
    P --> R[Mostrar respuesta]
    R --> C{Autoevaluación}
    C -->|otra vez| Q
    C -->|difícil ×1.2| S[SM-2 recalcula<br/>ProximoRepaso]
    C -->|bien 1d→6d→×ease| S
    C -->|fácil ×ease×1.3| S
    S --> L[(ReviewLog<br/>historial p/ FSRS v2)]
```

El timer del pomodoro y el scheduler del repaso son simétricos en diseño: la POLÍTICA es pura (Sm2Scheduler / usePomodoroTimer) y la MECÁNICA (I/O, HTTP) vive alrededor.

---

## Novedades v0.5.1 — Fase 5.1 (refuerzo pedagógico) + ruta relativa

### 14. Ruta relativa `/api` en los dos modos (D-31)

La Fase 5.1 no cambió la arquitectura de capas (es frontend puro), pero adelantó un cambio de **despliegue** que sí conviene diagramar, porque altera cómo el navegador alcanza la API:

```mermaid
flowchart TB
    subgraph dev["Desarrollo (hoy)"]
        B1[Navegador] -->|/api/...| V[Vite :5173]
        V -->|proxy server-side| A1[Backend :5225]
        V -->|HTML/JS/CSS| B1
    end
    subgraph prod["Producción local — modo siempre encendido (Fase 5.6, futuro)"]
        B2[Navegador] -->|/api/...| A2[Backend :5225<br/>sirve web + API]
        A2 -->|wwwroot: build de Vite| B2
    end
```

En ambos casos el código del frontend pide a `/api` (ruta relativa): en desarrollo el proxy de Vite lo reenvía; en producción local es el mismo origen. Un solo `axiosClient` sirve para los dos; desaparece el CORS en desarrollo. Esto **contradice el supuesto de "puertos separados"** del estado del sistema, por eso se documenta como decisión D-31.

### 15. Dónde vive el refuerzo pedagógico (frontend puro)

No hay endpoints ni entidades nuevas. El componente `<PorQue>` (shared) y los microtextos viven en los componentes de presentación existentes:

```mermaid
flowchart LR
    PQ["&lt;PorQue&gt;<br/>(shared/components)"] --> NP[NotesPhase<br/>recuerdo activo]
    PQ --> ND[NoteDetail<br/>metáfora]
    NP -.microtexto + prompt Feynman.- Fey[consigna en pantalla<br/>sin persistir · D-27]
    BP[BreakPhase<br/>modo difuso] -.microtexto estático.- BP
```

Coherente con la regla de oro: el refuerzo es capa de presentación; `Domain`/`Application`/`API` no se tocaron.

---

## Novedades v0.5.3 — Fase 5.3 (planner nocturno)

### 16. Modelo de datos del planner

```mermaid
erDiagram
    PLAN_DIARIO ||--o{ PLAN_ITEM : "1:N (cascada)"
    PLAN_ITEM }o--o| SUBJECT : "ancla opcional (SetNull)"
    PLAN_ITEM }o--o| TOPIC : "ancla opcional (SetNull)"
    PLAN_DIARIO {
        guid Id PK
        date Fecha UK "1 plan por día"
        datetime CreatedAt
    }
    PLAN_ITEM {
        guid Id PK
        guid PlanDiarioId FK
        string Texto "obligatorio"
        guid SubjectId FK "nullable"
        guid TopicId FK "nullable"
    }
```

Contraste con el resto del modelo (todo Cascade): las anclas del ítem son **SetNull** — borrar la materia/tema conserva el ítem y solo anula la referencia.

### 17. Flujo del planner (ritual nocturno → arranque del día siguiente)

```mermaid
sequenceDiagram
    participant U as Usuario
    participant P as /planificar
    participant A as API
    participant T as Tablero (/)

    Note over U,P: Noche: al cerrar el estudio
    U->>P: elige 1–3 temas para MAÑANA (ancla opcional)
    P->>A: POST /plans { fecha: mañana, items }
    Note over A: 1 plan por fecha (índice único; 409 si ya existe → PUT)
    Note over U,T: Día siguiente
    U->>T: abre el tablero
    T->>A: GET /plans/today (fecha local)
    A-->>T: plan con ítems + nombres de materia/tema
    T->>T: ítem anclado → enlace a /biblioteca?subject=&topic=
```

Regla de oro respetada: la lógica (1 por día, coherencia de anclas, "hoy" local) vive en `Application` (`PlanService`); el controller es delgado; `Domain` no gana dependencias.

---

## Novedades v0.5.2 — Fase 5.2 (recordatorios)

### 18. Flujo de la señal de hábito (cliente hoy, servidor en 5.6)

```mermaid
flowchart TB
    subgraph now["Fase 5.2 — disparo CLIENTE (requiere pestaña abierta)"]
        AJ["/ajustes"] -->|POST/PUT /reminders| DB[(Recordatorio en SQLite)]
        W["useRecordatoriosWatcher<br/>(montado en ProtectedRoute)"] -->|cada 20s: ¿hora coincide?| DB
        W -->|permiso| N[Notificación del sistema]
        W -->|siempre| B[Banner in-app]
    end
    subgraph later["Fase 5.6c — disparo SERVIDOR (sin navegador, futuro)"]
        BG["BackgroundService<br/>(PeriodicTimer)"] -->|cada minuto| DB
        BG -->|a la hora| TOAST[Toast de Windows]
    end
```

**Clave de diseño:** el estado del recordatorio vive en la **BD**, no en el cliente. Por eso el mismo dato sirve para el disparo cliente-side de 5.2 y para el server-side de 5.6c: solo cambia *quién* lee la tabla y dispara. El `Recordatorio` es una entidad más de `Domain` (sin dependencias); el `BackgroundService` de 5.6 vivirá en la capa API/infra, no en Domain.

### 19. Dónde se monta el vigilante

`<RecordatoriosWatcher>` se monta en `ProtectedRoute` (junto al `<Outlet>`), así está activo en **toda ruta con sesión** y su banner puede aparecer sobre cualquier pantalla. Es la misma idea del interceptor global de axios: una preocupación transversal resuelta en un solo punto.

---

## Novedades v0.5.6 — Fase 5.6 (modo "siempre encendido")

### 20. Dos modos de despliegue (D-31 completado)

```mermaid
flowchart TB
    subgraph dev["DESARROLLO — dos procesos"]
        BN[Navegador] --> V[Vite :5173<br/>sirve la web]
        V -->|proxy /api /health /admin| BE1[Backend :5225]
    end
    subgraph prod["PRODUCCIÓN LOCAL — un proceso (Servicio de Windows)"]
        BN2[Navegador] --> BE2[Backend :5225]
        BE2 -->|wwwroot: build de Vite + fallback SPA| BN2
        BE2 -->|API + /health + /admin| BN2
        BG[RecordatorioBackgroundService] -->|cada min → toast WinRT| WIN[Windows]
        BE2 -.aloja.- BG
    end
```

### 21. Composición del host (Program.cs)

```mermaid
flowchart LR
    H[builder.Host.UseWindowsService] --> APP[WebApplication]
    HS[AddHostedService&lt;RecordatorioBackgroundService&gt;] --> APP
    HC[AddHealthChecks] --> APP
    APP --> MW[ExceptionMiddleware]
    MW --> SW[Swagger dev]
    SW --> ST[UseDefaultFiles + UseStaticFiles]
    ST --> AU[Auth + Authorization]
    AU --> MC[MapControllers]
    MC --> HE["/health (anónimo)"]
    HE --> SD["/admin/shutdown (auth)"]
    SD --> FB["MapFallbackToFile(index.html)"]
```

El orden importa: excepciones primero (envuelve todo), estáticos antes de auth (los assets son públicos), y el fallback SPA al final (solo captura lo que nadie atendió). El `BackgroundService` y el health check son first-party de .NET — no rompen la regla de oro (`Domain` sigue sin dependencias; el servicio de fondo vive en la capa API).

---

## Novedades v0.5.4 — Fase 5.4 (práctica inteligente)

### 22. `ReviewLog` como insumo de selección (sin modelo nuevo)

```mermaid
flowchart LR
    RL[(ReviewLog<br/>historial de calificaciones)] --> SR[StudyRepository<br/>GROUP BY / agregación]
    DIF[(Topic.Dificultad<br/>ya existente)] --> SR
    SR --> SS[StudyService<br/>políticas de estudio]
    SS -->|orden por tasa de fallo| DEL["/reviews/deliberate"]
    SS -->|orden por dificultad| HS["/study/hard-start"]
    SS -->|round-robin 2-3 temas| INT["/study/interleaved"]
    ID[IlusionDetector<br/>función pura] --> CS[CardService.GetDueAsync]
    ID --> SS
    RL -.calificaciones recientes.-> ID
```

Ninguna entidad ni migración nueva: la Fase 5.4 es **política** (cómo seleccionar/ordenar) sobre datos que ya se acumulaban. `StudyService` y `StudyRepository` viven en Application/Infrastructure; `Domain` no cambia. Es la demostración de por qué valía la pena guardar `ReviewLog` desde la Fase 3 aunque entonces solo fuera bitácora.

## Novedades v0.6 — Fase 6 (bancos y rondas)

### 23. Modelo de datos de las rondas de práctica

```mermaid
erDiagram
    RondaPractica  ||--o{ RondaTema      : "alcance (1..3)"
    RondaPractica  ||--o{ RespuestaRonda : "tarjetas + mis respuestas"
    Topic          ||--o{ RondaTema      : "SetNull al borrar"
    Card           ||--o{ RespuestaRonda : "SetNull al borrar"

    RondaPractica {
        guid Id
        DateOnly Fecha
        string Modo "PorTema|Intercalada|Turbo"
        datetime CerradaAt "null = abierta/retomable"
    }
    RondaTema {
        guid RondaPracticaId
        guid TopicId "nullable (SetNull)"
    }
    RespuestaRonda {
        guid RondaPracticaId
        guid CardId "nullable (SetNull)"
        int Orden
        string MiRespuesta "null = pendiente"
        string Resultado "Saque|Falle (opcional)"
    }
```

**Sin entidad de "pregunta de entrevista"**: las preguntas son `Card` de la jerarquía existente (D-43). Lo nuevo es la ronda. Las tarjetas elegidas se materializan como filas `RespuestaRonda` pendientes al crear la ronda (D-48), lo que permite retomarla y exportarla. La **selección** (cola SM-2 con vencidas primero, round-robin en intercaladas, todo el alcance en Turbo) es política pura en `RondaService`; el markdown lo genera la función pura `RondaMarkdownExporter`. La señal de dominio (6.4) es otra función pura (`DominioDetector`) sobre `ReviewLog`, hermana de `IlusionDetector`. `Card`, `ReviewSchedule` y `ReviewLog` no cambian: las rondas NO califican SM-2.

## Novedades v0.7 — Fase 7 (cronómetro, metáfora y código)

### 24. Máquina de estados del ciclo de estudio (con `esperandoNota`)

```mermaid
stateDiagram-v2
    [*] --> foco: iniciar (Temporizador | Cronometro)

    foco --> esperandoNota: Temporizador -> se agota el tiempo
    foco --> esperandoNota: Cronometro -> boton "Terminar foco"
    note right of foco
        Temporizador: cuenta ATRAS
        Cronometro: cuenta ADELANTE (no termina solo)
        Al salir se guarda FocoRealSeg
    end note

    esperandoNota --> notas: boton "Crear nota"
    note right of esperandoNota
        SIN RELOJ. El tiempo de notas no corre
        hasta que el usuario lo arranca.
    end note

    notas --> sinPantalla: guardar nota | descansar
    note right of notas
        Cuenta ADELANTE en ambos modos, nunca corta.
        Al salir se guarda NotasRealSeg.
        En Cronometro se pide aqui el descanso al backend.
    end note

    sinPantalla --> terminado: se agota (cuenta ATRAS siempre)
    note right of sinPantalla
        Temporizador: duracion configurada
        Cronometro: tabla Flowtime segun foco+notas
    end note

    terminado --> foco: otro pomodoro
    terminado --> [*]: terminar por hoy
```

**Dónde vive cada cosa:** la máquina de estados y los timestamps siguen en el frontend
(`usePomodoroTimer` + localStorage, como desde la Fase 1); el backend solo registra hechos
(`Modo`, `FocoRealSeg`, `NotasRealSeg`). La **tabla Flowtime** es política de dominio y vive
en `Application/CalculadoraDescanso` (función pura, hermana de `Sm2Scheduler`): el frontend
la consulta por `GET /api/pomodoros/descanso` en vez de duplicarla (D-52).

`Card` gana `Metafora` (nullable). No aparece en el exportador a Obsidian: el contrato
`Pregunta :: Respuesta ^marker` no cambia (D-54), y la reimportación la **conserva**
explícitamente (ver bug #12 en CONCEPTOS).

## Novedades v0.8 — Fase 8 (modo trabajo)

### 25. Las dos ramas del ciclo, según el tipo de materia

```mermaid
stateDiagram-v2
    [*] --> apertura

    state "apertura (formulario de inicio)" as apertura
    apertura --> foco: Estudio -- materia + tema
    apertura --> focoT: Trabajo -- ademas objetivo y estimacion

    state "foco (estudio)" as foco
    state "foco (trabajo)" as focoT

    foco --> esperandoNota: se agota o boton
    esperandoNota --> notas: boton "Crear nota"
    notas --> sinPantalla: guardar nota

    focoT --> cierre: se agota o boton
    cierre --> sinPantallaT: logrado + bitacora + pendientes

    state "sinPantalla" as sinPantalla
    state "sinPantalla" as sinPantallaT

    sinPantalla --> terminado
    sinPantallaT --> terminado
    terminado --> [*]

    note right of cierre
        Gemela de esperandoNota: SIN reloj,
        espera al usuario. Aqui nacen y se
        resuelven los Pendientes.
    end note
```

**La `apertura` no es una fase del timer**: es el formulario de inicio (el ciclo aún no
existe en el backend). La fase nueva de verdad es `cierre`. El resto del recorrido —foco,
modos Temporizador/Cronómetro, descanso Flowtime, `terminado`— es exactamente el de la
Fase 7, heredado sin cambios.

### 26. Modelo de datos del modo trabajo

```mermaid
erDiagram
    Subject ||--o{ Topic : "tiene"
    Topic ||--o{ Pendiente : "cascada"
    PomodoroSession ||--o{ Pendiente : "traza (SetNull)"

    Subject {
        string Tipo "Estudio|Trabajo (default Estudio)"
    }
    Topic {
        int TiempoEstimadoMin "nullable: la hipotesis"
    }
    PomodoroSession {
        string Objetivo "nullable: solo trabajo"
        int EstimadoMin "nullable"
        bool Logrado "nullable: anti-ilusion de ejecucion"
        string Bitacora "nullable"
        int FocoRealSeg "de la Fase 7: el tiempo REAL"
    }
    Pendiente {
        string Texto
        datetime ResueltoAt "null = abierto"
    }
```

**Sin entidades paralelas**: el modo trabajo reutiliza `Subject`/`Topic`/`PomodoroSession`
en vez de duplicarlas (D-56, D-60). El **tiempo real se deriva** — `MetricasRepository`
suma `FocoRealSeg` en SQL con subconsultas correlacionadas por tema (estilo
`StatsRepository`), y la **estimación total del proyecto no se almacena**: es la suma de
sus temas (D-62).

## Novedades v0.9 — Fase 9 (puente a Google Calendar)

### 27. Las dos fronteras que aíslan a Google

```mermaid
flowchart TB
    subgraph API["Api"]
        GC["GoogleController<br/>estado / conectar / callback<br/>desconectar / sincronizar"]
        BG["RecordatorioBackgroundService<br/>envio nocturno (opcional)"]
    end

    subgraph APP["Application (SIN tipos de Google)"]
        SINC["SincronizadorCalendario<br/>ventana 14 dias · idempotencia<br/>recibe 'ahora' como parametro"]
        P1["IProveedorCalendario<br/>(puerto)"]
        P2["IConexionGoogle<br/>(puerto)"]
    end

    subgraph INFRA["Infrastructure (TODA la dependencia de Google)"]
        PROV["GoogleCalendarProvider"]
        CONX["ConexionGoogle (OAuth)"]
        ALM["AlmacenEstadoGoogle<br/>Data Protection"]
    end

    GC --> SINC
    GC --> P2
    BG --> SINC
    SINC --> P1
    P1 -.implementa.-> PROV
    P2 -.implementa.-> CONX
    PROV --> CONX
    CONX --> ALM

    PROV --> GOOGLE(["Google Calendar API<br/>solo llamadas SALIENTES"])
    ALM --> FILE[("C:/chunker/google-estado.dat<br/>CIFRADO, fuera de la BD")]
```

**Por qué importa esta frontera:** gracias a que `SincronizadorCalendario` solo conoce el
puerto `IProveedorCalendario`, su lógica (crear / mover / borrar / no-tocar-nada) se
verificó **ejecutándola contra un doble de prueba**, sin cuenta de Google ni internet:
16 aserciones, incluida la idempotencia (segunda pasada = 0/0/0).

### 28. Cómo se hace idempotente la sincronización

```mermaid
flowchart LR
    A["Repasos que vencen<br/>en 14 dias"] --> C{"Reconciliar"}
    B["Filas EventoCalendario<br/>(la memoria)"] --> C
    C -->|"esta en A, no en B"| CREAR["CREAR evento"]
    C -->|"en ambos, otra fecha"| MOVER["MOVER evento"]
    C -->|"en B, ya no en A"| BORRAR["BORRAR evento"]
    C -->|"en ambos, misma fecha"| NADA["no hacer NADA"]
```

Sin la tabla `EventoCalendario` cada envío recrearía todo (duplicados sin fin). Con ella,
sincronizar es una **reconciliación de dos conjuntos**, y el índice único en `CardId`
impide a nivel de BD que una tarjeta llegue a tener dos eventos.

**El refresh token no es una entidad**: vive cifrado en un archivo aparte, junto al
`calendarId` y la casilla del envío nocturno. Así una copia de `chunker.db` nunca
arrastra una credencial de la cuenta de Google.

---

## Novedades v0.10 — Fase 10 (puente al planificador)

Fase **sin migración**: no añade entidades ni columnas. Todo son consultas de agregación sobre lo que ya existe, más política pura en Application.

### Flujo de una petición al puente

```mermaid
sequenceDiagram
    participant P as Planificador (o /puente)
    participant C as PuenteController
    participant E as EvidenciaService
    participant S as SugerenciaService
    participant V as VelocidadRepasoService
    participant R as PuenteRepository
    participant DB as SQLite

    P->>C: GET /api/puente (JWT)
    C->>C: valida fechas (futuro/pasado/ambas false → 400)
    C->>E: EvidenciaDelDia(hoy local)
    E->>E: RangoUtcDelDiaLocal(hoy) → (desdeUtc, hastaUtc)
    E->>R: sesiones / calificaciones / pendientes / rondas (rango UTC)
    R->>DB: agregaciones
    DB-->>R: filas
    R-->>E: proyecciones
    C->>S: SugerenciasPara(mañana local)
    S->>V: Calcular(fechas de ReviewLog)
    V-->>S: segundosPorTarjeta + origen (derivado|respaldo)
    S->>R: pendientes por tema / estimaciones de trabajo
    S->>S: agrupa repasos por TEMA, calcula urgencia y redacta motivo
    S-->>C: lista ordenada + minutosTotales
    C-->>P: { generadoEn, version, evidencia?, sugerencias? }
```

### Dónde vive cada decisión

| Pieza | Capa | Por qué ahí |
|---|---|---|
| `TipoSugerencia`, `UrgenciaSugerencia`, `NombresContrato` | **Domain** | Vocabulario del contrato. No se persiste: son enums para que el cálculo sea type-safe por dentro. |
| `VelocidadRepasoService.Calcular` | **Application** (estático puro) | Mediana de huecos entre repasos: entra una lista de fechas, sale un número. Sin BD, testeable a mano. |
| `EvidenciaService.RangoUtcDelDiaLocal` | **Application** (estático puro) | La traducción día local → UTC ocurre UNA vez y arriba. |
| `SugerenciaService` | **Application** | Reúne señales de la 5.4/6/8 (hard-start, dominio, anti-ilusión, pendientes, estimaciones), ordena y redacta el `motivo`. |
| `MotivosSugerencia` | **Application** | Los textos, separados de la lógica que decide cuándo aplicarlos. |
| `PuenteRepository` | **Infrastructure** | Solo consultas. Recibe rangos **ya en UTC**: no decide fechas. |
| `PuenteController` | **API** | Valida el rango pedido y compone las dos mitades. |

### La regla del `motivo`

El texto se redacta **en el servidor** y viaja hecho. El planificador lo muestra tal cual y no lo parsea. Esa es la costura que permite reemplazar SM-2 por FSRS (Fase 5.5) sin tocar nada del otro lado: cambia el texto, no la forma.

### Ordenación determinista

Las sugerencias salen siempre en el mismo orden para la misma entrada: primero lo **no descartable**, luego por **urgencia** (`vencido → aTiempo → opcional`) y a igualdad por **tipo** (`repaso → temaDificil → pendiente → estimadoSinConsumir`). `minutosTotales` suma **solo lo no descartable**: es el número que se compara contra las horas disponibles del día.

---

## Novedades v0.11 — Fase 11 (cerrar el ciclo)

**Una migración** (`Fase11MarcasDeRonda`) y **ninguna entidad nueva**: cuatro columnas en `RespuestaRonda`. Todo lo demás es derivación sobre datos existentes.

### Las dos señales, y de dónde sale cada una

```mermaid
flowchart LR
    subgraph Datos["Datos que YA existían"]
        N[Note]
        C[Card]
        S[Subject.Tipo]
        RR[RespuestaRonda]
    end

    N -- "sin ninguna Card<br/>+ 1..14 días<br/>+ Subject.Tipo = Estudio" --> N1["GET /study/notas-sin-tarjetas"]
    S --> N1
    C --> N1

    RR -- "PreguntaConProblema OR MetaforaConProblema" --> M[marcas]
    C -- "UpdatedAt" --> D{"UpdatedAt &gt; MarcadaEn ?"}
    M --> D
    D -- "sí: ya la arreglaste" --> X["se cae del panel"]
    D -- "no" --> R["GET /study/tarjetas-reportadas"]

    N1 --> T["Tablero /"]
    R --> B["/bancos"]
```

Ninguna de las dos guarda estado propio: no hay tabla de avisos ni columna "resuelto". Lo que se puede derivar no se almacena.

### El ciclo de una marca, de punta a punta

```mermaid
sequenceDiagram
    participant U as Irving
    participant RO as /rondas
    participant API as API
    participant BA as /bancos
    participant BI as /biblioteca

    U->>RO: responde y revela
    Note over RO: las casillas SOLO existen tras revelar
    U->>RO: ☑ la pregunta está mal + observación
    RO->>API: POST /rondas/{id}/respuestas (estado COMPLETO)
    API->>API: sella MarcadaEn = ahora
    U->>RO: 👎 La fallé
    RO->>API: POST … (reenvía las marcas, no las borra)
    U->>BA: abre /bancos
    BA->>API: GET /study/tarjetas-reportadas
    API-->>BA: 1 fila (agregada si se marcó en varias rondas)
    U->>BI: clic → /biblioteca?subject&topic&note&card
    Note over BI: despliega la nota, scroll, edición, resaltado 2 s
    U->>API: PUT /cards/{id} → sella UpdatedAt
    U->>BA: vuelve a /bancos
    BA->>API: GET /study/tarjetas-reportadas
    API-->>BA: la tarjeta ya NO está (UpdatedAt > MarcadaEn)
```

### Dónde vive cada pieza

| Pieza | Capa | Por qué ahí |
|---|---|---|
| `RespuestaRonda.{PreguntaConProblema, MetaforaConProblema, Observacion, MarcadaEn}` | **Domain** | La marca es el juicio de UNA práctica concreta, con su fecha; no un atributo de la tarjeta. |
| Ventana 1–14 días y filtro por `Subject.Tipo` | **Application** (`StudyService`) | Son juicios sobre el hábito, no sobre el almacenamiento. Constantes con nombre, no números sueltos. |
| `Card.UpdatedAt > MarcadaEn` | **Application** | Es la política que define "reporte abierto". El repositorio devuelve TODAS las marcas y no decide nada. |
| `PromptEvaluacionRonda` | **Application** (estático puro) | Texto compartido con el evaluador externo: una sola copia, como la tabla Flowtime (D-51). |
| `^marker` en el markdown | **Application** (`RondaMarkdownExporter`) | El formato de exportación tiene una sola fuente de verdad. |
| `?note=&card=` | **Frontend** | Se extiende la convención de query params que ya existía (`?subject=&topic=`) en vez de inventar una ruta. |

### La convención de enlace profundo

`/biblioteca` acepta ahora cuatro parámetros encadenados, cada uno más específico:

```
/biblioteca?subject={id}&topic={id}&note={id}&card={id}
```

Se resuelven **en cascada y de forma tolerante**: cada nivel se aplica solo si existe y pertenece al anterior. Un `card` inexistente no impide seleccionar la materia y el tema, y la página nunca muestra error por ello. Esa tolerancia es lo que permite reusar el enlace desde cualquier sitio —hoy `/bancos`, mañana `/repaso` o el historial de rondas— sin escribir código nuevo.

---

## Novedades v0.12 — Fase 12 (bitácora de Estudio)

**Cero migraciones y cero entidades.** Lo único que cambió en el esquema fue un metadato de longitud que SQLite ni siquiera aplica: `has-pending-model-changes` no detecta diferencia alguna.

### Las dos salidas de un foco terminado

```mermaid
stateDiagram-v2
    [*] --> foco
    foco --> esperandoNota: se agota el tiempo (o paras el cronómetro)

    state esperandoNota {
        [*] --> decidir
        decidir --> crearNota: 📝 aprendí algo
        decidir --> bitacora: 📋 no fue estudio
    }

    crearNota --> notas: el reloj de notas ARRANCA
    notas --> sinPantalla
    bitacora --> sinPantalla: se salta la fase de notas

    sinPantalla --> terminado: AQUÍ y solo aquí<br/>POST /pomodoros/{id}/complete
    terminado --> [*]
```

Lo importante del diagrama es dónde **no** está el `complete`: la bitácora se captura en `esperandoNota` y se guarda en el estado local (persistido en `localStorage`), pero el POST sigue ocurriendo una sola vez, al final. Completar al pulsar el botón habría hecho que la llamada del final devolviera `409`.

Es el mismo camino que la fase `cierre` del modo Trabajo desde la Fase 8: **un solo punto de escritura para el cierre de un ciclo**.

### Qué distingue una bitácora de otra (sin campo nuevo)

```
PomodoroSession
├── Bitacora ≠ null ────────────► hay entrada de bitácora   (los DOS modos)
│   ├── Logrado / Objetivo != null ──► vino del cierre de TRABAJO
│   └── Logrado / Objetivo == null ──► vino del botón de ESTUDIO (12.1)
└── Subject.Tipo ───────────────► de qué modo es la materia
```

El desglose "tiempo de estudio vs. tiempo de procedimiento" se **deriva** de esa combinación cuando haga falta; no se almacena (D-97). Y como la consulta filtra por `SubjectId`, las dos clases de bitácora no pueden mezclarse: viven en materias distintas.

### Dónde vive cada pieza

| Pieza | Capa | Por qué ahí |
|---|---|---|
| Tope de 8000 + validador de `CompletePomodoroDto` | **Application** | El límite real lo impone el validador; el `HasMaxLength` de SQLite es solo documentación. |
| `IBitacoraRepository` / `BitacoraRepository` | **Interfaces + Infrastructure** | Es una PROYECCIÓN con contexto (tema, minutos), no una entidad — mismo patrón que `IStatsRepository` y `IPuenteRepository`. |
| `BitacoraMarkdownExporter` | **Application** (función pura) | El formato de exportación vive en el backend una sola vez, como `NoteMarkdownExporter` y `RondaMarkdownExporter`. |
| `BitacoraController` | **API** | Controlador propio porque las rutas cuelgan de la **materia**, no de una sesión, aunque el dato viva en `PomodoroSession`. |
| `registrarBitacora` | **Frontend** (hook del timer) | Gemela de `registrarCierre`: captura en local, no llama al backend. |

### Las dos exportaciones no se parecen, y está bien

| | Notas | Bitácora |
|---|---|---|
| Devuelve | `List<MarkdownExportDto>` — un .md por nota | **Un** `MarkdownExportDto` |
| Une el resultado | El **cliente**, con el separador de D-16 | Nadie: ya viene unido |
| Por qué | Cada nota será un archivo en Obsidian | Se lee como un diario en orden |

Que el endpoint de notas por materia devuelva una lista (y no un texto ya concatenado) es deliberado: si devolviera el texto unido, el separador viviría en el backend **y** en el frontend, y se desincronizarían a la primera corrección.
