# 📚 CONCEPTOS.md — Chunker (Fase 0)

Catálogo de todos los conceptos, patrones y tecnologías aplicados, con referencia al archivo donde verlos funcionando. El código está comentado como material de estudio: este documento es el índice.

## Índice

*Las decisiones de alcance (apéndice) son un bloque numerado, no encabezados: se enlazan a través de la sección «Apéndice», no una por una.*

- [1. Arquitectura](#1-arquitectura)
  - [Clean Architecture (backend)](#clean-architecture-backend)
  - [Composition Root](#composition-root)
  - [Arquitectura por features (frontend)](#arquitectura-por-features-frontend)
  - [Tipo de arquitectura, honestamente](#tipo-de-arquitectura-honestamente)
- [2. Principios SOLID (dónde ver cada uno)](#2-principios-solid-dónde-ver-cada-uno)
- [3. Patrones de diseño](#3-patrones-de-diseño)
  - [Repository (+ genérico con Generics)](#repository--genérico-con-generics)
  - [Unit of Work](#unit-of-work)
  - [DTOs con mapeo manual](#dtos-con-mapeo-manual)
  - [Patrón Options](#patrón-options)
  - [Middleware (pipeline HTTP)](#middleware-pipeline-http)
  - [Excepciones semánticas](#excepciones-semánticas)
- [4. Conceptos de C#/.NET](#4-conceptos-de-cnet)
- [5. Seguridad](#5-seguridad)
  - [JWT (JSON Web Token)](#jwt-json-web-token)
  - [Hash de contraseñas con PBKDF2](#hash-de-contraseñas-con-pbkdf2)
  - [Defensa en profundidad](#defensa-en-profundidad)
- [6. Frontend](#6-frontend)
  - [Context API para la sesión (elección de manejo de estado, justificada)](#context-api-para-la-sesión-elección-de-manejo-de-estado-justificada)
  - [Interceptores de axios](#interceptores-de-axios)
  - [Rutas protegidas](#rutas-protegidas)
  - [Custom hooks](#custom-hooks)
  - [Otros conceptos React aplicados](#otros-conceptos-react-aplicados)
- [7. Tecnologías elegidas](#7-tecnologías-elegidas)
- [Novedades v0.2 — Conceptos de la Fase 1](#novedades-v02--conceptos-de-la-fase-1)
  - [Timer basado en timestamps (no en contadores)](#timer-basado-en-timestamps-no-en-contadores)
  - [Máquina de estados (fases del ciclo)](#máquina-de-estados-fases-del-ciclo)
  - [Web Speech API (dictado voz→texto)](#web-speech-api-dictado-voztexto)
  - [Web Audio API (señales de transición)](#web-audio-api-señales-de-transición)
  - [Árboles de expresión (Expression&lt;Func&lt;T,bool&gt;&gt;)](#árboles-de-expresión-expressionfunctbool)
  - [Hash de contenido (SHA-256)](#hash-de-contenido-sha-256)
  - [Rutas anidadas REST y acciones de negocio](#rutas-anidadas-rest-y-acciones-de-negocio)
- [Novedades v0.3 — Conceptos de la Fase 2](#novedades-v03--conceptos-de-la-fase-2)
  - [Relación N:N con skip navigations (EF Core)](#relación-nn-con-skip-navigations-ef-core)
  - [Relación self-referencing (dos FKs a la misma tabla)](#relación-self-referencing-dos-fks-a-la-misma-tabla)
  - [Eager loading: Include / ThenInclude](#eager-loading-include--theninclude)
  - [Tracking vs AsNoTracking — el bug didáctico de la fase](#tracking-vs-asnotracking--el-bug-didáctico-de-la-fase)
  - [Función pura como servicio (exportador markdown)](#función-pura-como-servicio-exportador-markdown)
  - [Clipboard API con fallback](#clipboard-api-con-fallback)
  - [RuleForEach (FluentValidation)](#ruleforeach-fluentvalidation)
- [Novedades v0.4 — Conceptos de las Fases 3 y 4](#novedades-v04--conceptos-de-las-fases-3-y-4)
  - [Algoritmo SM-2 (repaso espaciado)](#algoritmo-sm-2-repaso-espaciado)
  - [Relación 1:1 en EF Core](#relación-11-en-ef-core)
  - [Propiedad calculada excluida del esquema](#propiedad-calculada-excluida-del-esquema)
  - [Parser de markdown (operación inversa del exportador)](#parser-de-markdown-operación-inversa-del-exportador)
  - [Reconciliación del round-trip](#reconciliación-del-round-trip)
  - [Consultas de agregación (GROUP BY) y su límite](#consultas-de-agregación-group-by-y-su-límite)
  - [Cálculo de racha ("don't break the chain")](#cálculo-de-racha-dont-break-the-chain)
  - [File API del navegador](#file-api-del-navegador)
- [Apéndice — Decisiones de alcance registradas](#apéndice--decisiones-de-alcance-registradas)
- [Novedades v0.5.1 — Conceptos de la Fase 5.1](#novedades-v051--conceptos-de-la-fase-51)
  - [Componente pedagógico reutilizable `<WhyBox>`](#componente-pedagógico-reutilizable-whybox)
  - [Microtextos: dónde y qué principio hacen visible](#microtextos-dónde-y-qué-principio-hacen-visible)
  - [Prompt Feynman (elaboración / enseñar a otros)](#prompt-feynman-elaboración--enseñar-a-otros)
- [Novedades v0.5.3 — Conceptos de la Fase 5.3 (planner nocturno)](#novedades-v053--conceptos-de-la-fase-53-planner-nocturno)
  - [DateOnly y "hoy" local vs. UTC](#dateonly-y-hoy-local-vs-utc)
  - [Relación con FK opcional + SetNull](#relación-con-fk-opcional--setnull)
  - [Preselección por query params en la Biblioteca](#preselección-por-query-params-en-la-biblioteca)
  - [Límite pedagógico aplicado en dos capas](#límite-pedagógico-aplicado-en-dos-capas)
- [Novedades v0.5.2 — Conceptos de la Fase 5.2 (recordatorios)](#novedades-v052--conceptos-de-la-fase-52-recordatorios)
  - [Enum de dominio persistido como string](#enum-de-dominio-persistido-como-string)
  - [Web Notifications API + banner de fallback](#web-notifications-api--banner-de-fallback)
  - [Limitación honesta documentada](#limitación-honesta-documentada)
  - [La "señal" del hábito (ficha 13) y la recompensa ampliada (5.2c)](#la-señal-del-hábito-ficha-13-y-la-recompensa-ampliada-52c)
- [Novedades v0.5.6 — Conceptos de la Fase 5.6 (modo "siempre encendido")](#novedades-v056--conceptos-de-la-fase-56-modo-siempre-encendido)
  - [Hosting unificado: un proceso sirve API + web](#hosting-unificado-un-proceso-sirve-api--web)
  - [BackgroundService (IHostedService) + PeriodicTimer](#backgroundservice-ihostedservice--periodictimer)
  - [Toast de Windows sin librería (WinRT vía PowerShell — D-28)](#toast-de-windows-sin-librería-winrt-vía-powershell--d-28)
  - [UseWindowsService y la ruta absoluta del SQLite](#usewindowsservice-y-la-ruta-absoluta-del-sqlite)
  - [Health check y apagado controlado](#health-check-y-apagado-controlado)
- [Novedades v0.5.4 — Conceptos de la Fase 5.4 (práctica inteligente)](#novedades-v054--conceptos-de-la-fase-54-práctica-inteligente)
  - [`ReviewLog`: de bitácora a INSUMO activo](#reviewlog-de-bitácora-a-insumo-activo)
  - [Función pura reutilizable (IllusionDetector)](#función-pura-reutilizable-illusiondetector)
  - [Interleaving = round-robin, no baraja](#interleaving--round-robin-no-baraja)
  - [Agregación con proyección a tipo anónimo (recordatorio del bug #6)](#agregación-con-proyección-a-tipo-anónimo-recordatorio-del-bug-6)
  - [🐞 Bug instructivo #11 — un campo que se LEE pero que nada ESCRIBE](#-bug-instructivo-11--un-campo-que-se-lee-pero-que-nada-escribe)
  - [🐞 Bug instructivo #10 (frontend) — efecto que se auto-invalida](#-bug-instructivo-10-frontend--efecto-que-se-auto-invalida)
- [Novedades v0.6 — Conceptos de la Fase 6 (bancos y rondas)](#novedades-v06--conceptos-de-la-fase-6-bancos-y-rondas)
  - [Reutilizar el chunking en vez de una entidad nueva (D-43)](#reutilizar-el-chunking-en-vez-de-una-entidad-nueva-d-43)
  - [Materializar el set de la ronda como filas pendientes (D-48)](#materializar-el-set-de-la-ronda-como-filas-pendientes-d-48)
  - [Selección como política pura (hermana de StudyService)](#selección-como-política-pura-hermana-de-studyservice)
  - [Exportación en el backend, evaluación fuera del sistema](#exportación-en-el-backend-evaluación-fuera-del-sistema)
  - [`Card.Answer` 2000 → 8000 sin reescribir la tabla (D-47)](#cardanswer-2000--8000-sin-reescribir-la-tabla-d-47)
- [Novedades v0.7 — Conceptos de la Fase 7 (cronómetro, metáfora y código)](#novedades-v07--conceptos-de-la-fase-7-cronómetro-metáfora-y-código)
  - [Flowtime: el descanso proporcional como función pura](#flowtime-el-descanso-proporcional-como-función-pura)
  - [Cuenta atrás vs. cuenta adelante en la misma máquina de estados](#cuenta-atrás-vs-cuenta-adelante-en-la-misma-máquina-de-estados)
  - [Medir lo real sin reinterpretar lo planeado](#medir-lo-real-sin-reinterpretar-lo-planeado)
  - [Render de código sin librería y sin HTML del usuario](#render-de-código-sin-librería-y-sin-html-del-usuario)
  - [La metáfora oculta: por qué el orden importa](#la-metáfora-oculta-por-qué-el-orden-importa)
  - [🐞 Bug instructivo #12 — un campo nuevo que la reimportación habría BORRADO](#-bug-instructivo-12--un-campo-nuevo-que-la-reimportación-habría-borrado)
- [Novedades v0.8 — Conceptos de la Fase 8 (modo trabajo)](#novedades-v08--conceptos-de-la-fase-8-modo-trabajo)
  - [Un campo de tipo en vez de un subsistema paralelo](#un-campo-de-tipo-en-vez-de-un-subsistema-paralelo)
  - [Reglas que dependen de otra entidad viven en el SERVICIO](#reglas-que-dependen-de-otra-entidad-viven-en-el-servicio)
  - [Derivar en vez de almacenar (y por qué importa aquí)](#derivar-en-vez-de-almacenar-y-por-qué-importa-aquí)
  - [Agregación con subconsultas correlacionadas](#agregación-con-subconsultas-correlacionadas)
  - [La ilusión de ejecución (y por qué el cierre pregunta primero)](#la-ilusión-de-ejecución-y-por-qué-el-cierre-pregunta-primero)
  - [🐞 Trampa evitada #13 — el parámetro opcional que borra datos (otra vez)](#-trampa-evitada-13--el-parámetro-opcional-que-borra-datos-otra-vez)
  - [Página de metodología (`/metodologia`, sub-fase 8.5)](#página-de-metodología-metodologia-sub-fase-85)
  - [🐞 Bug instructivo #14 — `requestAnimationFrame` no dispara en pestañas ocultas](#-bug-instructivo-14--requestanimationframe-no-dispara-en-pestañas-ocultas)
- [Novedades v0.10 — Conceptos de la Fase 10 (puente al planificador)](#novedades-v010--conceptos-de-la-fase-10-puente-al-planificador)
  - [Un contrato antes que un endpoint](#un-contrato-antes-que-un-endpoint)
  - [Derivar en vez de pedir: la velocidad de repaso](#derivar-en-vez-de-pedir-la-velocidad-de-repaso)
  - [El día local contra la base en UTC](#el-día-local-contra-la-base-en-utc)
  - [🐞 Bug instructivo #15 — `GroupBy` por objeto en una consulta sin seguimiento](#-bug-instructivo-15--groupby-por-objeto-en-una-consulta-sin-seguimiento)
  - [🐞 Desajuste #16 — el contrato decía `repaso`, el código decía `Repaso`](#-desajuste-16--el-contrato-decía-repaso-el-código-decía-repaso)
- [Novedades v0.11 — Conceptos de la Fase 11 (cerrar el ciclo)](#novedades-v011--conceptos-de-la-fase-11-cerrar-el-ciclo)
  - [Derivar un estado en vez de almacenarlo: el "reporte atendido"](#derivar-un-estado-en-vez-de-almacenarlo-el-reporte-atendido)
  - [El timestamp correcto no siempre es el que parece](#el-timestamp-correcto-no-siempre-es-el-que-parece)
  - [Un filtro que cambia el significado del aviso (`Subject.Type`)](#un-filtro-que-cambia-el-significado-del-aviso-subjecttype)
  - [El texto compartido vive en el backend](#el-texto-compartido-vive-en-el-backend)
  - [🐞 Bug instructivo #17 — el endpoint que nadie llamaba](#-bug-instructivo-17--el-endpoint-que-nadie-llamaba)
  - [La trampa #13, otra vez, y cómo se evitó por diseño](#la-trampa-13-otra-vez-y-cómo-se-evitó-por-diseño)
- [Novedades v0.12 — Conceptos de la Fase 12 (bitácora de Estudio)](#novedades-v012--conceptos-de-la-fase-12-bitácora-de-estudio)
  - [Enmendar una decisión, no rodearla](#enmendar-una-decisión-no-rodearla)
  - [Antes de escribir en un campo compartido, mira quién lo lee](#antes-de-escribir-en-un-campo-compartido-mira-quién-lo-lee)
  - [El campo sin validación que parecía tenerla](#el-campo-sin-validación-que-parecía-tenerla)
  - [El momento de cierre: por qué el texto no se manda al pulsar el botón](#el-momento-de-cierre-por-qué-el-texto-no-se-manda-al-pulsar-el-botón)
  - [Un documento, no una lista de archivos](#un-documento-no-una-lista-de-archivos)
  - [🐞 Bug instructivo #18 — el script de despliegue que dice OK cuando la compilación falló](#-bug-instructivo-18--el-script-de-despliegue-que-dice-ok-cuando-la-compilación-falló)
- [Novedades — Tests de caracterización (lógica pura)](#novedades--tests-de-caracterización-lógica-pura)
  - [Primera red de tests del repo: xUnit + caracterización, no especificación](#primera-red-de-tests-del-repo-xunit--caracterización-no-especificación)
  - [Funciones dependientes de zona horaria: se caracteriza por invariantes, no por literales](#funciones-dependientes-de-zona-horaria-se-caracteriza-por-invariantes-no-por-literales)
  - [Siete hallazgos de caracterización (índice — el detalle vive en el comentario `// caracteriza:` de cada test)](#siete-hallazgos-de-caracterización-índice--el-detalle-vive-en-el-comentario--caracteriza-de-cada-test)
  - [Hueco de cobertura anotado (no cerrado): redondeo `.5` en la mediana de `VelocidadRepaso`](#hueco-de-cobertura-anotado-no-cerrado-redondeo-5-en-la-mediana-de-velocidadrepaso)
- [Novedades — Conceptos del change `ui-hub-repaso-y-mezclas`](#novedades--conceptos-del-change-ui-hub-repaso-y-mezclas)
- [Novedades — Conceptos del change `carga-en-bloque-de-curso`](#novedades--conceptos-del-change-carga-en-bloque-de-curso)

---

## 1. Arquitectura

### Clean Architecture (backend)
- **Qué es:** organizar el sistema en capas concéntricas donde las dependencias apuntan siempre hacia adentro. El dominio no sabe nada de la base de datos ni de HTTP.
- **Dónde:** los 4 proyectos de `backend\`. `Chunker.Domain` no referencia a nadie; `Chunker.Application` solo a Domain; `Chunker.Infrastructure` implementa las interfaces de Application; `Chunker.Api` ensambla todo.
- **Por qué:** cambiar SQLite por PostgreSQL o REST por otro protocolo toca solo la capa externa. La lógica de estudio (SM-2, chunking) vivirá en Domain/Application y será testeable sin base de datos.
- **Prueba de la regla:** no hay ningún `using Microsoft.EntityFrameworkCore` en Domain ni en Application.

### Composition Root
- **Qué es:** el único lugar donde todas las capas se conocen y se conectan.
- **Dónde:** `backend\Chunker.Api\Program.cs`.
- **Por qué:** si el conocimiento "quién implementa qué" está en un solo archivo, el resto del sistema queda desacoplado.

### Arquitectura por features (frontend)
- **Qué es:** agrupar por funcionalidad (auth, subjects) en vez de por tipo técnico (components/, services/ globales). Cada feature contiene sus páginas, hooks, servicios y tipos.
- **Dónde:** `frontend\src\features\auth\`, `frontend\src\features\subjects\`.
- **Por qué:** al crecer el proyecto (pomodoro, notas, repaso...), cada feature nueva es una carpeta nueva, no diez archivos repartidos.

### Tipo de arquitectura, honestamente
Esto es un **monolito modular** (un solo proceso backend con capas bien separadas), no microservicios. Correcto para una app personal local-first: microservicios agregarían red, despliegue y complejidad sin ningún beneficio aquí. La estructura interna en capas es la misma que usaría un microservicio bien hecho, así que la migración sería posible si algún día hiciera falta.

---

## 2. Principios SOLID (dónde ver cada uno)

| Principio | Dónde se ve | Cómo |
|---|---|---|
| **S**ingle Responsibility | `AuthService` vs `JwtTokenGenerator` vs `PasswordHasher` | registrar usuarios, firmar tokens y hashear claves son 3 clases distintas |
| **O**pen/Closed | `Application\DependencyInjection.cs` | agregar un validador nuevo no modifica ninguna clase existente (escaneo de assembly) |
| **L**iskov | `UserRepository : Repository<User>` | el repo específico puede usarse donde se espera el genérico sin romper nada |
| **I**nterface Segregation | `IPasswordHasher`, `IJwtTokenGenerator`, `IUnitOfWork` | interfaces mínimas y enfocadas, no una "IUtilidades" gigante |
| **D**ependency Inversion | `Application\Interfaces\*` + `Infrastructure\DependencyInjection.cs` | Application define los contratos; Infrastructure los implementa; nadie depende de lo concreto |

---

## 3. Patrones de diseño

### Repository (+ genérico con Generics)
- **Dónde:** contrato en `Application\Interfaces\IRepository.cs`; implementación en `Infrastructure\Persistence\Repositories\Repository.cs`.
- **Por qué:** los casos de uso no saben que existe EF Core. `IRepository<T> where T : Entity` usa **generics** para que un solo contrato/implementación sirva a todas las entidades (DRY). El registro en DI usa el **tipo genérico abierto**: `AddScoped(typeof(IRepository<>), typeof(Repository<>))`.
- **Repositorio específico:** `IUserRepository`/`UserRepository` extienden el genérico con consultas propias (`GetByEmailAsync`) — herencia + interfaz.

### Unit of Work
- **Dónde:** `Application\Interfaces\IUnitOfWork.cs`; lo implementa `ChunkerDbContext` directamente.
- **Por qué:** confirmar varios cambios como una transacción atómica. Se registró como *alias* del DbContext scoped (`AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ChunkerDbContext>())`) para que repositorios y unit of work compartan el mismo change tracker. **Decisión:** no se creó una clase wrapper porque el DbContext *ya es* un Unit of Work; envolverlo solo agregaría indirección.

### DTOs con mapeo manual
- **Dónde:** `Application\DTOs\**`; mapeo en `Application\Mappings\SubjectMappings.cs` (métodos de extensión).
- **Por qué DTOs:** el contrato HTTP no expone entidades (User.PasswordHash jamás viaja). DTOs distintos para crear/editar/leer evitan *mass assignment*.
- **Por qué mapeo manual y no AutoMapper:** explícito y depurable (valor educativo), pocas propiedades, y evita una librería externa no contemplada. Se reevaluará si el modelo crece (decisión registrada, §7).

### Patrón Options
- **Dónde:** `Infrastructure\Security\JwtSettings.cs` + `services.Configure<JwtSettings>(...)`.
- **Por qué:** configuración tipada desde `appsettings.json` en vez de leer strings sueltos.

### Middleware (pipeline HTTP)
- **Dónde:** `Api\Middleware\ExceptionHandlingMiddleware.cs`, registrado primero en `Program.cs`.
- **Por qué:** un solo try/catch global traduce excepciones semánticas → códigos HTTP (`ValidationException`→400, `NotFoundException`→404, `ConflictException`→409, `UnauthorizedException`→401, resto→500 sin filtrar detalles). Los controllers quedan sin manejo de errores repetido.

### Excepciones semánticas
- **Dónde:** `Application\Common\Exceptions\*.cs`.
- **Por qué:** los servicios hablan en términos de negocio ("ya existe", "no encontrado"), no en HTTP. La traducción a códigos es responsabilidad de la capa API.

---

## 4. Conceptos de C#/.NET

| Concepto | Dónde | Nota |
|---|---|---|
| Inyección de dependencias nativa | `Program.cs`, `*/DependencyInjection.cs`, constructores de servicios/controllers | ciclos de vida: Scoped (por request: DbContext, servicios), Singleton (sin estado: hasher, JWT) |
| Generics con restricciones | `IRepository<T> where T : Entity` | un contrato para todas las entidades |
| async/await | todos los servicios y controllers | I/O sin bloquear hilos; `CancellationToken` propagado de punta a punta |
| Records | todos los DTOs | inmutables, igualdad por valor, sintaxis posicional |
| Métodos de extensión | `SubjectMappings.cs`, `DependencyInjection.cs` | `subject.ToDto()`, `services.AddApplication()` |
| Nullable reference types | todo el backend (`<Nullable>enable</Nullable>`) | el compilador obliga a decidir qué puede ser null (`Topic?`, `string?`) |
| Fluent API de EF Core | `ChunkerDbContext.OnModelCreating` | esquema configurado sin ensuciar el Domain con atributos |
| Herencia + clase abstracta | `Domain\Common\Entity.cs` | Id Guid común (estable para el round-trip Obsidian del PRD) |

---

## 5. Seguridad

### JWT (JSON Web Token)
- **Dónde:** emisión en `Infrastructure\Security\JwtTokenGenerator.cs`; validación en `Program.cs` (`AddJwtBearer`); protección con `[Authorize]` en `SubjectsController`.
- **Qué es:** un "carnet" firmado (header.payload.firma). El servidor no guarda sesiones: valida la firma HMAC-SHA256 de cada request (stateless).
- **Claims usados:** `sub` (id de usuario), `email`, `nombre`, `jti` (id del token). El payload va codificado, **no cifrado**: nunca poner secretos ahí.
- **Nota local:** la clave de firma está en `appsettings.json` porque es una app personal local. En producción iría en variables de entorno/secret manager.

### Hash de contraseñas con PBKDF2
- **Dónde:** `Infrastructure\Security\PasswordHasher.cs`.
- **Qué es:** derivación de clave con 100.000 iteraciones SHA-256 y salt aleatorio de 16 bytes por usuario. Formato `iteraciones.salt.hash` para poder subir el costo en el futuro sin romper hashes viejos.
- **Por qué PBKDF2 y no bcrypt/argon2:** viene incluido en .NET (`Rfc2898DeriveBytes.Pbkdf2`) — cero dependencias externas, y es un estándar aceptado.
- **Detalle fino:** la verificación usa `CryptographicOperations.FixedTimeEquals` (comparación en tiempo constante, inmune a timing attacks), y el login responde el mismo mensaje si falla el email o la contraseña (no permite enumerar usuarios).

### Defensa en profundidad
- Índice único de email en la BD (`ChunkerDbContext`) además de la validación en Application: si la validación fallara, la BD rechaza el duplicado igual.

---

## 6. Frontend

### Context API para la sesión (elección de manejo de estado, justificada)
- **Dónde:** `features\auth\context\AuthContext.tsx`.
- **Elección:** Context API, **no** Zustand/Redux. Justificación: el único estado global real de la Fase 0 es la sesión, que cambia poco (login/logout). Regla de la plantilla: la herramienta más simple que cumpla. **Compromiso registrado:** cuando el timer Pomodoro (Fase 1) necesite estado global de alta frecuencia que sobreviva a la navegación, se reevaluará Zustand y quedará documentado aquí.

### Interceptores de axios
- **Dónde:** `shared\api\axiosClient.ts`.
- **Request:** adjunta `Authorization: Bearer <token>` automáticamente — ninguna feature sabe que existe la auth.
- **Response:** ante 401 (token vencido) limpia la sesión y redirige a /login, globalmente.

### Rutas protegidas
- **Dónde:** `features\auth\components\ProtectedRoute.tsx` + `App.tsx`.
- **Cómo:** componente guardia con `<Navigate>`/`<Outlet>` de react-router. **Honestidad:** esto es UX; la seguridad real la impone el backend con 401.

### Custom hooks
- **Dónde:** `useAuth` (acceso seguro al contexto, falla claro fuera del provider) y `useSubjects` (toda la lógica de datos de materias: carga, error, alta, baja — la página queda como puro render).

### Otros conceptos React aplicados
`useState` con lazy initializer (leer localStorage una sola vez), `useEffect` con dependencias (carga inicial), `useCallback`/`useMemo` (identidad estable, menos re-renders), formularios controlados, `StrictMode`.

---

## 7. Tecnologías elegidas

| Tecnología | Qué es | Por qué se eligió |
|---|---|---|
| .NET 10 / ASP.NET Core | framework backend | pedido por la plantilla (en versión 8; ver decisión abajo) |
| EF Core 10 + SQLite | ORM + BD embebida | Code First con migraciones; local-first sin instalar servidor (PRD §10) |
| FluentValidation 12 | validación de DTOs | pedida por la plantilla; reglas separadas del DTO, registro por assembly scan |
| Swashbuckle 10 | Swagger UI | pedida por la plantilla; botón Authorize para probar JWT |
| Microsoft.AspNetCore.Authentication.JwtBearer | validación JWT | estándar de ASP.NET para bearer tokens |
| System.IdentityModel.Tokens.Jwt | emisión JWT | librería de Microsoft para firmar tokens |
| React 19 + Vite 8 + TypeScript | frontend | pedidos por la plantilla; Vite = dev server instantáneo y build con typecheck |
| axios | cliente HTTP | pedido por la plantilla; interceptores para el JWT |
| react-router-dom 7 | enrutado SPA | estándar de facto; habilita rutas protegidas declarativas |

## Novedades v0.2 — Conceptos de la Fase 1

### Timer basado en timestamps (no en contadores)
- **Dónde:** `frontend\src\features\pomodoro\hooks\usePomodoroTimer.ts`.
- **Qué es:** el tiempo restante se CALCULA como `duración − (ahora − inicioDeFase)`; el `setInterval` solo repinta la pantalla. El enfoque ingenuo (restar 1 por segundo) se atrasa cuando el navegador duerme la pestaña; con timestamps el cálculo es exacto aunque se pierdan ticks (requisito del PRD §8/§10).
- **Bonus:** como el estado (con su timestamp) se persiste en localStorage, un F5 en el minuto 20 no pierde el pomodoro. Verificado en ejecución.

### Máquina de estados (fases del ciclo)
- **Dónde:** mismo hook + `StudyPage.tsx` (orquestador).
- **Qué es:** las fases `foco → notas → sinPantalla → terminado` y sus transiciones legales están codificadas: no puedes saltarte el descanso. Transiciones automáticas: foco→notas y sinPantalla→terminado (con beep); notas→descanso es MANUAL a propósito — el reloj avisa pero **nunca descarta una nota sin guardar** (el criterio pedagógico manda sobre el cronómetro; decisión registrada abajo).

### Web Speech API (dictado voz→texto)
- **Dónde:** `frontend\src\features\notes\hooks\useSpeechToText.ts` (hook `useSpeechToText`, como pedía el PRD §8).
- **Qué es:** API del navegador (`SpeechRecognition`/`webkitSpeechRecognition`) que transcribe voz sin backend propio. `continuous` + `interimResults` muestran hipótesis grises antes del texto final; el texto final se AGREGA al cuerpo editable.
- **Detalles educativos del hook:** detección de soporte (Firefox no la tiene → fallback a escritura, PRD §5.3), mapa de errores a mensajes útiles (`not-allowed`, `no-speech`…), callback en `useRef` para evitar *stale closures* en listeners de larga vida, y aviso de privacidad en la UI (Chrome procesa el audio en la nube, PRD §10).

### Web Audio API (señales de transición)
- **Dónde:** `frontend\src\features\pomodoro\utils\beep.ts`.
- **Qué es:** en vez de un .mp3, se sintetiza un doble tono (oscilador 880 Hz + GainNode con caída exponencial). Cero assets. Los navegadores exigen un gesto del usuario antes de sonar: como el ciclo siempre empieza con click en "Empezar", ya está desbloqueado.

### Árboles de expresión (Expression&lt;Func&lt;T,bool&gt;&gt;)
- **Dónde:** `IRepository.ListAsync(...)` y su implementación en `Repository<T>`.
- **Qué es:** la condición del filtro viaja como DATOS (árbol de expresión), no como función compilada; EF Core la lee y la traduce a `WHERE` de SQL — el filtro corre en SQLite, no en memoria. `Expression` es de la BCL: Application sigue sin depender de EF.

### Hash de contenido (SHA-256)
- **Dónde:** `NoteService.ComputeContentHash`.
- **Qué es:** huella digital del contenido de la nota (título+cuerpo+metáfora), recalculada en cada guardado. En la Fase 4 permitirá detectar si un `.md` reimportado desde Obsidian cambió, sin comparar textos. Contraste didáctico: SHA-256 para DETECTAR CAMBIOS; PBKDF2 (lento a propósito) para contraseñas.

### Rutas anidadas REST y acciones de negocio
- **Dónde:** `TopicsController`, `NotesController`, `PomodorosController`.
- **Qué es:** listar/crear temas cuelga de su materia (`api/subjects/{id}/topics`) — la URL expresa la jerarquía del chunking; editar/borrar usan ruta plana. Y "completar" un pomodoro es `POST /complete` (acción con reglas: no dos veces → 409), no un PUT de campos.

## Novedades v0.3 — Conceptos de la Fase 2

### Relación N:N con skip navigations (EF Core)
- **Dónde:** `Note.Tags` ↔ `Tag.Notes`, configurada con `UsingEntity("NoteTags")` en `ChunkerDbContext`.
- **Qué es:** EF crea y administra la tabla intermedia sin que exista una clase `NoteTag` en el dominio. Se usa cuando la relación no lleva datos propios; si algún día llevara (p. ej. "fecha de etiquetado"), se promovería a entidad explícita. Detalle de convención: EF nombró las columnas `NotesId`/`TagsId` según las navegaciones.

### Relación self-referencing (dos FKs a la misma tabla)
- **Dónde:** `NoteLink` (From/To → Notes) en `ChunkerDbContext`.
- **Qué es:** una nota se relaciona con otras notas; cada FK declara su rol y su navegación (`LinksSalientes`/`LinksEntrantes`). Índice compuesto único (From, To) contra duplicados.

### Eager loading: Include / ThenInclude
- **Dónde:** `NoteRepository.GetWithDetailsAsync` / `ListByTopicWithDetailsAsync`.
- **Qué es:** EF no carga relaciones por defecto; se piden explícitamente y se resuelven en una sola consulta con JOINs (evita el problema N+1). El repositorio ESPECÍFICO existe precisamente porque `Include` es un detalle de EF que no debe filtrarse a `IRepository<T>`.

### Tracking vs AsNoTracking — el bug didáctico de la fase
- **Dónde:** `IRepository.ListAsync(..., tracked)` y su uso en `NoteService.SetTagsAsync`.
- **Qué pasó:** los tags existentes se leían con `AsNoTracking` y se agregaban a `note.Tags`; EF, al no rastrearlos, los dio por NUEVOS e intentó re-insertarlos → violación del índice único → 500. **Solo apareció ejecutando la UI** (la compilación era perfecta). Se corrigió con un parámetro `tracked: true` para lecturas cuyo resultado se va a asociar a otra entidad. Historia completa en COMANDOS.md.

### Función pura como servicio (exportador markdown)
- **Dónde:** `Application\Services\NoteMarkdownExporter.cs` (clase estática).
- **Qué es:** `Generar(nota)` no toca BD ni tiene estado: misma entrada → misma salida. No se inyecta porque no hay dependencia que invertir; se testea pasando una Note en memoria. Genera el formato exacto del PRD §9 (frontmatter YAML con el GUID ancla, metáfora, wikilinks).

### Clipboard API con fallback
- **Dónde:** `frontend\src\shared\utils\clipboard.ts`.
- **Qué es:** `navigator.clipboard.writeText` (moderna, requiere contexto seguro y gesto del usuario) con fallback a `execCommand('copy')`. Nota honesta: en el navegador embebido de verificación automática el permiso está bloqueado — el botón se confirma en navegador real.

### RuleForEach (FluentValidation)
- **Dónde:** `SetTagsValidator`.
- **Qué es:** valida cada elemento de una colección (cada tag no vacío, ≤50 chars) además de reglas sobre la colección completa (≤20 tags).

## Novedades v0.4 — Conceptos de las Fases 3 y 4

### Algoritmo SM-2 (repaso espaciado)
- **Dónde:** `Application\Services\Sm2Scheduler.cs` (función pura, enum `Grade`).
- **Qué es:** el algoritmo de SuperMemo-2 (1987, base de Anki). Dos variables por tarjeta: **ease factor** (≥1.3, cuánto se estira el intervalo) e **intervalo** (días). Mapeo de botones: *otra vez* = repeticiones a 0 + vuelve hoy + ease −0.20; *difícil* = ×1.2 y ease −0.15; *bien* = 1 día → 6 días → ×ease; *fácil* = ×ease×1.3 y ease +0.15. Verificado en ejecución: 0→1d→6d→20d y el fallo lo regresó a hoy.
- **Detalle de diseño:** recibe `ahora` como parámetro (nada de `DateTime.Now` oculto) → determinista y testeable. El historial completo se guarda en `ReviewLog` desde hoy porque **FSRS (v2) se entrena con él**.

### Relación 1:1 en EF Core
- **Dónde:** `Card` ↔ `ReviewSchedule` (`ChunkerDbContext`).
- **Qué es:** `HasOne/WithOne` + **índice único sobre la FK** — así se garantiza a nivel de BD que cada tarjeta tenga una sola agenda. La agenda se ancla a la tarjeta (no a la nota) para sobrevivir a ediciones (decisión del PRD §7).

### Propiedad calculada excluida del esquema
- **Dónde:** `Card.Marker` (primeros 8 hex del GUID) + `card.Ignore(...)`.
- **Por qué:** lo que se puede derivar no se almacena. El marker es el ancla `^xxxxxxxx` del round-trip.

### Parser de markdown (operación inversa del exportador)
- **Dónde:** `Application\Services\MarkdownParser.cs` (función pura + `GeneratedRegex`).
- **Qué es:** convierte el `.md` de vuelta a estructura: frontmatter mínimo (id/titulo/tags — deliberadamente NO es un parser YAML general), cuerpo hasta la primera sección especial, `**Metáfora:**`, y flashcards `pregunta :: respuesta ^marker` con regex generada en compilación (source generator de .NET: sin costo de compilación en runtime).

### Reconciliación del round-trip
- **Dónde:** `Application\Services\ImportService.cs`.
- **Qué es:** la política de merge del PRD §5.9 — nota por `id`, tarjeta por `^marker` (actualiza contenido **sin tocar la agenda**), tarjeta sin marker → nueva. Reutiliza `NoteService`/`CardService` en vez de duplicar lógica (el hash y las validaciones se aplican solos). Cada archivo deja su `ImportLog`.

### Consultas de agregación (GROUP BY) y su límite
- **Dónde:** `Infrastructure\...\StatsRepository.cs` + `IStatsRepository`.
- **Qué es:** racha, conteos y agrupaciones directas a SQL (COUNT/GROUP BY, nunca traer filas para contar). **Bug didáctico #6:** EF Core no puede traducir el constructor posicional de un `record` dentro de la proyección de un GroupBy → error 500 en runtime. Corrección: proyectar a **tipo anónimo** (traducible) y mapear al DTO en memoria. Otro bug invisible al compilar que solo apareció ejecutando.

### Cálculo de racha ("don't break the chain")
- **Dónde:** `StatsRepository.GetStatsAsync`.
- **Qué es:** días UTC distintos con al menos un pomodoro completado, contados hacia atrás desde hoy; si hoy aún no estudias, la racha de ayer sigue viva (no se rompe hasta que el día termina). Es la técnica 10 del curso hecha número.

### File API del navegador
- **Dónde:** `ImportPage.tsx` (`File.text()`).
- **Qué es:** los `.md` se leen LOCALMENTE en el navegador; al backend solo viaja el contenido como JSON — coherente con "sin acceso directo al vault" (PRD §5.9).

## Apéndice — Decisiones de alcance registradas

1. **.NET 10 en vez de .NET 8** *(autorizada por Irving, 2026-07-06)*: la máquina solo tiene SDK/runtime 10 (LTS). Todo lo demás del PRD se mantiene igual.
2. **Nombre del producto: «Chunker»** *(decisión abierta §12.5 del PRD, resuelta)*.
3. **Exportación: un `.md` por nota** *(§12.4, resuelta)*: alineado con Zettelkasten y el round-trip por GUID.
4. **Mapeo manual en vez de AutoMapper**: educativo, explícito, sin dependencia extra. Reevaluar si el modelo crece.
5. **Sin wrapper para Unit of Work**: el DbContext ya lo es; se expone vía interfaz.
6. **PBKDF2 en vez de bcrypt/argon2**: incluido en .NET, evita librería externa no autorizada.
7. **SQLitePCLRaw fijado a 3.0.3**: el bundle transitivo 2.1.11 tenía una vulnerabilidad conocida (GHSA-2m69-gcr7-jv3q); se agregó referencia directa a la versión parcheada y se verificó en ejecución.
8. **CRUD de materias adelantado a Fase 0**: el roadmap lo ubicaba difuso entre fases; se incluyó como demostración vertical del stack completo (JWT → controller → servicio → repo → SQLite → React) para poder *verificar ejecutando*.
9. **Checkpoints:** se pausa al final de cada fase para autorización antes de continuar.

*Agregadas en la Fase 1 (2026-07-07):*

10. **La fase de notas no avanza sola al agotarse el tiempo**: avisa ("tiempo cumplido") pero espera a que guardes. Razón: destruir una nota dictada de memoria por cumplir el reloj al segundo traicionaría el recuerdo activo, que es el objetivo de la fase.
11. **Context API se mantiene (Zustand reevaluado y diferido otra vez)**: el estado del timer resultó no necesitar un store global — vive en localStorage con timestamps y solo lo consume la página `/estudiar`. Si en fases futuras hay que mostrar el timer en otras pantallas (p. ej. mini-timer en el tablero), ahí sí se introducirá Zustand.
12. **Rangos de duración 1–120 min**: configurables (PRD §5.2) con mínimo 1 — también sirve para probar el ciclo completo rápido sin trucos.
13. **Sesión abandonada = CompletedAt null**: cancelar no borra el registro; la distinción completada/abandonada alimentará las estadísticas de la Fase 4.

*Agregadas en la Fase 2 (2026-07-07):*

14. **Markdown generado en el backend** (PRD §8 lo permitía en cualquiera de los dos lados): una sola fuente de verdad del formato, reutilizable en la Fase 4 para "descargar .md" y para la reimportación. El frontend solo copia.
15. **Bloque `#flashcards` diferido a la Fase 3**: el roadmap lo menciona en la Fase 2, pero las tarjetas (Card) no existen hasta la 3. El exportador está listo para añadirlo cuando haya tarjetas — evita inventar datos vacíos hoy.
16. **"Copiar todas" concatena con separadores** `<!-- ==== archivo: x.md ==== -->`: el portapapeles solo lleva un contenido; el separador permite trocear en Obsidian manteniendo la decisión "un .md por nota".
17. **Enlaces entre notas limitados en la UI a la misma materia** (tema → nota): mantiene el selector manejable. La API acepta cualquier nota destino; si hace falta enlazar entre materias, se ampliará el selector.
18. **Limpieza de tags de prueba por huérfanos** (sin notas asociadas) y no por nombre: los tags son globales y borrar por nombre podría tocar datos reales.

*Agregadas en las Fases 3–4 (2026-07-07):*

19. **Migración única `Fases3y4RepasoYRoundTrip`**: al construirse ambas fases de corrido (autorizado por Irving), las tablas de las dos entraron en una sola migración con nombre honesto.
20. **"Otra vez" re-encola en la misma sesión** (comportamiento tipo Anki): fallar una tarjeta la manda al final de la cola de hoy, no a mañana — no sales del repaso sin haberla recordado al menos una vez.
21. **Conflicts bilaterales del import = v2**: detectar "cambió en la app Y en el .md" requiere timestamps de sincronización que el MVP no guarda. Política PRD: gana el .md con confirmación en la UI; `ImportLog.Conflicts` queda en 0 por ahora.
22. **`.md` sin `id` o con `id` desconocido se reporta, no se crea**: crear la nota requeriría resolver materia/tema por nombre (ambiguo). El PRD ofrecía "crear o vincular" — se difiere a v2; el resumen del import lo indica claramente.
23. **Los wikilinks de "Conecta con" no se reimportan**: los enlaces entre notas se administran en la app; parsear títulos de vuelta a ids sería frágil ante renombres.
24. **La transcripción no viaja al `.md`**: vive en el sistema (el export solo enlaza el video), para mantener las notas atómicas.
25. **Pregunta de tarjeta no puede contener `::`**: es el separador del formato de flashcards de Obsidian; validado en FluentValidation.
26. **La cola de repaso se baraja entre materias** (semilla del interleaving §5.8); la sugerencia de "sesión intercalada" completa es v2.

*Agregadas en la Fase 5.3 (2026-07-14):*

29. **"Hoy" del planner en fecha LOCAL** (`DateTime.Now`), no UTC como los stats: el planner es un concepto humano en una app local. Diferencia menor documentada en vez de forzar consistencia global.
30. **Anclas del plan con SetNull** (no Cascade): borrar la materia/tema conserva el ítem y solo anula el ancla — no se destruye planificación al reorganizar el conocimiento.
31. **El planner planifica MAÑANA por defecto** (no hoy): es un ritual nocturno. El tablero muestra el plan de HOY (lo que planeaste anoche). Un plan por fecha (índice único; POST duplicado → 409, se edita con PUT).

*Agregadas en la Fase 5.2 (2026-07-14):*

32. **Recordatorios: uno por tipo** (RepasoNocturno, SesionDiaria), con índice único en `Tipo`. POST duplicado → 409; se editan con PUT. El estado vive en la BD (no en el cliente) para habilitar el disparo server-side de 5.6c.
33. **Disparo cliente-side en 5.2, server-side en 5.6**: 5.2 usa la Notification API del navegador (depende de la pestaña abierta). El paso a `BackgroundService` sin navegador es 5.6c. Son las dos mitades del mismo objetivo (registrado en el instructivo de la fase).
34. **Recompensa calculada desde `/stats`, sin backend nuevo** (5.2c): coherente con "proceso, no producto" — se evita añadir métricas de "producto".

*Agregadas en la Fase 5.6 (2026-07-14):*

35. **D-28 resuelto — toast por WinRT/PowerShell, sin librería** (elección del usuario): se evita `CommunityToolkit.WinUI.Notifications`. `Microsoft.Extensions.Hosting.WindowsServices` sí se agregó, pero es first-party y estaba pre-aprobado por el PRD §5.6b.
36. **5.6 solo la parte de código** (elección del usuario): NO se registró el Servicio de Windows ni se movió la BD real. El registro (`sc create`) y la ruta absoluta del SQLite los hace el usuario con los scripts; el código los soporta y lo documenta.
37. **Modo unificado vs. desarrollo** (D-31 completado): en producción local un proceso/puerto (`:5225` sirve API + web); en desarrollo siguen separados (Vite `:5173` con proxy de `/api`, `/health`, `/admin`).
38. **Apagar sí, reencender no desde la web**: asimetría intencional; el navegador no puede levantar un proceso muerto. Se ofrece `iniciar-chunker.bat`.

*Agregadas en la Fase 5.4 (2026-07-14):*

39. **Práctica inteligente sin migración**: toda la Fase 5.4 (deliberada, hard-start, interleaving, anti-ilusión) es lógica de selección en Application sobre `ReviewLog` y `Difficulty` existentes. Verificado con `dotnet ef migrations has-pending-model-changes` → sin cambios.
40. **Fallo = "otraVez" | "dificil"** para la tasa de fallo de la práctica deliberada; "bien"/"facil" no cuentan como fallo.
41. **Umbral de ilusión = 3** calificaciones "facil" seguidas (constante `IllusionDetector.Umbral`). La señal aparece incluso en el repaso normal, no solo en el modo deliberado.
42. **Ruta absoluta del SQLite + `Urls` en appsettings + ContentRoot** (bug del despliegue como servicio): tres arreglos necesarios para que el Servicio de Windows arranque y escuche en 5225 (ver COMANDOS nota #8). El `Urls` en appsettings hizo que el backend de *desarrollo* también fije 5225; para verificar 5.4 sin chocar con el servicio del usuario se usó un puerto alterno (`--urls`), no un cambio de config.

*Agregadas en la Fase 6 (2026-07-17):*

43. **Los bancos de entrevista NO son una entidad nueva**: una pregunta ES una `Card` y una categoría ES la jerarquía existente (Materia→Tema). Así los bancos heredan gratis SM-2, práctica deliberada, interleaving, anti-ilusión y round-trip. Lo nuevo es solo la carga en masa, la ronda y la exportación.
44. **Alcance de la ronda como tabla `RoundTopic` con SetNull** (vs. campo desnormalizado con ids): consistencia con las anclas de `PlanItem` (borrar un tema no destruye la ronda histórica) e integridad referencial real. Confirmado con el usuario.
45. **Umbrales de la señal de dominio (6.4): ≥3 repasos por tarjeta y ≥90% de aciertos** para "tema dominado"; 3 fallos seguidos para "tarjeta atascada" (misma ventana 3 que `IllusionDetector`). Confirmado con el usuario.
46. **La carga masiva vive en una página nueva `/bancos`** (no una sección de `/biblioteca`): agrupa en un lugar la carga + el panel de señales 6.4. Confirmado con el usuario.
47. **`Card.Answer` subido de 2000 → 8000 caracteres**: las respuestas "oficiales" de entrevista traen bloques de código y son largas. SQLite no aplica el límite a nivel de columna, así que la migración `Fase6Rondas` NO reescribe la tabla `Cards` (solo cambia metadato/validación).
48. **Las rondas persisten su set como filas `RoundAnswer` pendientes (`MyAnswer` null) + un campo `Orden`**: así una ronda a medias se RETOMA sin re-seleccionar, y la exportación itera filas. La ronda NUNCA califica SM-2 (es simulacro, no retención); el Turbo, además, ignora la agenda pero tampoco la modifica.

*Agregadas en la Fase 12 (2026-09-03):*

94. **Una sesión de Estudio puede cerrarse como BITÁCORA, no solo como nota.** *Enmienda explícita a D-56*, que daba por hecho que la bitácora era del modo Trabajo. En un curso mixto no sabes si un video es conceptual o procedimental hasta terminar de verlo, y hasta ahora las únicas salidas eran inventar una nota de estudio falsa (que además ensuciaba el panel de notas-sin-tarjeta de la 11.1) o abandonar la sesión perdiendo el tiempo dedicado. El botón "📋 Guardar en bitácora" completa la sesión —con su tiempo contado— **sin crear ninguna `Note`**.
95. **Sin entidad ni campo nuevo:** se reutiliza el mismo `PomodoroSession.Journal`. Su tope sube a **8000** (el mismo que `Card.Answer` y `RoundAnswer.MyAnswer`, en vez de inventar otro número). En SQLite `TEXT` no tiene límite físico, así que el cambio resultó ser **cero migraciones** — ni siquiera una vacía: `has-pending-model-changes` no detecta diferencia alguna.
96. **La exportación de bitácora es POR MATERIA.** El filtro por `SubjectId` es lo que impide **por construcción** que la bitácora de Estudio y la de Trabajo se mezclen: son materias distintas, no hace falta ninguna bandera. La misma implementación sirve a los dos modos y de paso cumple el candidato anotado al cerrar la Fase 8 ("exportar la bitácora de un proyecto"). En la misma fase se añadió la exportación de **todas las notas por materia**, que antes solo existía por tema y por nota.
97. **No se añade "tipo de tiempo".** El desglose estudio-vs-procedimiento se **deriva** de `Subject.Type` + presencia de `Journal`; almacenarlo sería un tercer estado que mantener sincronizado con los otros dos.
98. **La etiqueta es "📋 Guardar en bitácora", con subtítulo aclaratorio**, emparejada con "📝 Crear nota" (*"Aprendí algo, lo recuerdo de memoria"* frente a *"No fue estudio, registro lo que hice"*). Se conserva la palabra "bitácora" por coherencia con el vocabulario que ya existe (modo Trabajo, campo `Journal`, fase `cierre`). ⏳ **Renombrarla queda como pendiente futuro**: es un cambio transversal (UI, campo, fase, rutas, documentos) y no se hace suelto.

*Agregadas en la Fase 11 (2026-08-02):*

83. **La conversión nota → tarjeta se queda MANUAL y deliberada.** El sistema avisa de las notas huérfanas, pero no genera tarjetas — ni con IA ni con una heurística de "una tarjeta por párrafo". Decidir qué merece recuperarse es la mitad del estudio: si lo hace la máquina, te quedas con la parte fácil.
84. **La señal de notas sin tarjeta tiene ventana de 14 días** (y arranca al día siguiente, no el mismo día). Un aviso que ya no puedes accionar se aprende a ignorar, y una lista que solo crece deja de leerse — con ella, las señales que sí importan.
85. **Las marcas de problema aparecen SOLO después de revelar** la respuesta oficial. Antes de revelar no puedes juzgar la tarjeta, solo tu propia ignorancia; tener la casilla a mano invita a culpar a la pregunta para no admitir el fallo.
86. **El reporte de una tarjeta se cierra por DERIVACIÓN**, comparando la fecha de la marca con la de la última edición de la tarjeta. Sin botón de "resolver" y sin columna de estado: arreglar la tarjeta *es* resolver el reporte, y un botón aparte permite marcar como hecho lo que no se hizo.
87. **Las marcas manuales `[?]` / `[META]` / `[SUG]` quedan DEROGADAS**: ahora las genera el exportador de la ronda como `⚠️`/`📌`. Una convención que hay que recordar escribir a mano es una convención que se olvida a mitad de ronda.
88. **Un reportado se corrige navegando a `/biblioteca` con enlace profundo** (`?note=&card=`), no con un editor dentro de `/bancos`. La edición de tarjetas vive en UN solo sitio; además el enlace queda disponible para reusarse desde `/repaso` o desde el historial de rondas sin escribir código nuevo.
89. **El panel de notas sin tarjeta EXCLUYE las materias de tipo Trabajo.** Ahí la nota es bitácora de lo que hiciste, no material para repasar: pedir que la conviertas en flashcards sería justo lo contrario de su función.
90. **La exportación de la ronda lleva el `^marker` de cada tarjeta.** Sin él, el evaluador externo solo puede referirse a una pregunta citándola — y con 30 preguntas parecidas del mismo banco, citar es ambiguo. No costó nada: el marker ya estaba calculado desde la Fase 3.
91. **El prompt de evaluación vive UNA sola vez en el backend y NO es editable** desde la app (mismo criterio que la tabla Flowtime, D-51). Duplicarlo en el front lo desincroniza; dejarlo editable convierte "afinar el prompt" en una forma cómoda de no practicar.
92. **Los flujos operativos se documentan dentro de `/metodologia#flujos`**, no en una ruta nueva. Un manual partido en dos garantiza que una de las mitades envejezca.
93. **Hizo falta una columna `FlaggedAt` que el PRD no había previsto.** El PRD proponía derivar el cierre del reporte con `Card.UpdatedAt > RoundAnswer.CreatedAt`, pero `CreatedAt` es cuándo se **armó la ronda** (las filas nacen pendientes, D-32), no cuándo se marcó: una ronda creada el lunes, una tarjeta editada el martes y marcada el miércoles habría dado un reporte "ya atendido" que **nunca se llega a ver**. Se añadió `FlaggedAt` (null = nunca marcada) a la misma migración.

*Agregadas en la Fase 10 (2026-08-01):*

75. **El puente es de una sola vía y de SOLO LECTURA.** El planificador nunca escribe en Chunker: ni marca sugerencias como aceptadas, ni resuelve pendientes, ni califica tarjetas. Una sugerencia ignorada **no genera deuda** — si sigue haciendo falta, mañana reaparece con más urgencia. Eso evita inventar un estado de "sugerencia aceptada" que habría que sincronizar entre dos bases de datos.
76. **Cero migraciones.** La fase no añadió ni una columna: todo sale de agregaciones sobre `PomodoroSession`, `ReviewLog`, `ActionItem`, `PracticeRound` y `Topic.EstimatedTimeMin`. Verificado con `dotnet ef migrations has-pending-model-changes`.
77. **El `motivo` viaja YA REDACTADO y el planificador no lo interpreta.** Es lo que permite cambiar el algoritmo por dentro (el día que la 5.5 sustituya SM-2 por FSRS) sin romper al otro proyecto: cambia el texto, no el contrato.
78. **Los minutos de un repaso se DERIVAN del historial, no se configuran.** Chunker nunca cronometró una tarjeta suelta, pero la diferencia entre dos filas consecutivas de `ReviewLog` *es* lo que costó esa tarjeta. Se toma la **mediana** de las últimas 200 (descartando huecos <2 s y >5 min, que son pausas, no tarjetas) y hace falta un mínimo de 20 muestras; si no, se usa un **respaldo de 30 s** que la respuesta declara en `velocidadRepaso.origen`. La mediana y no la media, precisamente porque los huecos raros son la norma en un historial real.
79. **La urgencia es PROPORCIONAL al intervalo, no un umbral fijo de días:** `vencido` si el atraso supera `max(1 día, 30 % del intervalo SM-2)`. Un umbral fijo trata igual una tarjeta de 2 días y una de 60, cuando el propio intervalo de SM-2 ya es la predicción de cuánto aguanta esa tarjeta. El olvido es una cuesta, no un salto.
80. **Los timestamps de la BD están en UTC, y el día del usuario es LOCAL.** El servicio traduce los bordes del día local a UTC **una sola vez y arriba** (`RangoUtcDelDiaLocal`), y los repositorios reciben el rango ya convertido. Sin eso, con el desfase real de la máquina (−4 h), todo lo estudiado después de las 20:00 se contaría como del día siguiente. **No se asumió: se verificó mirando datos reales** — una sesión con `StartedAt 2026-07-18 23:36` y `CompletedAt 2026-07-19 00:05` es la tarde-noche del 18 en local.
81. **El vocabulario del contrato se traduce en UN solo sitio** (`ContractNames`), no dejando que `nameof`/`ToString()` filtren el nombre del enum de C# al JSON. Así renombrar `TemaDificil` en el dominio no rompe al planificador en silencio.
82. **La página `/puente` es de solo lectura a propósito.** Existe para verificar la fase y para dar salida usable *antes* de que el planificador exista, pero no ofrece aceptar ni descartar: si lo hiciera, sería el planificador — y entonces habría dos.

*Agregadas en la Fase 9 (2026-07-31):*

66. **`Google.Apis.Calendar.v3` 1.75.0.4206, con versión FIJADA** — única dependencia externa de la fase, autorizada explícitamente. Cliente oficial de Google.
67. **El cifrado del token NO usa DPAPI directo sino ASP.NET Data Protection.** El PRD asumía que `System.Security.Cryptography.ProtectedData` "ya viene en .NET": **no es cierto en `net10.0`** (comprobado compilando: exige un paquete NuGet). Data Protection ya está en el framework, así que se resolvió con **cero paquetes** — y en Windows protege su propio llavero con DPAPI por debajo, con lo que el resultado es el que el PRD quería.
68. **Llavero de cifrado a nivel de MÁQUINA en `C:\chunker\keys`** (`ProtectKeysWithDpapi(protectToLocalMachine: true)`), no por usuario ni en el perfil: si fuera por usuario, un token guardado desde el navegador con la cuenta de Irving no lo podría leer el Servicio de Windows, que corre como LocalSystem.
69. **`FrameworkReference` a `Microsoft.AspNetCore.App` en Infrastructure** para usar Data Protection e `IHttpClientFactory` sin añadir paquetes. Es lo que hizo posible D-67.
70. **Scopes: `calendar.app.created` + `openid email`.** El primero es el mínimo real (la app solo administra el calendario que ELLA crea; no ve los demás). Los otros dos, autorizados aparte, son necesarios porque el scope de calendario **no da acceso al email** y el criterio de aceptación pedía mostrar "Conectado como &lt;email&gt;". No amplían el acceso a Calendar.
71. **OAuth publicado "En producción / no verificado"** (decisión de Irving): en modo *Testing* Google caduca el refresh token a los **7 días**, que es justo la fricción que la fase quería evitar. A cambio, aparece una pantalla de "app no verificada" que el propio dueño acepta.
72. **El refresh token vive cifrado en un ARCHIVO, nunca en `chunker.db`** — así ninguna copia o traslado de la base arrastra una credencial de la cuenta de Google. Junto a él se guardan el `calendarId` (para no recrear el calendario) y la casilla del envío nocturno, que el servicio en segundo plano necesita leer sin tocar el esquema.
73. **Ventana de 14 días** y **solo escritura**: SM-2 agenda a meses vista; llenar el calendario de eventos lejanos que además se van a mover sería ruido. Y Chunker **no lee** el calendario: no reacciona a lo que escribas ahí.
74. **`EventoCalendario` con índice ÚNICO en `CardId`**: la idempotencia no se confía solo al código, la BD misma impide dos eventos para la misma tarjeta.

*Agregadas en la Fase 8 (2026-07-27):*

56. **El TIPO de la materia decide el flujo** (`Subject.Type` ∈ {Estudio, Trabajo}, enum como texto, default Estudio). No hay ruta `/trabajar` ni entidades paralelas: el mismo timer, las mismas sesiones, las mismas distracciones y las mismas estadísticas sirven a los dos modos. Solo cambian el vocabulario (Materia/Tema → Proyecto/Tarea) y el cierre del ciclo.
57. **El caso mixto se resuelve con DOS materias**, no con un switch por sesión: "Curso de React" (Estudio) y "Proyecto React" (Trabajo) son cosas distintas y sus métricas no deben mezclarse.
58. **`apertura` no es una fase del timer**, es el formulario de inicio enriquecido (el ciclo aún no existe en el backend). La fase nueva de verdad es **`cierre`**, gemela de `esperandoNota`: sin reloj, esperando al usuario. Máquina de estados en trabajo: `foco → cierre → sinPantalla → terminado`.
59. **Objetivo y estimación son obligatorios en Trabajo, y la regla vive en el SERVICIO** (no en FluentValidation): depende del tipo de la materia, un dato que el validador del DTO no conoce. En Estudio se ignoran aunque el cliente los mande.
60. **Los campos de trabajo son nullable en `PomodoroSession`** y las sesiones de estudio simplemente no los usan. Se evaluó una entidad `BloqueTrabajo` aparte: se descartó porque duplicaría distracciones, tiempos, racha y estadísticas para no ganar nada.
61. **El tiempo real de las métricas se DERIVA, nunca se captura**: suma de `ActualFocusSec` de las sesiones completadas (con `FocusPhaseMin` como aproximación para las anteriores a la Fase 7). El tiempo de notas/cierre NO cuenta — la métrica es foco. Al no ser un campo que el usuario escriba, no se puede maquillar.
62. **La estimación del proyecto/curso completo no se almacena**: es la suma de las de sus temas (lo derivable no se guarda, mismo criterio que `Card.Marker`). El total estimado suma solo los temas *que tienen* estimación: contar los no estimados como cero haría creer que el proyecto va mejor de lo que va.
63. **Los pendientes cascadean con su tema** (a diferencia de las anclas SetNull de `PlanItem`/`RoundTopic`): un pendiente *pertenece* a la tarea, no la referencia. Su FK a la sesión sí es SetNull — es solo la traza de en qué bloque nació.
64. **Los pendientes se habilitan en AMBOS tipos** (decisión del usuario): un cabo suelto de estudio ("revisar el capítulo 4") es tan real como uno de trabajo. Viven en la Biblioteca; el ciclo de estudio en `/estudiar` no cambia.
65. **Gráficos con divs y CSS, sin librería**: las dos vistas (bullet de progreso y barras apareadas) son `width: %` sobre una pista. Misma regla que D-28 y que el render de código de la Fase 7.

*Agregadas en la Fase 7 (2026-07-19):*

49. **Los dos modos de cronometraje CONVIVEN** (`PomodoroSession.Mode` ∈ {Temporizador, Cronometro}, enum como texto). No se reemplaza el temporizador: los 25 min siguen siendo la mejor herramienta ANTI-PROCRASTINACIÓN (existen para *arrancar*); el cronómetro (Flowtime) es para cuando ya hay tracción, donde cortar el flow sería contraproducente.
50. **Paso intermedio `esperandoNota` entre foco y notas**: al terminar el foco el reloj de notas NO corre hasta pulsar "📝 Crear nota". Antes, el tiempo de notas se consumía aunque no te hubieras enterado del beep. Extiende el principio ya vigente en notas→descanso: *el criterio pedagógico manda sobre el cronómetro*.
51. **La fase de notas es cuenta ASCENDENTE en ambos modos** y nunca corta; en temporizador solo se muestra "sugerido: N min" como referencia. Se persisten `ActualFocusSec`/`ActualNotesSec` (duraciones reales); los `Fase*Min` existentes **no** cambian de significado (siguen siendo la configuración PLANEADA, y en cronómetro van a 0 para no mentir en el histórico).
52. **La tabla Flowtime existe UNA sola vez**, en `BreakCalculator` (Application, función pura). El frontend NO la duplica: la consulta por `GET /api/pomodoros/descanso?trabajadoSeg=`. Duplicarla sería garantizar que algún día las dos copias digan cosas distintas.
53. **El tercer segmento de la carga masiva (metáfora) usa `---`, NO `::`** como sugería el PRD de la fase. Razón doble: `::` está prohibido en las preguntas (D-25) porque es el separador del formato Obsidian, y las respuestas técnicas SÍ lo contienen (`std::vector`, `Console::WriteLine`), así que partiría mal cualquier respuesta con código C++/C#. Dos segmentos siguen significando "sin metáfora" (retrocompatible).
54. **`Card.Metaphor` NO se exporta a Obsidian**: el contrato del plugin Spaced Repetition es `Pregunta :: Respuesta ^marker` y no se toca. La metáfora vive solo en la app. ⏳ **DECISIÓN PENDIENTE**: cómo exportarla algún día sin romper ese contrato (¿línea aparte bajo la tarjeta? ¿campo del frontmatter?). Se decidirá si el uso real lo pide.
55. **Render de código sin librería** (`TextWithCode`): se parten los fences ``` y se muestran en `<pre>` monoespaciado con scroll horizontal, sin resaltado por lenguaje (nada de highlight.js/Prism) y **sin `dangerouslySetInnerHTML`** — el contenido lo escribe el usuario, interpretarlo como HTML sería una inyección esperando a pasar. Mismo criterio que D-28.

*Agregadas en la Fase 5.1 (2026-07-13):*

27. **Prompt Feynman en variante mínima (D-27)**: durante las notas por voz se muestra la consigna "explícalo como si enseñaras a alguien", pero NO se persiste como campo de `Note` ni se crea migración. Razón: "enseñar a otros" (ficha 17 de la evaluación) es un hábito de elaboración que se ejercita en el momento; persistirlo solo aporta si tras uso real se demuestra que se quiere releer/exportar. Se reevaluará entonces.
28. **Ruta relativa `/api` + proxy de Vite (D-31, adelanto de 5.6)**: axios usa `baseURL: import.meta.env.VITE_API_URL ?? '/api'`. Contradice el supuesto de "puertos separados" del estado del sistema §3, por eso se registra: en desarrollo Vite proxya `/api`→`:5225`; en el modo "siempre encendido" (5.6) el backend servirá la web y `/api` será el mismo origen. El mismo código sirve para ambos modos y elimina el CORS en desarrollo.

*Agregadas en el change `ui-hub-repaso-y-mezclas` (2026-10-15):*

99. **Urgencia nula/desconocida cae en el rango de `aTiempo`, no al final** (resuelve el riesgo que el `design.md` dejaba abierto: "si `reviewUrgency` llega nulo/ausente, debe ordenarse de forma estable, al final o como aTiempo"). `ordenarPorUrgencia` usa `RANGO_URGENCIA[s.reviewUrgency] ?? RANGO_URGENCIA.aTiempo` — se eligió el mismo default que ya usa el backend (`SuggestionUrgency.OnTime`) para no inventar una segunda regla de fallback que algún día diverja de la del servidor.
100. **La fecha de "próximo repaso" se formatea forzando `timeZone: 'UTC'`** en `toLocaleDateString`: el backend agenda en UTC (`DateTime.UtcNow`); sin fijar la zona, el navegador interpreta el ISO string en su zona LOCAL y, a la izquierda del meridiano de Greenwich, la fecha mostrada puede retroceder un día frente a la que el backend realmente agendó. No estaba anticipado en el `design.md` (es un detalle de implementación, no una decisión de alcance), pero es la misma familia de desalineación UTC/local que ya se documentó en "DateOnly y 'hoy' local vs. UTC" (Fase 5.3) — ahí se eligió local porque el dato era humano ("hoy"); aquí se eligió UTC porque el dato viene y se interpreta en UTC en ambos extremos.

## Novedades v0.5.1 — Conceptos de la Fase 5.1

### Componente pedagógico reutilizable `<WhyBox>`
- **Dónde:** `frontend/src/shared/components/WhyBox.tsx`; usado en `NotesPhase` y `NoteDetail`.
- **Qué es (técnico):** acordeón accesible con estado LOCAL (`useState`) — sin estado global ni librería (la herramienta más simple que cumple, misma regla que Context API sobre Redux). `useId` enlaza el botón con su panel vía `aria-controls`/`aria-expanded` para lectores de pantalla.
- **Qué es (pedagógico):** materializa "proceso vs. producto" del curso (ficha 14): entender el *proceso* del aprendizaje es una meta en sí. Convierte cada mecánica muda en una micro-lección sobre el principio que la sostiene.

### Microtextos: dónde y qué principio hacen visible
- **Fase notas** (`NotesPhase`) → recuerdo activo (ficha 4): recuperar de memoria > releer (que da ilusión de competencia).
- **Fase sin pantalla** (`BreakPhase`) → modo difuso (ficha 1). **Decisión de UX:** aquí el texto es estático, NO el acordeón `<WhyBox>`, porque el objetivo de la pantalla oscura es apartar la vista; un "clic para saber más" contradiría el modo difuso.
- **Campo metáfora** (`NoteDetail`) → analogía (ficha 10): engancha lo nuevo a estructuras neuronales existentes.

### Prompt Feynman (elaboración / enseñar a otros)
- **Dónde:** `NotesPhase`, como banda visual distinta.
- **Qué es:** la ficha 17 del curso — "no has aprendido algo hasta que puedes enseñarlo". La fase de notas por voz es el lugar natural: el usuario ya está recuperando de memoria; el prompt lo empuja a *reformular libremente*, no solo responder Q/A. Sin backend (D-27).

## Novedades v0.5.3 — Conceptos de la Fase 5.3 (planner nocturno)

### DateOnly y "hoy" local vs. UTC
- **Dónde:** `DailyPlan.Date` es `DateOnly` (día natural, sin hora ni zona); `PlanService.Hoy()` usa `DateTime.Now` (local).
- **Por qué local y no UTC:** el planner es un concepto humano ("lo que estudio hoy") y esta es una app local que corre en la PC del usuario, así que la fecha local ES su fecha real. Los stats usan UTC (inconsistencia menor preexistente); se documenta como decisión de alcance en vez de "arreglarla" a ciegas. El frontend calcula "mañana" en local con un helper (`fechaLocal`) que evita el corrimiento de zona de `toISOString()`.

### Relación con FK opcional + SetNull
- **Dónde:** `PlanItem.SubjectId?`/`TopicId?` con `OnDelete(DeleteBehavior.SetNull)` en `ChunkerDbContext`.
- **Qué es:** contraste con el resto del modelo, que usa Cascade. Un ítem del plan tiene texto propio; si borras la materia/tema que ancla, el ítem no debe desaparecer — solo pierde el ancla. SetNull expresa exactamente eso. Requiere columna FK nullable (lo es). Verificado en ejecución: tras borrar la materia, el plan sobrevive con el texto intacto y las anclas en null.

### Preselección por query params en la Biblioteca
- **Dónde:** `LibraryPage` con `useSearchParams` (`?subject=&topic=`).
- **Qué es:** desacopla la navegación — cualquier origen (un ítem del plan, un futuro deep-link) puede aterrizar en un tema concreto. El `topic` se re-fija *después* de que cargan los temas de la materia (el efecto de `subjectId` limpia `topicId`), un detalle de orden de efectos de React.

### Límite pedagógico aplicado en dos capas
- **Dónde:** validador (`CreatePlanValidator`, 1–3 ítems) + UI (`PlanPage`, botón deshabilitado a los 3).
- **Qué es:** el límite no es cosmético — la memoria de trabajo sostiene ~4 elementos (ficha 3). Validarlo en backend Y frontend es defensa en profundidad: la UI evita el error, el backend lo garantiza aunque alguien llame la API directo.

## Novedades v0.5.2 — Conceptos de la Fase 5.2 (recordatorios)

### Enum de dominio persistido como string
- **Dónde:** `ReminderType` (enum en Domain) + `HasConversion<string>()` en `ChunkerDbContext`.
- **Qué es:** el enum se guarda como texto ("RepasoNocturno") en vez de int — legible en la BD y robusto si se reordena el enum (misma idea que la calificación de repaso). En el contrato de la API también viaja como string, para que el frontend no dependa de la numeración.

### Web Notifications API + banner de fallback
- **Dónde:** `useRemindersWatcher` (hook) + `RemindersWatcher` (componente montado en `ProtectedRoute`).
- **Qué es:** API nativa del navegador (sin librería, igual que Web Speech y Web Audio antes). El permiso se pide con gesto del usuario (botón en /ajustes). El hook compara cada ~20 s la hora local con las horas activas y dispara UNA vez por día (un ref recuerda lo disparado): notificación del sistema si hay permiso + **banner in-app siempre** (fallback visible aunque el permiso esté denegado).
- **Dónde vive el estado:** en la BD (no en el cliente), precisamente para que en 5.6c un `BackgroundService` server-side pueda leer la MISMA tabla y disparar sin navegador.

### Limitación honesta documentada
- El disparo cliente-side solo funciona con la pestaña abierta. Se documenta en la propia UI (`/ajustes`) y en README — no se oculta. La solución server-side es 5.6 (no implementada).

### La "señal" del hábito (ficha 13) y la recompensa ampliada (5.2c)
- **Recordatorio = señal (cue):** convierte una hora en el disparador del hábito.
- **Recompensa ampliada:** `mensajeLogro(racha, pomodorosHoy)` en `StudyPage`, función pura alimentada por `/stats` (sin backend nuevo) — reconoce constancia más allá del número de racha.

## Novedades v0.5.6 — Conceptos de la Fase 5.6 (modo "siempre encendido")

### Hosting unificado: un proceso sirve API + web
- **Dónde:** `Program.cs` (`UseDefaultFiles`/`UseStaticFiles` + `MapFallbackToFile("index.html")`).
- **Qué es:** el backend sirve el build de Vite desde `wwwroot`; el fallback devuelve `index.html` para cualquier ruta no-API/no-Swagger, cediéndole el control a react-router. Verificado: `/biblioteca` en `:5225` sirve la SPA, mientras `/api/...` y `/admin/...` siguen siendo endpoints (401 sin token). Es la contraparte servidor de la ruta relativa `/api` (D-31).

### BackgroundService (IHostedService) + PeriodicTimer
- **Dónde:** `ReminderBackgroundService`.
- **Qué es:** tarea de larga vida gestionada por el host; con `PeriodicTimer` (espera async de 1 min) revisa la tabla `Recordatorios`. **SCOPE manual:** el servicio es singleton pero el `DbContext` es scoped, así que crea un scope por tick (`IServiceScopeFactory`) — patrón estándar para usar EF desde un singleton.

### Toast de Windows sin librería (WinRT vía PowerShell — D-28)
- **Dónde:** `WindowsToast.Mostrar`.
- **Qué es:** un proceso sin ventana (el servicio) no puede usar UI, pero puede lanzar `powershell.exe` que carga tipos WinRT (`Windows.UI.Notifications`) y muestra un toast bajo el AppId de PowerShell. Cero dependencias nuevas (decisión D-28). Guardado por `OSPlatform.Windows`. Verificado: el toast aparece.

### UseWindowsService y la ruta absoluta del SQLite
- **Dónde:** `Program.cs` (`builder.Host.UseWindowsService()` + `AsegurarDirectorioSqlite`).
- **Qué es:** integra con el SCM cuando corre como servicio (no-op en consola). ⚠️ Un servicio no hereda el directorio de trabajo de la terminal, así que la cadena de conexión relativa crearía una BD vacía; en ese modo se usa ruta ABSOLUTA. El código crea el directorio si falta (SQLite crea el archivo, no la carpeta).

### Health check y apagado controlado
- **Dónde:** `MapHealthChecks("/health").AllowAnonymous()` + `MapPost("/admin/shutdown").RequireAuthorization()`.
- **Qué es:** `/health` (anónimo) alimenta el indicador verde/rojo del frontend; `/admin/shutdown` (autenticado) llama `IHostApplicationLifetime.StopApplication()`. **Asimetría deliberada:** apagar se puede desde la web, pero reencender NO (el navegador no puede levantar un proceso muerto) — se avisa en la UI y se ofrece `iniciar-chunker.bat`. Verificado: el apagado tumba el server y el indicador pasa a rojo.

## Novedades v0.5.4 — Conceptos de la Fase 5.4 (práctica inteligente)

### `ReviewLog`: de bitácora a INSUMO activo
- **Dónde:** `StudyRepository` (GROUP BY sobre `ReviewLog`) + `StudyService`.
- **Qué es:** hasta la Fase 3, `ReviewLog` solo guardaba el historial "por si acaso" (materia prima futura de FSRS). En 5.4 pasa a ALIMENTAR decisiones: la tasa de fallo por tarjeta (fallos = "otraVez"/"dificil" ÷ total) ordena la práctica deliberada, y las calificaciones recientes detectan la ilusión de competencia. Mismo dato, nuevo uso — sin tocar el esquema.

### Función pura reutilizable (IllusionDetector)
- **Dónde:** `Application/Services/IllusionDetector.cs`.
- **Qué es:** regla pura (últimas 3 calificaciones todas "facil" → ilusión). Se usa desde `CardService.GetDueAsync` (repaso normal) y `StudyService.GetDeliberateAsync` (deliberado) sin duplicar lógica. La señal es CALCULADA, no persistida (no ensucia el modelo con un flag).

### Interleaving = round-robin, no baraja
- **Dónde:** `StudyService.GetInterleavedAsync`.
- **Qué es:** se agrupan las tarjetas por tema y se ALTERNAN (t1[0], t2[0], t3[0], t1[1]…). Distinto de la cola de repaso (que solo baraja): aquí la mezcla es dirigida entre 2–3 temas, para forzar el cambio de estrategia (ficha 7). Si no se eligen temas, se sugieren los de más notas.

### Agregación con proyección a tipo anónimo (recordatorio del bug #6)
- **Dónde:** `StudyRepository.GetFailureStatsAsync` / `GetTopicsByDifficultyAsync`.
- **Qué es:** los GROUP BY proyectan a tipo ANÓNIMO y mapean al record en memoria — EF no traduce el constructor de un record dentro de la proyección (el bug #6 de la Fase 4, aplicado por costumbre).

### 🐞 Bug instructivo #11 — un campo que se LEE pero que nada ESCRIBE
- **Dónde:** `Topic.Difficulty` (existía desde la Fase 1) → `/study/hard-start` (5.4b) → panel "⛰️ Empezar por lo difícil".
- **Qué pasó:** la 5.4 leía `Topic.Difficulty` para el hard-start, y el PRD decía "usa el campo que YA existe". Cierto… pero **ninguna pantalla lo escribía**: los temas se creaban solo con nombre (`SetupForm`) y no había editor de temas. Resultado: el panel nunca podía aparecer, y la feature era invisible en la práctica aunque el código fuera correcto.
- **Solución:** control de dificultad del tema en la Biblioteca (`topicsService.update` → `PUT /api/topics/{id}`).
- **Lección (la más importante de esta fase):** "el campo ya existe" no significa "hay datos en él". Al reutilizar un campo preexistente hay que verificar **el ciclo completo**: quién lo escribe, no solo quién lo lee. El caso se detectó *usando la app*, no compilando ni probando la API — la prueba de API pasaba porque yo mismo creaba temas con dificultad por HTTP.

### 🐞 Bug instructivo #10 (frontend) — efecto que se auto-invalida
- **Dónde:** `SetupForm` (hard-start).
- **Qué pasó:** el clic en hard-start ponía `temaPendiente` y, al aplicarlo, lo reseteaba a null; como `temaPendiente` estaba en las DEPS del efecto que carga temas, ese reset RE-disparaba el efecto, que limpiaba el `topicId` recién fijado. **Solución:** separar en dos efectos — uno carga temas (dep `[subjectId]`), otro aplica el tema pendiente (dep `[topics, temaPendiente]`). Lección: no metas en las deps de un efecto un estado que el propio efecto resetea.

## Novedades v0.6 — Conceptos de la Fase 6 (bancos y rondas)

### Reutilizar el chunking en vez de una entidad nueva (D-43)
- Un banco de entrevista se modela con lo que ya existe: **pregunta = `Card`**, **categoría = Materia→Tema**. Cero entidades nuevas para las preguntas; heredan SM-2, práctica deliberada, interleaving, anti-ilusión y round-trip. La tentación de crear `PreguntaEntrevista` se rechazó: habría duplicado toda esa maquinaria.

### Materializar el set de la ronda como filas pendientes (D-48)
- Al crear una ronda se insertan las `RoundAnswer` con `MyAnswer` null (= pendiente) y un `Orden`. Así la ronda "recuerda" su conjunto ordenado y se **retoma** sin re-seleccionar (la cola SM-2 podría haber cambiado). Alternativa descartada: no persistir el set y recalcularlo al retomar (daría tarjetas distintas y conteos incoherentes).

### Selección como política pura (hermana de StudyService)
- `RoundService.Seleccionar` ordena por prioridad SM-2 (vencidas primero, luego próximo repaso más cercano) y aplica round-robin para intercaladas — la misma idea que `StudyService.GetInterleavedAsync`, no una baraja. El Turbo, en cambio, trae **todo** el alcance ignorando `NextReview`, y **nunca** escribe en `ReviewSchedule`/`ReviewLog`: un maratón de aciertos con todo fresco inflaría los intervalos (persistiría la ilusión de competencia).

### Exportación en el backend, evaluación fuera del sistema
- `RoundMarkdownExporter` (función pura, como `NoteMarkdownExporter`) genera el markdown con cada pregunta, la respuesta oficial, la mía, y un bloque de instrucción para el evaluador. El sistema NO juzga mis respuestas: el juicio lo da Claude fuera, con el feedback llegando cerca del intento de recuerdo (por eso al cerrar la UI empuja a copiar YA).

### `Card.Answer` 2000 → 8000 sin reescribir la tabla (D-47)
- SQLite no aplica `HasMaxLength` a nivel de columna (es metadato), así que subir el límite en la entidad + validadores generó una migración que **no** reescribe `Cards`. Se verificó leyendo el `Up()` de `Fase6Rondas`: solo crea las 3 tablas nuevas.

## Novedades v0.7 — Conceptos de la Fase 7 (cronómetro, metáfora y código)

### Flowtime: el descanso proporcional como función pura
- **Dónde:** `Application/Services/BreakCalculator.cs` + `GET /api/pomodoros/descanso`.
- **Qué es:** tabla `<25→5 · 25–50→8 · 50–90→10 · 90+→15` (minutos). Pura, sin I/O, testeable sola — misma familia que `Sm2Scheduler`.
- **Por qué así:** el PRD permitía duplicar la tabla en el frontend, pero exigía que existiera "una sola vez". Se resolvió con un endpoint de consulta: el frontend pregunta al terminar las notas. Dos copias de una regla de negocio siempre acaban divergiendo.
- **Por qué el descanso SÍ es cuenta atrás** (a diferencia del foco): es la única fase donde el reloj debe mandar, porque el objetivo es *volver*.

### Cuenta atrás vs. cuenta adelante en la misma máquina de estados
- El hook expone `msRestantes` **y** `msTranscurridos`, y una función `esCuentaAtras(estado)` decide cuál manda por fase/modo. La fuente de verdad sigue siendo el **timestamp** de inicio de fase (no un contador), así que dormir la pestaña no descuadra ni la cuenta ascendente.
- `faseTerminada` solo puede ser `true` en fases de cuenta atrás: el cronómetro, por definición, **nunca termina solo**.

### Medir lo real sin reinterpretar lo planeado
- `FocusPhaseMin/NotesPhaseMin/OffScreenPhaseMin` NO cambiaron de significado: siguen siendo la *configuración planeada*. Los tiempos reales viven en campos NUEVOS (`ActualFocusSec`, `ActualNotesSec`). Reutilizar los viejos con otro significado habría corrompido el histórico de las Fases 1–6.

### Render de código sin librería y sin HTML del usuario
- **Dónde:** `shared/components/TextWithCode.tsx`.
- Parte el texto por fences ``` con una regex y renderiza **nodos de React** (`<pre><code>`), nunca `dangerouslySetInnerHTML`. El contenido lo escribe el usuario o lo pega desde Claude: interpretarlo como HTML sería una inyección esperando a pasar.
- Sin resaltado por lenguaje (solo una etiqueta con el nombre): 30 kB de dependencia para colorear palabras no se justifican aquí.

### La metáfora oculta: por qué el orden importa
- `<Metaphor>` solo se **monta** tras revelar la respuesta, y aun así arranca **colapsada**. Una analogía visible junto a la pregunta es una pista gratis que convierte el recuerdo activo en simple reconocimiento — justo lo que el sistema existe para evitar.

### 🐞 Bug instructivo #12 — un campo nuevo que la reimportación habría BORRADO
- **Dónde:** `ImportService.ReconciliarAsync` (round-trip con Obsidian).
- **Qué pasaba:** al añadir `Card.Metaphor`, el DTO `UpdateCardDto` ganó `Metaphor = null` por defecto. La reimportación llamaba `new UpdateCardDto(pregunta, respuesta)` → el tercer parámetro caía en `null` → y como la metáfora **no viaja al `.md`** (por diseño), reimportar una nota **habría borrado todas sus metáforas** en silencio.
- **Solución:** reenviar explícitamente el valor existente: `new UpdateCardDto(pc.Question, pc.Answer, existente.Metaphor)`.
- **Lección (hermana del bug #11):** al añadir un campo, recorre el **ciclo completo** de quién lo escribe, no solo quién lo lee. Un parámetro opcional con default `null` es un borrado silencioso esperando a ocurrir. Detectado leyendo el código, y cubierto con una prueba de regresión explícita.

## Novedades v0.8 — Conceptos de la Fase 8 (modo trabajo)

### Un campo de tipo en vez de un subsistema paralelo
- **Dónde:** `Subject.Type` + ramas condicionales en `SetupForm`, `usePomodoroTimer` y `StudyPage`.
- La tentación era crear `Proyecto`/`Tarea`/`BloqueTrabajo` como entidades propias. Habría duplicado la bandeja de distracciones, los tiempos reales, la racha y las estadísticas — y habría partido en dos la pregunta "¿cuánto trabajé hoy?". Un enum y dos ramas de UI dan lo mismo con una fracción del código.

### Reglas que dependen de otra entidad viven en el SERVICIO
- FluentValidation valida un DTO *aislado*, así que no puede saber si la materia es de trabajo. La obligatoriedad de objetivo/estimación se comprueba en `PomodoroService.StartAsync`, que ya tiene el `Subject` cargado. Es la frontera de siempre: **formato → validador; coherencia entre entidades → servicio.**

### Derivar en vez de almacenar (y por qué importa aquí)
- El tiempo real nunca es un campo que el usuario escriba: se **suma** de las sesiones completadas. Además de evitar desincronización, tiene un efecto de diseño: no hay forma de "arreglar" el número, que es justo lo que hace fiable la calibración.
- La estimación del proyecto entero tampoco se guarda: es la suma de sus temas. Si se almacenara, algún día diría algo distinto que sus partes.

### Agregación con subconsultas correlacionadas
- **Dónde:** `MetricsRepository.GetPorTemaAsync`.
- Una sola consulta a `Topics` con tres subconsultas por fila (suma de foco, conteo de bloques, conteo de logros). SQLite las resuelve; a memoria llegan solo las filas ya agregadas. Dos detalles: proyección a tipo **anónimo** (el constructor de un record no se traduce — bug #6) y `Sum` casteado a `int?` porque en SQL la suma de un conjunto vacío es NULL, no 0.

### La ilusión de ejecución (y por qué el cierre pregunta primero)
- El repaso tiene su señal anti-ilusión (D-41); el trabajo tiene la suya: **haber estado ocupado no es haber avanzado**. Por eso el cierre exige responder "¿lo lograste?" antes de dejar continuar, y el porcentaje de logro aparece junto a las barras. Un "no" sin castigo es lo que convierte la métrica en información en vez de en teatro.

### 🐞 Trampa evitada #13 — el parámetro opcional que borra datos (otra vez)
- **Dónde:** `topicsService.update(id, nombre, dificultad, tiempoEstimadoMin = null)`.
- Al añadir la estimación al PUT de temas, el handler que solo cambiaba la **dificultad** habría enviado `tiempoEstimadoMin: null` por omisión, **borrando la estimación en silencio**. Es exactamente el bug #12 (`Card.Metaphor` en la reimportación) en otro archivo.
- **Solución:** los dos handlers de la Biblioteca reenvían el valor que *no* están tocando.
- **Lección repetida a propósito:** en un PUT de reemplazo total, *un parámetro opcional con default `null` es un borrado esperando a ocurrir*. Detectado al escribir la firma, antes de que llegara a runtime.

### Página de metodología (`/metodologia`, sub-fase 8.5)
- **Dónde:** `features/metodologia/pages/MethodologyPage.tsx` — contenido estático en JSX, sin sistema de contenido nuevo. 14 mecánicas (8 de estudio, 6 de trabajo), cada una con su enlace a la pantalla donde ocurre; referencias al pie con la nota de no afiliación.
- **Por qué existe:** el "refuerzo pedagógico visible" de la 5.1 vivía disperso en microtextos por pantalla; esta página lo reúne de corrido y le da un destino a los `<WhyBox>` ("Leer más → `/metodologia#trabajo`").
- **⚖️ Copyright:** todo el texto es **paráfrasis original**. Las ideas se explican con palabras propias; los autores se citan como referencia. Ninguna frase transcrita de ninguna fuente.

### 🐞 Bug instructivo #14 — `requestAnimationFrame` no dispara en pestañas ocultas
- **Dónde:** el scroll al ancla (`/metodologia#trabajo`) al llegar por navegación SPA.
- **Qué pasó:** React Router no hace scroll al ancla por su cuenta, así que se hizo en un `useEffect`. El scroll directo no funcionaba (el navegador pisa la posición al montar la ruta), y el primer arreglo lo difirió con `requestAnimationFrame`… que **tampoco** funcionó: los callbacks de animación se PAUSAN cuando la pestaña está en segundo plano (`document.hidden`), y en ese estado el scroll no ocurría jamás.
- **Cómo se encontró:** instrumentando `Element.prototype.scrollIntoView` (0 llamadas) y luego comprobando en la pestaña oculta que un rAF no disparaba mientras un `setTimeout` sí.
- **Solución:** reintentos con `setTimeout` (dispara aunque la pestaña esté oculta) + leer el hash también de `window.location` como respaldo del hook.
- **Lección:** `requestAnimationFrame` es para *animar lo visible*, no un "difiere esto un frame" universal: en pestañas ocultas simplemente no corre. Para diferir trabajo que debe ocurrir sí o sí, `setTimeout`. Otro bug que solo aparece **ejecutando** — el código con rAF compilaba y se leía correcto.

---

## Novedades v0.10 — Conceptos de la Fase 10 (puente al planificador)

### Un contrato antes que un endpoint

La Fase 10 no empezó por el código sino por `CONTRATO-PUENTE.md`: qué sistema es dueño de qué, y la regla que resuelve casi todas las dudas de frontera — *si el feature sigue teniendo sentido cuando dejas de estudiar por completo, no es de Chunker*. El endpoint es la consecuencia de esa frontera, no al revés. Cuando el documento fija los valores (`repaso`, `aTiempo`) y el código emitía otros (`Repaso`, `ATiempo`), **manda el documento**: es lo que dos proyectos distintos leen.

### Derivar en vez de pedir: la velocidad de repaso

El problema: el planificador necesita minutos para contrastar contra la capacidad del día, pero pedirle al usuario "¿cuánto tardas por tarjeta?" es pedir un dato que nadie sabe y que envejece.

La solución no requirió medir nada nuevo. `ReviewLog` ya guarda una fila con su hora por cada calificación; **la diferencia entre dos consecutivas es lo que costó esa tarjeta**. El cálculo es una función pura sobre esa lista de fechas:

- se descartan los huecos **> 5 min** (te levantaste) y **< 2 s** (doble clic),
- se toma la **mediana**, no la media — un solo hueco de 4 minutos arrastraría la media entera,
- por debajo de **20 muestras** el número no es fiable y se usa un respaldo de 30 s.

Lo importante para la honestidad del dato: la respuesta **declara cuál de los dos casos ocurrió** (`origen: "derivado" | "respaldo"`). Un número sin procedencia invita a confiar en él más de lo que merece.

### El día local contra la base en UTC

Toda la app guarda `DateTime.UtcNow`. El puente, en cambio, responde preguntas en el idioma del usuario: "qué hice **hoy**". Esas dos cosas no coinciden.

La traducción se hace **una vez y arriba** — el servicio convierte los bordes del día local a instantes UTC y los repositorios reciben el rango ya hecho:

```csharp
var inicioLocal = DateTime.SpecifyKind(fechaLocal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local);
var finLocal    = DateTime.SpecifyKind(fechaLocal.ToDateTime(new TimeOnly(23, 59, 59, 999)), DateTimeKind.Local);
return (inicioLocal.ToUniversalTime(), finLocal.ToUniversalTime());
```

Si la conversión se repartiera por cada consulta, bastaría con que una se olvidara para que el registro del día saliera mal — y sería invisible salvo de noche. **Este riesgo no se dio por supuesto: se comprobó contra la base real**, donde una sesión con `StartedAt 23:36` y `CompletedAt 00:05` del día siguiente resultó ser, en local, la tarde del día anterior. Exactamente el caso que rompía.

### 🐞 Bug instructivo #15 — `GroupBy` por objeto en una consulta sin seguimiento

**Síntoma:** el puente devolvía **17 sugerencias de "1 tarjeta"** del mismo tema, en vez de una de "17 tarjetas". El total de minutos, en cambio, salía bien.

**El código parecía correcto:**

```csharp
due.GroupBy(c => c.Note!.Topic!)   // agrupar por tema
```

**Qué pasaba:** la consulta trae las tarjetas con `AsNoTracking()`. Sin change tracker, EF Core **no hace resolución de identidad**: materializa una instancia *distinta* de `Topic` por cada tarjeta, aunque las 17 filas apunten al mismo tema en la base. `GroupBy` sobre una entidad compara por **referencia**, así que 17 objetos distintos = 17 grupos de uno.

**Solución:** agrupar por el **valor** que identifica al tema, y sacar la entidad del propio grupo:

```csharp
due.GroupBy(c => c.Note!.Topic!.Id)
   .Select(g => { var tema = g.First().Note!.Topic!; … })
```

**Lección:** en LINQ sobre entidades, agrupa por **clave de valor** (un `Id`, una tupla), nunca por la entidad. Y fíjate en el modo de seguimiento: `AsNoTracking` es la opción correcta para leer, pero cambia la identidad de los objetos bajo tus pies. El bug **compilaba, no lanzaba y los totales cuadraban** — solo se vio ejecutando y mirando la lista.

### 🐞 Desajuste #16 — el contrato decía `repaso`, el código decía `Repaso`

Emitir `nameof(SuggestionType.Review)` es cómodo y se lee bien, pero acopla el JSON público al **nombre del identificador de C#**: renombrar el enum cambia el contrato sin que nada avise. Se detectó al releer `CONTRATO-PUENTE.md` contra la salida real.

Arreglado con una traducción explícita (`ContractNames.Name()`) en un único punto, y el `switch` sin caso comodín silencioso: si mañana se añade un tipo de sugerencia y nadie le da su nombre de contrato, **falla al primer uso** en vez de mandar algo inventado.

---

## Novedades v0.11 — Conceptos de la Fase 11 (cerrar el ciclo)

### Derivar un estado en vez de almacenarlo: el "reporte atendido"

El panel de tarjetas reportadas necesita saber si una marca sigue abierta. La solución obvia sería una columna `Resuelto` y un botón. La que se implementó no guarda nada:

```
marca abierta  ⟺  Card.UpdatedAt es null  ó  Card.UpdatedAt ≤ RoundAnswer.FlaggedAt
```

Es decir: **si editaste la tarjeta después de haberla marcado, el reporte se cerró solo**. Ventajas concretas: no hay un estado que pueda quedar desincronizado con la realidad, no se puede marcar como resuelto lo que no se arregló, y no hace falta UI para gestionarlo. Es el mismo criterio de `Card.Marker`: lo que se puede derivar no se almacena.

El precio es que la derivación **depende de un dato que otro debe escribir**. Por eso lo primero fue comprobar que `PUT /cards/{id}` sella `UpdatedAt` — si no lo hiciera, el panel jamás se vaciaría y la funcionalidad quedaría rota en silencio. Sí lo hacía. Lo que **no** existía era una pantalla que llamara a ese endpoint (ver más abajo).

### El timestamp correcto no siempre es el que parece

El diseño inicial comparaba contra `RoundAnswer.CreatedAt`. Suena razonable: "la fila de mi respuesta". Pero esas filas se crean **al armar la ronda**, todas de golpe y pendientes (D-32), para poder retomarla a medias. `CreatedAt` es la fecha de la *ronda*, no la de la *marca*.

El caso que rompe: creas la ronda el lunes, editas una tarjeta el martes, la marcas como problemática el miércoles. `UpdatedAt` (martes) > `CreatedAt` (lunes) ⇒ el reporte nace "ya atendido" y no aparece nunca. Silencioso, y justo en la funcionalidad diseñada para que nada se pierda.

La lección general: antes de comparar dos timestamps, pregúntate **qué evento sella cada uno**. Dos campos llamados "fecha" en la misma fila pueden referirse a momentos separados por días.

### Un filtro que cambia el significado del aviso (`Subject.Type`)

`GET /study/notas-sin-tarjetas` excluye las materias de tipo Trabajo. Es una línea de código y cambia por completo qué comunica el panel: en un proyecto la nota es **bitácora** (lo que hiciste, para retomar el hilo), no material que debas poder recuperar de memoria. Sin ese filtro, el sistema te estaría pidiendo convertir en flashcards el registro de tu jornada de ayer.

Un aviso que pide algo absurdo enseña a ignorar el panel entero — incluidas las veces que acierta.

### El texto compartido vive en el backend

El prompt de evaluación (11.4) se compone en `RoundEvaluationPrompt` y viaja por API, igual que la tabla Flowtime de `BreakCalculator` (D-51). Dos copias de un texto que debe coincidir se desincronizan a la primera corrección. Y la parte que el sistema **sí** conoce —la materia y los temas de esa ronda— se rellena sola; lo que no puede saber queda como marcador visible entre corchetes, en vez de inventárselo.

### 🐞 Bug instructivo #17 — el endpoint que nadie llamaba

`PUT /api/cards/{id}` existía **desde la Fase 3**, con su servicio, su validador y su sellado de `UpdatedAt`. Estaba probado y funcionaba. Pero al construir 11.3 apareció el problema: no había forma de editar una tarjeta desde la interfaz. `CardsEditor` solo sabía **crear** y **borrar**; ni siquiera había un `cardsService.update` en el frontend.

Consecuencia práctica antes de esta fase: una pregunta mal formulada solo se podía "arreglar" borrándola y creándola de nuevo — **perdiendo su historial de repaso**, que es justo lo que la app existe para acumular.

Es la tercera cara del bug #11. Las tres se parecen y las tres se detectan con la misma pregunta:

| # | Síntoma |
|---|---|
| #11 | Un campo que **se lee** pero que nada escribe |
| #12 / #13 | Un campo que **se escribe** pero que un parámetro por omisión borra |
| **#17** | Un endpoint que **funciona** pero que ninguna pantalla llama |

**Lección:** al dar por hecha una capacidad, recorre el ciclo COMPLETO — quién la escribe, quién la lee y **quién la invoca desde la interfaz**. Que exista en el backend y esté probada no significa que el usuario pueda llegar a ella.

### La trampa #13, otra vez, y cómo se evitó por diseño

`POST /rondas/{id}/respuestas` reemplaza la fila entera. Con los tres campos nuevos, el botón "👍 La saqué" habría enviado las marcas en su valor por defecto (`false`) y **habría borrado el reporte que acababas de poner**, sin avisar.

En vez de recordar añadir los campos en cada llamada, el componente se reestructuró para que solo exista **un** punto de guardado, que siempre manda el estado completo; cada acción pasa un *patch* con lo único que cambia. Así el error deja de ser posible en lugar de depender de acordarse:

```ts
async function guardar(patch: { resultado?: …; preguntaConProblema?: boolean; … }) {
  const marcaPregunta = patch.preguntaConProblema ?? malPregunta   // lo no tocado se reenvía
  …
}
```

Verificado explícitamente: se marca la pregunta, luego se pulsa "La fallé", y se relee la ronda del servidor para confirmar que la marca sigue ahí.

---

## Novedades v0.12 — Conceptos de la Fase 12 (bitácora de Estudio)

### Enmendar una decisión, no rodearla

D-56 fijó que **el tipo de la materia decide el flujo**, y de ahí se siguió sin decirlo que la bitácora era cosa del modo Trabajo. El uso real encontró el hueco: un curso con videos conceptuales y procedimentales entremezclados, donde no sabes cuál es cuál hasta terminar de verlo.

Había dos formas de resolverlo. La cómoda: añadir un `TipoSesion` o una bandera "procedimental" y dejar D-56 intacta. La que se eligió: **admitir que el supuesto era demasiado estrecho y enmendarlo por escrito**, reutilizando el campo que ya existía.

La diferencia importa. La primera opción deja el sistema con dos conceptos solapados y una decisión registrada que ya no describe el código —el peor estado posible para un documento que alimenta PRDs futuros—. La segunda deja una sola forma de cerrar un bloque, y el registro dice exactamente por qué cambió.

D-56 sigue siendo cierta en lo esencial: el tipo decide el **flujo** (apertura con objetivo, fase `cierre`, métricas). Lo que cae es el corolario implícito *"bitácora ⟹ Trabajo"*.

### Antes de escribir en un campo compartido, mira quién lo lee

El PRD pedía verificar quién consume `PomodoroSession.Journal` antes de permitir que Estudio lo escribiera, por miedo a que alguna consulta asumiera *"tiene bitácora, luego es de Trabajo"*. Se auditó, y el resultado fue tranquilizador por una razón concreta: **nadie lo lee**. Solo aparecía en el DTO, el mapeo y la escritura.

Y lo que sí distingue a los dos modos en las consultas resultó ser otro campo:

| Consulta | Filtra por | ¿Afectada? |
|---|---|---|
| `/stats` | `CompletedAt != null` | No — y por eso el tiempo pasa a contar, que era el objetivo |
| `/metricas` | `Achieved == true` | No — en Estudio `Achieved` queda null |
| Evidencia del puente | `esTrabajo ? Achieved : null` | No — ya estaba condicionada al tipo |
| Notas sin tarjeta (11.1) | notas sin `Card` | No — no se crea ninguna `Note` |

Esa es la comprobación que convierte "creo que no rompe nada" en "sé que no rompe nada", y cuesta un `grep`.

### El campo sin validación que parecía tenerla

`Journal` tenía `HasMaxLength(2000)` desde la Fase 8. Parecía validado. No lo estaba: **SQLite no aplica límites de longitud en columnas `TEXT`**, y no existía ninguna regla de FluentValidation para `CompletePomodoroDto` — de hecho ese DTO no se validaba en absoluto.

O sea: antes de esta fase ya se podía guardar una bitácora de un millón de caracteres sin que nada protestara. El límite era decorativo.

Subirlo a 8000 fue, por tanto, dos cosas distintas: cambiar un metadato que no hace nada por sí solo, y **crear el primer límite real** que ese campo ha tenido. La lección general: `HasMaxLength` documenta la intención, no la impone — quien la impone es el validador, y en SQLite conviene no confundirlos.

### El momento de cierre: por qué el texto no se manda al pulsar el botón

El PRD proponía que "Guardar en bitácora" completara la sesión ahí mismo. Habría roto el ciclo: `POST /pomodoros/{id}/complete` se llama **una sola vez**, al salir de la fase `sinPantalla`, y completar dos veces devuelve `409` a propósito desde la Fase 1.

La solución no fue añadir una excepción, sino **reusar el patrón que ya existía**: la fase `cierre` del modo Trabajo captura `logrado` y `bitacora` en el estado local (persistido en `localStorage`, así que un F5 no los pierde) y los manda al final, cuando el ciclo está completo de verdad. La bitácora de Estudio hace exactamente lo mismo.

El resultado es que sigue habiendo **un único camino de cierre** en todo el sistema. La alternativa —completar al instante más una bandera "no completes otra vez"— habría creado una bifurcación que hay que recordar mantener; las Fases 11 y 12 juntas ya dieron cuatro ejemplos de qué pasa cuando un camino no se recorre entero.

### Un documento, no una lista de archivos

Las notas se exportan como **una lista** (`un .md por nota`) porque cada una va a ser un archivo en Obsidian; el separador `<!-- ==== archivo: … ==== -->` lo pone el cliente al copiarlas juntas (D-16).

La bitácora se exporta como **un solo documento**, porque se lee como un diario en orden y no son fichas independientes. Que las dos exportaciones convivan sin parecerse es lo correcto: el formato lo dicta para qué sirve el resultado, no la simetría de la API.

Un detalle que evitó duplicar formato: el endpoint de notas por materia devuelve la misma `List<MarkdownExportDto>` que el de tema, en vez de un texto ya concatenado. Si hubiera devuelto el texto unido, el separador viviría en dos sitios (backend y frontend) y se desincronizarían a la primera corrección.

### 🐞 Bug instructivo #18 — el script de despliegue que dice OK cuando la compilación falló

Durante la verificación, la página seguía mostrando la versión anterior. El bundle servido no contenía el código nuevo, aunque `build-web.ps1` había impreso:

```
OK: frontend compilado y copiado a wwwroot.
```

La causa real: `vite build` **fallaba** con `Unterminated string` (un script de edición había convertido `\n` en saltos de línea reales dentro de una cadena de TypeScript), pero el script de despliegue no comprobaba el código de salida: seguía adelante y copiaba el `dist/` **anterior**, que sí existía y era válido. El resultado es lo peor de los dos mundos: un despliegue que se anuncia correcto y sirve código viejo.

Se detectó porque la verificación no fue "recargar y mirar", sino comprobar el contenido del bundle servido:

```js
(await (await fetch(scriptSrc)).text()).includes('bitacora-card')  // false
```

**Lecciones, dos:**
1. Un script de despliegue debe **fallar ruidosamente**. Un `OK` que no verifica nada es peor que no imprimir nada, porque desvía la búsqueda del problema hacia el sitio equivocado (estuve mirando el estado de React y la caché del navegador antes de sospechar del build).
2. `tsc --noEmit` pasó sin quejarse mientras `vite build` fallaba. No son el mismo chequeo, y pasar el primero no garantiza que haya artefacto nuevo.

*(Añadido: durante la misma verificación el navegador servía un `index.html` cacheado que apuntaba al hash del bundle viejo — el archivo nuevo estaba en `wwwroot` con otro nombre. Al verificar un despliegue conviene mirar QUÉ hash pide la página, no solo qué archivos hay en disco.)*

---

## Novedades — Tests de caracterización (lógica pura)

*(change OpenSpec `tests-caracterizacion-logica-pura`, 2026-10-12)*

### Primera red de tests del repo: xUnit + caracterización, no especificación
- **Dónde:** `backend/Chunker.Tests/` (11 clases, 135 tests), agregado a `Chunker.slnx`.
- **Qué es:** un test de CARACTERIZACIÓN documenta lo que el código produce HOY, no lo que "debería" producir. Se usó para blindar las funciones puras de `Chunker.Application/Services` (`Sm2Scheduler`, `MarkdownParser`, `NoteMarkdownExporter`, `IllusionDetector`, `BreakCalculator`, `ReviewSpeedService`, `MasteryDetector`, `RoundMarkdownExporter`, `RoundEvaluationPrompt`, `JournalMarkdownExporter`, y el método estático puro de `EvidenceService`) antes de que una refactorización futura (p. ej. la migración a FSRS prevista en el PRD) las toque sin que nada avise.
- **Por qué xUnit + Assert nativo:** es el default de facto en .NET moderno — cero librerías de aserción nuevas que aprender ni licenciar.
- **Por qué un archivo de test por función (no uno solo grande):** cada tarea del change tocaba un único archivo, revisable y aprobable por separado sin que el progreso de una función se mezclara con el de otra.

### Funciones dependientes de zona horaria: se caracteriza por invariantes, no por literales
- **Dónde:** `JournalMarkdownExporterTests.cs`, `EvidenceServiceRangeTests.cs`.
- **Qué es:** `JournalMarkdownExporter` (usa `Date.ToLocalTime()`) y `EvidenceService.RangoUtcDelDiaLocal` (usa `DateTimeKind.Local` + `ToUniversalTime()`) dependen del offset de la máquina que ejecuta el test. Un assert contra un string de fecha absoluto pasaría en Bolivia y podría fallar en una máquina con otra zona horaria.
- **El principio, no solo la receta:** en vez de un literal, el valor esperado se RECALCULA dentro del propio test aplicando la misma conversión que hace el código sobre la misma fecha de entrada. Ambos lados sufren entonces el mismo offset, y el test queda en verde sin importar la TZ.

### Siete hallazgos de caracterización (índice — el detalle vive en el comentario `// caracteriza:` de cada test)
Ningún hallazgo se "corrigió" en producción: documentarlos era el objetivo de esta fase, no arreglarlos sin discutirlo antes.

| # | Hallazgo | Dónde se documenta |
|---|---|---|
| 1 | `Sm2Scheduler.Parse` es sensible a mayúsculas/minúsculas (`"OTRAVEZ"` no matchea `"otraVez"`) | `Sm2SchedulerTests.cs` |
| 2 | `Sm2Scheduler.Apply` con calificación "Bien" NO modifica `EaseFactor` (solo Dificil/Facil/OtraVez lo tocan) | `Sm2SchedulerTests.cs` |
| 3 | `MarkdownParser`: un `id` corrupto en el frontmatter se ignora en silencio (sin excepción, sin log) | `MarkdownParserTests.cs` |
| 4 | Asimetría exportar/importar: `NoteMarkdownExporter` NO normaliza tags a minúscula al exportar, pero `MarkdownParser` sí al reimportar | `NoteMarkdownExporterTests.cs` |
| 5 | `MasteryDetector.IsTopicMastered`: la rama `total == 0` es código inalcanzable (la rama anterior, `< RepasosMinimos`, siempre la intercepta primero) | `MasteryDetectorTests.cs` |
| 6 | `JournalMarkdownExporter.Sanear` conserva tildes/ñ (usa `char.IsLetterOrDigit`, Unicode-aware) — no sanea a ASCII puro | `JournalMarkdownExporterTests.cs` |
| 7 | `EvidenceService.RangoUtcDelDiaLocal` cubre el día hasta `23:59:59.999`, no la medianoche exacta del día siguiente — 1 ms menos que 24 h | `EvidenceServiceRangeTests.cs` |

### Hueco de cobertura anotado (no cerrado): redondeo `.5` en la mediana de `VelocidadRepaso`
- **Dónde:** `ReviewSpeedTests.cs`.
- Los casos de mediana par/impar se construyeron con datos que dan un resultado entero exacto, evitando a propósito el caso donde la mediana cae en `.5`. Ahí `Math.Round` usa redondeo bancario (`MidpointRounding.ToEven`), y el resultado dependería de si el entero vecino es par o impar. A diferencia de los 7 hallazgos de arriba, este punto NO quedó caracterizado con ningún valor concreto: es un hueco legítimo de cobertura, pendiente de cerrar si alguna vez importa el comportamiento exacto en ese borde.

---

## Novedades — Aislar la base de prueba de la real

*(change OpenSpec `aislar-base-de-prueba`, 2026-10-15)*

### Aislación forzada por código, no por convención
- **Dónde:** `TestingDatabaseGuard.cs` (función pura, `Chunker.Application.Services`), invocada en `Program.cs` antes de `AsegurarDirectorioSqlite`/`Migrate`.
- **Qué es:** hasta este change, no apuntar la verificación a la base real dependía de que quien verificaba recordara pasar la cadena de conexión correcta a mano. Ahora el entorno `Testing` tiene un guard que **aborta el arranque** si la cadena resuelta sigue apuntando a `C:\chunker` (real) o a `chunker.db` (dev) — el mismo patrón fail-fast que ya existía para la sección `Jwt` ausente, aplicado a un riesgo distinto: no un dato de configuración faltante, sino una corrida de verificación que podría escribir sobre datos de Irving.
- **Alternativa descartada:** formalizar el truco manual (env-var + script) en un script único. Se descartó porque sigue dependiendo de pasar la cadena correcta — más fácil de usar, pero igual de fácil de saltearse por error. El guard por código no tiene ese punto de fuga.

### Entorno `Testing` de primera clase (vs. seguir con env-vars sueltas)
- **Dónde:** `appsettings.Testing.json` + launch profile `test` (`launchSettings.json`).
- **Decisión:** ASP.NET ya compone `appsettings.{Environment}.json` sobre `appsettings.json`, así que agregar un tercer entorno (además de `Development`/`Production`) es aditivo: cero cambios de comportamiento en los otros dos. La base descartable usa una ruta relativa propia (`chunker-test.db`, distinta de la de dev) en vez de `%TEMP%`, porque `appsettings` no expande variables de entorno y una ruta absoluta por máquina hubiera sido menos portable.

### Función pura también para un guard de arranque
- **Por qué:** igual que los exportadores/schedulers de la Fase 0–12, `TestingDatabaseGuard.IsProtectedDatabase` no lee archivos ni variables de entorno — recibe la cadena de conexión y el nombre de entorno ya resueltos. Permite testear los casos borde (mayúsculas, separadores mixtos, prefijo de carpeta parecido, cadena ausente/malformada) sin levantar ninguna infraestructura, con el mismo criterio que ya regía las funciones de `Chunker.Application/Services` desde los tests de caracterización.

---

## Novedades — Conceptos del change `ui-hub-repaso-y-mezclas`

*(2026-10-15 — resumen breve para repasar; el detalle de cada decisión vive en `openspec/changes/ui-hub-repaso-y-mezclas/design.md`, D1–D7, y en las entradas 99–100 del apéndice)*

- **Dato ya existente, UI nueva.** El backend ya traía `reviewsDue`/`nextReview`/`reviewUrgency` por materia (changes previos); esta fase solo hizo VISIBLE esa señal en el hub. No se tocó backend.
- **Ordenar ≠ decorar (D2).** `reviewUrgency` entra en un `Array.sort` (estable) como único uso; nunca se convierte en badge ni color de alarma. Es la línea concreta, en código, entre "informar" y "presionar" que pide "proceso, no producto" (LHTL).
- **Un filtro, dos features (D4/D7).** Lanzar una mezcla y "Repasar esta materia" NO son dos mecánicas: son el mismo `?subjects=` sobre la MISMA pantalla `/repaso-espaciado`. Reduce superficie de código y de qué puede romperse.
- **Un paso intermedio deliberado (D3).** El botón de repaso del hub ya no entra directo a `/repaso-espaciado`: pasa por `/mezclas`, donde "Repasar todo" sigue siendo la acción dominante. Es el ejemplo de un trade-off aceptado por escrito (ver design.md → Risks) en vez de optimizado en silencio.
- **El porqué vive donde se decide (D5).** El consejo "agrupa materias relacionadas" aparece al CREAR una mezcla, no como cartel fijo — mismo patrón que los microtextos de la Fase 5.1.
- **Dos decisiones de implementación que el `design.md` no preveía** (apéndice 99–100): el fallback de urgencia desconocida (→ `aTiempo`, igual que el backend) y por qué la fecha de "próximo repaso" fuerza `timeZone: 'UTC'` en el formateo.
- **Cero bugs de esta fase:** la pasada de refuerzo del tester (9 tests nuevos en 3 archivos + 2 archivos de test nuevos para código sin cobertura previa) no encontró comportamiento incorrecto — todos los casos borde confirmaron lo ya diseñado.

---

## Novedades — Conceptos del change `carga-en-bloque-de-curso`

*(2026-10-16 — resumen breve para repasar; el detalle completo de cada decisión vive en `openspec/changes/carga-en-bloque-de-curso/design.md`, D1–D5. Aquí solo las decisiones de ALCANCE nuevas: qué se decidió, la alternativa descartada y por qué. El código está comentado como material de estudio; esto es el índice.)*

Una vía nueva para cargar un curso estudiado **offline** (un `.md` jerárquico: materia → temas → notas → tarjetas), separada del round-trip, que ancla el primer repaso a la fecha en que se estudió sin fabricar historial. Cuatro decisiones de alcance:

- **D1 — Parser nuevo (`CourseMarkdownParser`), no extender `MarkdownParser`.**
  - *Qué:* un parser propio, función pura `texto → ParsedCourse`, para la gramática del curso (frontmatter de materia + N temas + N notas + flashcards).
  - *Alternativa descartada:* generalizar `MarkdownParser` (el del round-trip de UNA nota) con un modo "jerárquico".
  - *Por qué:* son dos contratos distintos (reconciliar una nota por `id`/`^marker` vs. crear jerarquía nueva). Mezclarlos arriesgaría el round-trip —que ya funciona— sin beneficio; separados, cada parser queda simple y testeable. Se reutiliza solo la *convención* `pregunta :: respuesta`, pero sin esperar `^marker` (contenido nuevo, Marker siempre null).

- **D2 — Backdating: solo se corre `NextReview`, con `Repetitions=0`.**
  - *Qué:* la agenda de una tarjeta importada nace igual que un alta normal (`Interval=0`, `EaseFactor=2.5`, `Repetitions=0`); lo único retrodatado es `NextReview = fecha-estudio + 1 día`. Sobrecarga nueva `Sm2Scheduler.CreateInitial(cardId, firstReview)`; el alta normal delega con `UtcNow` (comportamiento idéntico al de antes).
  - *Alternativa descartada:* setear `Repetitions=1`/`Interval=1` para "simular" un repaso ya hecho.
  - *Por qué (LHTL / anti-ilusión):* con `Repetitions=0` el primer repaso REAL sigue siendo el primero para SM-2 (progresión 1→6→×ease) y el detector de ilusión de competencia sigue funcionando, porque no hay calificaciones fabricadas. El `+1 día` (y no la fecha pelada ni "todo vencido hoy") refleja que la exposición inicial ya ocurrió al estudiar; el primer repaso *espaciado* es el día siguiente. El cálculo de la fecha lo hace el servicio, no el scheduler, para que el scheduler siga siendo determinista.

- **D3 — Servicio nuevo (`CourseImportService`) que orquesta repos directos, bajo UNA unidad de trabajo.**
  - *Qué:* el servicio resuelve crear-o-reutilizar materia/tema **por nombre**, crea notas y (solo en Estudio) tarjetas con la agenda retrodatada, y confirma todo con un único `SaveChanges` al final.
  - *Alternativa descartada:* reutilizar los servicios de alta existentes (`SubjectService`/`TopicService`/`NoteService`/`CardService`).
  - *Por qué:* cada uno de esos servicios hace su PROPIO `SaveChanges` (no habría atomicidad: un archivo que falla a mitad dejaría jerarquía a medias) y `CardService` agenda SIEMPRE "hoy" (incompatible con el backdating). Se reutilizan los *patrones* (ContentHash de la nota, `Sm2Scheduler`), no las clases self-saving. **Trabajo no genera repasos:** un proyecto no usa repetición espaciada, así que aunque el `.md` traiga `#flashcards`, en Trabajo no se crean tarjetas ni agendas.

- **D4 — Endpoint separado `POST /api/import/course`, no mezclado con `/import/markdown`.**
  - *Qué:* vía HTTP propia que recibe el contenido del `.md` (mismo patrón copiar/pegar: sin acceso al vault) y devuelve un `CourseImportSummaryDto` propio. Responde **200 incluso al rechazar**: el rechazo del frontmatter es un resultado de negocio (`rejectionReason`), no un error HTTP.
  - *Alternativa descartada:* reutilizar `/import/markdown` y su `ImportSummaryDto`.
  - *Por qué:* el round-trip RECONCILIA por GUID (cuenta "actualizadas"); esta vía CREA (cuenta "creados" y distingue materia nueva de reutilizada). Mezclar las dos semánticas en un endpoint/DTO confundiría a la UI.

- **Cero bugs de esta fase:** 52/52 tests en verde; la pasada del tester no encontró comportamiento incorrecto. Los casos borde (frontmatter inválido, tipo desconocido, fecha futura, Trabajo con flashcards, materia/tema reutilizados) confirmaron lo diseñado.

## Novedades — Conceptos del change `tema-claro-oscuro-y-paleta`

- **D1 — Tema por tokens + `data-theme` en `<html>`, con script anti-flash en `index.html`.**
  - *Qué:* el color vive en variables CSS; el claro se activa por `prefers-color-scheme` o `[data-theme]` (3 estados: sistema / claro / oscuro). Un script inline fija el atributo ANTES del primer pintado; React solo lo refleja y persiste en `localStorage`.
  - *Alternativa descartada:* fijarlo en `main.tsx`/efecto, o clases por componente.
  - *Por qué:* esperar a React produce un destello del tema equivocado; los tokens evitan tocar las ~38 reglas que usan `var(--accent)`. Costo asumido: la regla "guardado > sistema" existe duplicada (`theme.ts` e `index.html`), anotada en ambos comentarios.

- **D2 — El color de materia se mapea al preset Okabe-Ito más cercano EN EL RENDER, sin migrar la BD.**
  - *Qué:* `nearestPreset` (distancia RGB) pinta cualquier `Subject.Color` viejo; el alta/edición solo ofrece los 7 presets.
  - *Alternativa descartada:* migración de datos.
  - *Por qué:* reversible, sin backend; presets seguros para daltonismo y sin chocar con los colores de estado.

- **D3 — "Sin pantalla" sigue negro en ambos temas** (`--black` no se redefine en el bloque claro): descanso visual (LHTL ficha 1), la solución más simple y robusta.

- **D4 — La señal de enfoque se ata al SUB-ESTADO de recuperación, no a la ruta.** `FocusSignal` se monta mientras se recupera (antes de revelar) y desaparece al revelar. Estática y solo en 4 pantallas: sin animación y minoritaria para no habituar (testing effect + atención, Yerkes-Dodson).

- **D5 — Los hex de la spec son relleno/marca; el TEXTO puede usar una variante más clara del mismo matiz** (`--accent-text`) cuando el hex fijado no alcanza AA sobre el fondo (p. ej. en oscuro). Registrado en la spec `visual-theme`, requisito de contraste.

- **Resumen para repasar:** (1) tokens + atributo > clases por componente; (2) anti-flash = decidir el tema antes del render; (3) lógica pura de tema (`resolveInitialTheme`) = testeable; (4) mapear en render > migrar datos; (5) paleta Okabe-Ito por accesibilidad; (6) la señal de enfoque marca el momento de recuperar, no decora; (7) el contraste AA se verifica por par texto/fondo en cada tema.

## Novedades — Conceptos del change `ui-hub-jerarquia-y-cierre-guiado`

*(2026-10-16 — resumen breve para repasar; el detalle vive en `openspec/changes/ui-hub-jerarquia-y-cierre-guiado/design.md`. Aquí solo las decisiones de ALCANCE: qué se decidió, la alternativa descartada y por qué. El código lleva comentarios QUÉ/POR QUÉ; esto es el índice.)*

- **Jerarquía del hub por tamaño, reusando tokens.**
  - *Qué:* la acción de estudio pasa a ser lo más grande; las estadísticas bajan a `--text-sm`/`--muted`. Se editan tamaños y grilla, sin paleta nueva.
  - *Alternativa descartada:* clases nuevas por componente.
  - *Por qué:* no escala y duplica el sistema. LHTL ficha 14: despriorizar métricas de producto también en lo visual, no solo en el dato.

- **Tarjeta calma + modal informativo "peek" (solo lectura).**
  - *Qué:* la tarjeta muestra nombre, "Empezar", chip quieto "N sin tarjetas" y repaso del día; el detalle (desglose por tema, última vez, contexto) vive en `SubjectPeekModal`, que se abre desde el cuerpo de la tarjeta. Es un control enfocable real; "Empezar" usa `stopPropagation`; cierra con clic afuera o Escape.
  - *Alternativa descartada:* que el modal reemplace `/materia/:id`, o un `div` clickeable sin foco.
  - *Por qué:* mezclaría MIRAR con ACTUAR (la página sigue siendo la accionable; "Eliminar" salió del hub hacia ella) y un `div` sin foco rompe teclado y lectores de pantalla.

- **"Continuar" sobre `LastActivity` + "último tema" derivado.**
  - *Qué:* `pickContinueSubject` (función pura) elige la materia de actividad más reciente; el backend suma `LastTopicId`/`LastTopicName` al agregado, tomados del MISMO pomodoro que fija `LastActivity` (StartedAt máximo). Derivado por consulta, sin columna ni migración.
  - *Alternativa descartada:* endpoint nuevo de sesiones.
  - *Por qué:* casi todo el dato ya estaba servido; y una sola puerta "Continuar" elimina dos botones con la misma etiqueta (rastro de información, Nielsen #4). Al salir ambos campos de la misma fila, no pueden contradecirse.

- **Cierre guiado: prominente, nunca obligatorio.**
  - *Qué:* tras el pomodoro, "crear tarjetas de esta nota" es la acción principal; tras la ronda, una secuencia corta que termina en "Calificá en repaso" (`/repaso?topics=`).
  - *Alternativa descartada:* forzar el paso.
  - *Por qué:* rompería "nota ahora, tarjetas después" y suma carga justo tras el foco. Se asegura la recuperación activa guiando, sin coaccionar; una ronda sin calificar no entra a SM-2, y la señal lo hace explícito.

- **Estado de cierre como ETAPAS por nota y CONTEO agregado, nunca barra ni %.**
  - *Qué:* `NoteStages` ("estudiada · nota · tarjetas pendientes") solo a nivel nota; `TopicClosureCount` ("N notas · M sin cerrar") por tema; chip "N sin tarjetas" por materia. Lógica pura en `closure.ts`.
  - *Alternativa descartada:* barra de progreso, % o línea de tiempo.
  - *Por qué:* un % premia "llenar la barra" (ilusión de competencia, ficha 14). Se muestra qué falta, no cuánto se logró.

- **Pegar lote: pegar -> revisar -> guardar.**
  - *Qué:* `CardsEditor` parsea `pregunta :: respuesta` (parte en el PRIMER `::`), muestra un preview con las líneas inválidas señaladas y guarda solo las válidas, una por una sobre ESTA nota (`POST /notes/{id}/cards`).
  - *Alternativa descartada:* `cards/lote` (crea una nota contenedora NUEVA, no sirve aquí) y auto-importar sin revisión.
  - *Por qué:* decidir qué merece recuperarse es la mitad del estudio; el usuario cura.

- **Importar a una materia existente (`subjectId` opcional en `POST /import/course`).**
  - *Qué:* `ImportIntoSubject` manda el id; el servicio asocia TODO a esa materia e IGNORA el `materia:` del archivo. Id inexistente = rechazo sin escribir. Si la materia destino es de Trabajo, no se crean tarjetas aunque haya `fecha-estudio`.
  - *Alternativa descartada:* endpoint nuevo, o dejar que el nombre del archivo decida.
  - *Por qué:* reusa parser y backdating sin duplicarlos; estando dentro de una materia el archivo no debe apuntar a otra. Al ser opcional, el comportamiento histórico no cambia.

- **Filtro por tema en repaso (`topics=`, `topicIds`).**
  - *Qué:* `GET /reviews/due?topics=A,B` acota por tema; con `subjects` es la INTERSECCIÓN (AND). Mismo parseo tolerante y fail-closed que `subjects` (un `topics` presente pero sin ids válidos devuelve cola vacía, nunca "todo"). `RoundDto.TopicIds` (derivado de `RoundTopic`, sin columna) alimenta el enlace "Calificá en repaso".
  - *Alternativa descartada:* un endpoint propio para "repasar esta ronda".
  - *Por qué:* mismo patrón que las mezclas (un filtro, varias pantallas). Fail-closed: ante un filtro roto es más seguro no mostrar nada que mostrar tarjetas ajenas.

- **Resumen para repasar:** (1) jerarquía visual = tamaño, no paleta nueva; (2) calma en la tarjeta, detalle on-demand; (3) mirar (modal) != actuar (página); (4) derivar por consulta > guardar columnas; (5) guiar el cierre sin obligarlo; (6) etapas/conteos, jamás % ni barras; (7) revisar antes de guardar un lote; (8) filtros opcionales y compatibles hacia atrás, fail-closed.
- **Pendiente:** la verificación en navegador (grupo 10) sigue sin hacerse; no se registraron bugs en el apply.

## Novedades — Tinte de modo claro y tests de "intención" sobre CSS

### Test de intención sobre el CSS fuente (y sus límites)
- **Qué:** `lightModeTint.test.ts` lee `index.css` como texto y verifica CÓMO se deriva cada variable (p. ej. que `--surface-2` mezcle `var(--accent)` y no `white`), en vez de medir el color resuelto.
- **Por qué:** jsdom no computa `color-mix`, así que no hay color real que medir en un test unitario. El test corta la regresión en CI, pero NO prueba cómo se ve la página: eso sigue siendo la verificación en navegador.
- **Compromiso:** detecta que alguien vuelva a mezclar hacia `white`; no detecta que un valor elegido sea ilegible. Por eso la verificación visual va aparte.

### Derivar superficies del acento, no de blanco
- **Qué:** en modo claro, cada nivel (página → tarjeta → caja interna) mezcla el acento con un gris base propio, con un porcentaje de acento que CRECE hacia adentro (8 → 12 → 16 %) y exige un salto mínimo de luz entre niveles.
- **Por qué:** mezclar hacia `white` lava el tinte y deja la caja interna casi blanca. Con una base gris explícita y el acento aportando el tinte, la escalera de luz se mantiene y el color sigue siendo de la paleta.
- **Ojo:** los valores vienen de la receta del artefacto "Paletas Chunker"; si se cambian, hay que re-verificar contraste AA.

## Novedades — Conceptos del change `separar-practica-y-repaso-espaciado`

### La práctica no toca la agenda: de propiedad accidental a requisito con test
- **Qué:** responder una tarjeta en una ronda (fase "Practicar y mejorar tarjetas") NO modifica su `ReviewSchedule` ni agrega filas a `ReviewLog`. Esto SIEMPRE fue cierto —`RoundService` nunca aplica SM-2—, pero era una propiedad accidental del diseño, sin prueba que la defendiera.
- **Ahora es un requisito con test:** `PracticaNoTocaAgendaTests` (backend) lo fija con tres casos —fallar no adelanta el repaso, acertar no alarga el intervalo, practicar el mismo tema dos veces en un día no cambia nada—. Nace VERDE (es caracterización de comportamiento existente), relee la agenda desde un contexto nuevo para probar lo PERSISTIDO, no lo rastreado en memoria.
- **Por qué importa:** el modelo de dos fases (adquirir ≠ retener) se construye SOBRE esta invariante. Fijarla con test evita que un cambio futuro en `RoundService` empiece a mover el calendario sin que nadie lo note.

### Estado de aprobación en la tarjeta, acción de aprobar en el tema
- **Qué:** la aprobación es una FECHA en `Card` (`ApprovedAt`, nulo = en práctica), pero el usuario la ejerce sobre un TEMA (`POST /topics/{id}/approve`), que sella la fecha en las tarjetas de ese tema que estaban en práctica.
- **Por qué el estado en la tarjeta y no en el tema:** un tema acumula notas nuevas con cada pomodoro. Si el estado viviera en el tema, al aprobarlo una vez todas las tarjetas FUTURAS de ese tema entrarían directo a la retención sin pasar por la práctica — justo el defecto que el change corrige. Con el estado en la tarjeta, lo nuevo siempre nace en práctica y el tema solo reporta "N tarjetas sin aprobar".
- **Por qué la acción en el tema:** el usuario razona por temas ("cuando de un tema van a estar todas bien"), no por nota ni por tarjeta suelta; el tema ya es la unidad de dificultad y de selección de práctica.
- **Por qué una fecha y no un booleano:** la fecha ancla la resiembra del primer repaso (las tarjetas sin historial se agendan desde la aprobación, no desde que se crearon) y deja rastro de cuándo graduó cada tarjeta. Reversible con `return-to-practice`, que **no** borra agenda ni historial.

## Novedades — Conceptos del change `confirmacion-feedback-y-pausa-pomodoro`

*(2026-10-17 — resumen breve para repasar; el detalle completo de D1-D8 vive en
`openspec/changes/confirmacion-feedback-y-pausa-pomodoro/design.md`. Aquí solo las
decisiones de ALCANCE NUEVAS, tomadas durante el apply y no resueltas de antemano por
design.md. El código lleva comentarios QUÉ/POR QUÉ propios; esto es el índice.)*

Tres pulidos agrupados: modal de confirmación in-app (reemplaza `window.confirm`),
feedback de formularios, y pausa/terminación del pomodoro con estado persistido en el
servidor (D1 reemplaza el binario `CompletedAt` por un enum `PomodoroStatus` explícito;
D3 evalúa el límite de pausa contra el reloj del SERVIDOR, no el del cliente; D5 hace que
el servidor mande sobre el `localStorage`, que queda como caché subordinada; D7 cambia
las consultas de métricas/racha/puente de `CompletedAt != null` a `Status == Complete`,
porque un `Incompleto` también tiene `CompletedAt` seteado pero no cuenta como logrado).

- **"Cerrar sin nota" como endpoint propio, no una señal en `/complete`.**
  - *Qué:* design.md D6 dejaba abierto cómo resolver un pendiente sin nota ("vía
    `complete` con una señal, o un endpoint `.../close-without-note`, a decidir en la
    tarea"). Se implementó como endpoint separado: `POST /{id}/close-without-note`.
  - *Alternativa descartada:* sobrecargar `POST /{id}/complete` con un flag
    `sinNota: true`.
  - *Por qué:* mantiene `CompletePomodoroDto` con un solo significado ("se completó con
    nota/datos reales") en vez de dos caminos semánticamente distintos (Completo vs.
    Incompleto) agazapados detrás del mismo cuerpo opcional. El endpoint propio es
    además más fácil de auditar en Swagger/tests: su sola existencia dice qué hace.

- **Conflicto de otro dispositivo: se resuelve TERMINANDO la sesión ajena, no
  descartándola en el cliente.**
  - *Qué:* si `/pendiente` devuelve un ciclo `EnCurso`/`Pausado` cuyo `sessionId` no
    coincide con el del `localStorage` local, `StudyPage` no deja arrancar nada nuevo:
    ofrece un único botón que llama a `POST /{id}/terminate` sobre la sesión del
    SERVIDOR (no la local, que puede ni existir) y de ahí cae al flujo normal de
    pendiente de cierre.
  - *Alternativa descartada:* dejar que el usuario "descarte" el conflicto sin tocar el
    servidor, o intentar reconstruir el timer con el DTO ajeno.
  - *Por qué:* no hay timestamps locales de ESE ciclo (corrió en otro dispositivo o se
    perdió el `localStorage`) para reconstruir su reloj con precisión; terminar es la
    única salida que no arriesga mentir sobre cuánto foco se hizo, y reutiliza la MISMA
    ruta de resolución (`PendienteDeCierre`) que cualquier otra terminación.

- **Evaluación del límite de pausa centralizada en un método privado, reusado por
  `Resume` y `GetPending`.**
  - *Qué:* `EvaluatePauseLimitAsync(session, ct)` (privado, recibe la entidad) es la
    ÚNICA implementación de "¿venció el límite de 10 min?"; `ResumeAsync` y
    `GetPendingAsync` la llaman en vez de repetir la resta de fechas cada uno.
  - *Alternativa descartada:* repetir la comparación `ahora - PausedAt > límite` en cada
    lugar que necesita saber si una pausa venció.
  - *Por qué:* design.md D3 exige que el límite atrape también "se cortó la luz" / "no
    volvió a la pestaña" — eso significa evaluarlo en más de un punto de entrada
    (reanudar explícito Y consultar el pendiente al entrar a `/estudiar`). Centralizarlo
    evita que un tercer punto de entrada futuro (p. ej. un endpoint de estadísticas)
    implemente el límite con un número distinto por copiar mal la condición.

- **Bug real encontrado por el `tester` y corregido por el orquestador** (detalle en
  COMANDOS.md): `AddDistractionAsync` seguía mirando `CompletedAt == null` para decidir
  si una sesión admite distracciones nuevas, en vez de `Status != InProgress`. Con el
  estado explícito de D1, una sesión `Pausada` o `PendienteDeCierre` también tiene
  `CompletedAt` nulo, pero el usuario NO está enfocado en ese momento — admitir
  distracciones ahí sería un hueco real, no cosmético.

- **Resumen para repasar:** (1) estado explícito > binario inferido cuando hay más de
  dos situaciones reales que distinguir (D1); (2) el límite temporal lo evalúa el
  SERVIDOR, el cliente solo lo muestra (D3); (3) `localStorage` como caché subordinada:
  ante cualquier duda, gana el servidor (D5); (4) al migrar un campo de "existe" a
  "tiene el valor correcto", auditar TODAS las consultas que lo leían bajo el criterio
  viejo (D7 + el bug de `AddDistractionAsync`); (5) centralizar una regla temporal
  evaluada desde varios puntos de entrada, no copiarla.

## Novedades — Conceptos del change `study-core-ai-tutor-loop-and-pause`

*(2026-10-26 — resumen breve para repasar; el detalle de G/F/A/B y D1-D13 vive en
`openspec/changes/study-core-ai-tutor-loop-and-pause/design.md`. Aquí solo el índice de
las decisiones de ALCANCE y los checkpoints LHTL; el código lleva sus comentarios
QUÉ/POR QUÉ propios.)*

Un change grande en cuatro bloques: G (higiene técnica), F (pulido de UI), A (núcleo de
estudio: el lazo con la IA) y B (pausa y urgencia por tarjeta). El eje de A es el **lazo
de tutor con la IA**; el de B es **pausar una materia sin fingir que el tiempo no pasó**.

- **Claude es TUTOR, no autor (LHTL, ficha 17).** Las preguntas y respuestas son de
  Irving, con sus palabras; la IA valida contra el Recurso, explica por qué algo está mal
  y pide reformular. Por eso el importador "Actualizar preguntas" **nunca borra** una
  tarjeta y versiona por `^marcador` global (D4): mejorar no es reemplazar al autor. Un
  marcador desconocido es **error reportado**, no un duplicado en silencio.
- **El Recurso vive en la nota, fuera del repaso.** `Note.Resource` alimenta al tutor
  (recolección por tema/materia, D5) pero NO se muestra en `/repaso-espaciado` ni en la
  práctica: ver la fuente al recordar sería la ilusión de competencia. Tampoco se exporta
  al vault (caracterización en verde).
- **Autoreporte a las 3 fallas (D6, RESUELTO en el apply): se DERIVA, no se guarda.** Se
  cuentan los `RoundAnswer` con `Result == Missed` y `CreatedAt` posterior a
  `UpdatedAt ?? CreatedAt` de la tarjeta — editar la tarjeta resetea el conteo gratis. Se
  usa `RoundAnswer.CreatedAt` (único timestamp por respuesta = fecha de la ronda). Riesgo
  fijado por test: **calificar en el repaso NO toca `UpdatedAt`** (si no, cerraría marcas).
- **Pausar la app NO pausa el olvido (B1).** Las fechas SM-2 no se tocan: lo que cambia es
  cómo se presenta (fuera del rojo y de "repasar hoy", chip calmo "En pausa desde el
  {fecha}", pregunta breve "¿por qué la pausas?" sin bloquear). Al retomar, el **regreso
  escalonado** (`ReturnPlan`, función pura) reparte las vencidas en días con tope de 20 y
  **las de más riesgo primero** (atraso relativo al intervalo — la misma medida que la
  urgencia por tarjeta de B4). El tope reparte, no limita: "seguir con las de mañana".
- **Urgencia por TARJETA, no por grupo (B4/B5).** Cada tarjeta se mide con SU intervalo
  (antes el tema usaba el intervalo mayor y tapaba a una urgente de intervalo chico); la
  consulta liviana `ListUrgencyInputsAsync` trae solo lo que la urgencia necesita. Es
  algoritmo interno de Chunker: el `CONTRATO-PUENTE.md` no cambia.
- **"Practicar de nuevo" con aviso, sin bloqueo (A2g).** Tras mejorar tarjetas se ofrece
  repetir la práctica barajada con TODAS (no solo las cambiadas), con el aviso "mejor tras
  un descanso o mañana": practicar de inmediato solo las nuevas cae en la ilusión de
  competencia (siguen en la memoria de trabajo), pero no se prohíbe — es adquisición, y la
  práctica no toca el calendario.

- **Resumen para repasar:** (1) la IA mejora, nunca reemplaza al autor ni borra tarjetas;
  (2) la fuente (Recurso) alimenta al tutor pero no se ve al recordar; (3) estados como el
  autoreporte o la marca "revisar" se DERIVAN de los datos que ya existen, sin columnas de
  más; (4) una pausa honesta cambia la presentación, no las fechas, y el regreso prioriza
  el riesgo; (5) medir la urgencia por la unidad real (la tarjeta), no por el grupo que la
  contiene.

**Pasada del tutor (12.2):** los cuatro checkpoints LHTL del cierre (tutor no autor,
Recurso fuera del repaso, pausa sin culpa, "Practicar de nuevo" con aviso) quedaron
verificados contra el código y sus tests; sin observaciones que corregir. La ficha 17 de
`EVALUACION-PRINCIPIOS-LHTL.md` ya se actualizó en la tarea 6.6.

## Novedades — Conceptos del change `unify-design-system-across-app`

- **El relieve del primario vive en la BASE, con lista de exclusiones (D1).** Antes solo existía
  en el hub (`.cta-botones`, `.subject-card-acciones`) y el resto de la app salía plano. Ahora
  `button:not(...)` y `.boton-link` lo llevan en todas partes. Alternativa descartada: darlo a
  `button{}` sin exclusiones (pintaría chips, pestañas y cabeceras). **Consecuencia que hay que
  recordar:** ese selector tiene especificidad alta, así que cualquier botón con aspecto propio
  (enlace, "¿por qué?", métafora, selector de color) DEBE estar en la lista de `:not()`; si no,
  hereda borde y sombra. La guarda son `buttonHierarchy.test.ts` y `toggleOptions.test.ts`.
- **Dos niveles que parecen botón, también para las opciones elegibles.** La elegida es primaria
  y las demás secundarias; el estado vive en `aria-pressed`, ya no en una clase `activo`.
  Alternativa descartada: tinte "activo" sobre `ghost` (no se leía como botón y, en Estudiar,
  quedaba oscuro con texto ilegible). El `ghost` queda para la barra, "Salir de la sesión"
  (LHTL: no debe competir con recordar) y los botones de peligro (BACKLOG).
- **Columna de luz con `--nav-indicator`.** El indicador de la sección activa es el acento en
  oscuro y `--nav-active` en claro, porque el acento claro daba 2,35:1 sobre la barra oscura y un
  gráfico necesita 3:1. Alternativa: relajar el requisito; se prefirió el token.
- **"Un ícono por significado" manda sobre el diseño.** `Dumbbell` ya era `ConstancyIcon` y
  `icons.test.ts` prohíbe repetir; Practicar usa `Repeat` (libre al pasar Repasar a calendario).
- **`FilePicker`:** oculta el `input[type=file]` y entrega `{name, content}[]` ya leídos, para que
  quien lo usa no toque el `File`. Mantiene el comportamiento nativo (selector del sistema, varios
  archivos). Es el único control que se reemplazó; select, hora y fecha ya heredaban el tema.
- **Fuera de alcance, anotado en BACKLOG:** botones `ghost danger`, popups nativos de fecha y
  select, y el subrayado de la sección activa dentro del desplegable "Más".

- **Resumen para repasar:** (1) un estilo global necesita lista de exclusiones y tests que la
  vigilen; (2) un toggle es "elegida = primaria, otras = secundarias", con el estado en
  `aria-pressed`; (3) el contraste de un indicador se mide, y si no llega se cambia el token, no
  el requisito; (4) un ícono por significado; (5) el tamaño de una casilla no debe depender de la
  marca: se centra por porcentajes.

**Pasada del tutor (modo inline):** las señales LHTL siguen intactas. "Recupera de memoria" es un
`div role="note"` y no hereda aspecto de botón; "Salir de la sesión" sigue terciario; los chips
de estado no llevan relieve; no se tocó ningún texto de los flujos de recuerdo activo. Los
comentarios nuevos (`FilePicker.tsx`, bloques de `index.css`, `toggleOptions.test.ts`) llevan
qué + por qué. Sin observaciones que corregir.

## Novedades — Conceptos del change `note-pomodoro-origin`

*(2026-10-28 — resumen breve para repasar; las decisiones de alcance ya cerradas en el
`design.md` del change — referencia vs. copia, `SetNull` al borrar la sesión, resolver el
origen en el backend al leer, solo `NotesPhase` manda el id — no se repiten acá. Lo que
sigue es lo que se decidió DURANTE el apply, no de antemano.)*

- **`GetByIdAsync` del servicio pasó de la consulta genérica a `GetWithDetailsAsync`.**
  - *Qué:* `NoteService.GetByIdAsync` (el GET de una nota individual) usaba el `GetByIdAsync`
    genérico del repositorio (sin `Include`). Para que ese mismo endpoint pudiera traer
    `PomodoroSession`+`Topic` se cambió a `GetWithDetailsAsync`, el método que ya usaban las
    listas por tema/materia.
  - *Alternativa descartada:* un `Include` nuevo, mínimo, solo para `PomodoroSession`, dejando
    el resto de la consulta como estaba.
  - *Por qué:* `GetWithDetailsAsync` ya existía con TODOS los `Include` que el DTO necesita
    (tags, enlaces, tema→materia, tarjetas, videos); crear una segunda variante solo para este
    endpoint habría sido una tercera copia de la misma lista de `Include` a mantener sincronizada.
  - **Efecto colateral a vigilar:** el GET de una nota individual ahora trae también tags,
    enlaces, conteo de tarjetas y videos que antes NO viajaban en esa respuesta puntual (sí
    viajaban en las listas). No rompe nada porque el DTO siempre tuvo esos campos — antes
    llegaban vacíos por falta de `Include`, nunca se confió en que vinieran vacíos a propósito.
    Si algún consumidor futuro de este endpoint asumiera "estos campos siempre vienen vacíos
    aquí", ese supuesto ya no es válido.
- **`CreateNoteDto.PomodoroSessionId` al final, con default `null`.**
  - *Qué:* el nuevo parámetro del record se agregó en la última posición, con `= null`.
  - *Por qué:* `CreateNoteDto` es un record posicional; cualquier código que ya lo construyera
    por posición (sin nombrar los parámetros) sigue compilando sin tocarlo. Mismo criterio que
    ya se usó para agregar campos a otros DTOs del proyecto.
- **Id de sesión inválido se resuelve en dos capas distintas, cada una con su motivo.**
  - Un id con **formato** inválido (no es un GUID) nunca llega al servicio: el model binder de
    ASP.NET Core lo rechaza con 400 automáticamente (`CreateNoteDto.PomodoroSessionId` es
    `Guid?`), cubierto por un test de la pasada `tester`.
  - Un id **bien formado pero de una sesión que no existe** sí llega al servicio, y ahí la
    regla es explícita (`ExistsAsync` + operador ternario en `NoteService.CreateAsync`): cae a
    `null` en vez de fallar la creación — ya estaba decidido en `design.md`, pero vale remarcar
    que son dos fallas distintas (formato vs. existencia) resueltas en dos capas distintas, no
    una sola validación genérica.
- **Pasada `tester` sin bugs reales.** A diferencia de `confirmacion-feedback-y-pausa-pomodoro`
  (que sí encontró uno), aquí los 5 tests de refuerzo (edición no cambia el origen, formato de
  id inválido → 400, borrado de sesión → `SetNull`, importación de curso sin origen, alta manual
  sin mandar el campo) confirmaron comportamiento YA correcto del `coder`; ninguno obligó a
  tocar producción.

- **Resumen para repasar:** (1) antes de agregar un `Include` nuevo, revisar si ya existe un
  método de repositorio con el que se necesita (evita triplicar la misma lista); (2) un campo
  nuevo en un record posicional va al final con default, para no romper a quien ya lo construye
  por posición; (3) "formato inválido" y "no existe" son dos fallas distintas que pueden (y a
  veces conviene que) se resuelvan en capas distintas (binder vs. servicio); (4) una pasada
  `tester` que no encuentra bugs también es información: confirma que el ciclo rojo→verde del
  `coder` fue sólido.

**Pasada del tutor:** el principio de alcance (proposal.md, "Fuera de alcance explícito:
minutos o estadísticas de tiempo por nota") se respeta de punta a punta. El DTO
(`NoteDto.PomodoroStartedAt`/`PomodoroTopicName`) solo expone fecha y nombre de tema; no hay
`ActualNotesSec`/`ActualFocusSec` de la sesión en ningún punto de la cadena de lectura. Los
textos de UI ("Creada en un pomodoro del {fecha} ({tema})" / "Creada sin pomodoro") son
descriptivos y neutros — ninguno dice "en N minutos" ni compara con otras notas, así que no
sugieren medición de desempeño. El test `AssertSinCamposDeDuracion` (backend) y el regex
`SIN_MINUTOS` con límites de palabra `\b` (frontend, para no confundir "Eliminar" con "min")
son guardas automáticas de esto mismo, no solo intención en la spec. Los comentarios QUÉ/POR
QUÉ en `Note.cs`, `NoteDto.cs`, `ChunkerDbContext.cs` y `pomodoroOrigin()` (NoteDetail.tsx)
explican la decisión (referencia no copia, `SetNull`, por qué nunca minutos) sin obligar a ir
al `design.md`. Los nombres de test, en ambos lenguajes, describen el escenario en términos de
comportamiento esperado. Sin hallazgos críticos; sin cambios de código en esta pasada.

## Novedades — Conceptos del change `flujos-diarios-completos`

*(2026-11-06 — resumen para repasar. Las decisiones de `design.md` (D1–D20) se nombran con ese rótulo, NO con
`D-68…`: esa numeración ya está ocupada por las decisiones de la Fase 9 y siguientes, y llega a más de 100.
Lo que sigue es el porqué de cada una, y lo que apareció DURANTE el apply.)*

- **D1 · Deshacer sin esquema.** El cliente guarda la agenda previa que devuelve la calificación y la manda de vuelta al deshacer; el servidor borra el `ReviewLog` y la restaura. *Por qué:* marcar el log como "revertido" habría exigido una columna y un filtro en cada consulta que lee el historial. El costo es que el servidor confía en un snapshot del cliente: se limita a la última calificación de esa tarjeta y a 60 s (app local, un solo usuario).
- **D2 · Una sola noción de falla y de acierto.** Falla = "fallé" de ronda u "Otra vez" del repaso, posterior a la última edición; acierto = "fue bien" de ronda o dificil/bien/facil del repaso. *Por qué:* antes el panel de reportadas, el contador de tres fallas y el mapa de tarjetas podían contar cosas distintas. La comparación del grado usa `Sm2Scheduler.Serialize` (camelCase), nunca literales inventados.
- **D3 · Orígenes por fila.** Una tarjeta aparece UNA vez con todos sus orígenes (`Round`, `ReviewFlag`, `Fails`) en ese orden. *Por qué:* decirle al usuario por qué una tarjeta está en el panel es lo que permite decidir qué arreglar.
- **D4 · El nivel es una función pura.** `CardLevelCalculator.Compute(input, nowUtc, zona)` aplica reglas en orden (primero que aplique). *Por qué:* sin base de datos ni reloj propio se prueba con una zona fija. Los niveles describen lo que PASÓ, no prometen lo que recordarás: el verde exige aciertos espaciados en días distintos y se pierde al fallar, editar o vencer.
- **D5 · Estado por tema en lote.** Los aciertos y fallas se traen por lote (sin N+1) y el DTO nunca incluye la respuesta. *Por qué:* elegir qué practicar no es repasar; ver la respuesta ahí sería relectura pasiva.
- **D6 · Una sola acción principal.** `resolveNextAction` (pura) decide: pendiente → repasar (tope de 20, `?limit=20`) → estudiar el tema del plan → continuar → elegir. El botón se pinta solo cuando todo lo que decide ya cargó. *Por qué:* menos decisiones al empezar.
- **D7 · `FinalScreen` común.** Título, resumen, UNA principal, secundarias y "Volver al tablero" siempre al final. La pantalla final del repaso vive en su propio componente a propósito: `useNextAction` se consulta al montarse, justo al terminar la cola, así no queda desfasada.
- **D7 + decisión 6 (hallazgo del apply).** La spec seguía describiendo "calificar en repaso" en la ronda, pero el código lo había retirado a propósito (calificar con memoria fresca infla los intervalos, LHTL ficha 6). Se corrigió la spec (REMOVED + requisito nuevo), no el código. *Lección:* una spec MODIFIED copia lo que había; si el código ya cambió, la spec miente.
- **D8 · Paso 0.** Al abrir el tablero, un ciclo guardado en el descanso cuyo descanso ya venció se completa solo (`completeCycle`, compartido con `StudyPage`) y se avisa. Un 409 se traga: ya estaba cerrado.
- **D9 · "Atrás" = pausa.** Entrada centinela en el historial solo durante el foco; los botones propios no tocan el historial. La centinela que quede es inocua.
- **D10 · `returnTo` solo rutas internas.** `safeReturnPath` valida la forma (empieza con una sola `/`, sin barra invertida, sin caracteres de control) y el origen resuelto. *Por qué:* `returnTo` viene de la URL; navegar a ciegas sería una redirección abierta. El enlace a "crear tarjetas" ya no limpia el ciclo guardado para poder volver a la pantalla final.
- **D11/D12 · Prompt de tutor y guía tras copiar.** El prompt pide a la IA explicar y verificar, nunca escribir las respuestas ni la pregunta nueva con respuesta. La guía (`CopyForAiGuide` = hook + cuerpo) muestra los 4 pasos y el área de pegado en la MISMA pantalla.
- **D13/D14 · Retirar Intercalar y agrupar "Más".** `/intercalar` redirige a `/practicar` (que ya mezcla 2–3 temas); el endpoint `study/interleaved` se mantiene.
- **D15 · Pestaña sin tiempo.** "Foco · Chunker" / "En pausa · Chunker" con ícono propio; sin números ni parpadeo. *Por qué:* un contador en la pestaña invita a mirarla.
- **D16 · Recordatorios con destino.** El destino se resuelve (plan de hoy) antes de avisar; la notificación y el banner llevan al mismo lugar.
- **D17 · Registro con "interrumpido".** `Status` viaja con el valor persistido; la UI marca solo `Incompleto`.
- **D20 · Pausa fantasma (N1).** Al resolver un pendiente se borra el estado guardado de ESA sesión (si es de otra, no). Se detectó midiendo la línea base.

**Lo que apareció durante el apply**
- **El servidor exige respuesta no vacía** (`SaveAnswerValidator`): "No me acuerdo" guarda el marcador `(no me acuerdo)` cuando el campo está vacío, en UN solo guardado (no revelar + marcar en dos llamadas).
- **El guardián de vocabulario del proyecto** (`tone.test.ts`) prohíbe "vencid-" en texto visible. El literal de `design.md` para "Toca repasar" lo contenía; se reformuló ("Aprobada y le toca repasar hoy…") y se actualizó el design.
- **Otro guardián de CSS** (`tokenContrast.test.ts`): ninguna regla que toque `.app-nav` fuera de `.app-nav-menu` puede usar la escalera de superficies/texto; los encabezados del menú "Más" cuelgan de `.app-nav-menu`.
- **Una spec MODIFIED no puede soltar escenarios:** para retirar un requisito entero se usa REMOVED con razón y migración, más un requisito nuevo en ADDED (el validador lo exige).
- **Trampa de verificación:** `dotnet run --launch-profile test` sirve la web desde `bin/Debug/net10.0/wwwroot` (hay que copiar `wwwroot` tras `build-web.ps1`) y el navegador conservó el HTML viejo por URL. Una "falla" del fix de N1 en vivo era solo el bundle cacheado: el handler en pantalla era `()=>d(null)`, el anterior al fix.
- **Hallazgo previo al change:** `cardsService.create/update` mandaban `pregunta/respuesta/metafora` y el backend esperaba `question/answer/metaphor` (400 al crear o editar tarjetas desde la UI). Corregido y commiteado aparte.
