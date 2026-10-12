# Design

## Context

Ver proposal.md — Why. Estado actual relevante: el backend son 4 proyectos
(`Domain`, `Application`, `Api`, `Infrastructure`), net10.0, reunidos en la
solución `Chunker.slnx` (raíz del repo) y **sin ningún proyecto ni dependencia
de test**. Las 11 funciones viven en `Chunker.Application/Services`. La mayoría
son `static` puras; `VelocidadRepasoService` y `EvidenciaService` parten en una
clase instanciada (consulta por `IPuenteRepository`) y un método `static` que
es la parte pura (`Calcular(IReadOnlyList<DateTime>)` y
`RangoUtcDelDiaLocal(DateOnly)`). `Sm2Scheduler.Aplicar` **muta** un
`ReviewSchedule` en vez de devolver uno nuevo. Casi todas reciben el
tiempo/datos por parámetro (sin `DateTime.Now` oculto), lo que las hace
deterministas — salvo la dependencia de zona horaria que se detalla abajo.

## Goals / Non-Goals

**Goals:**
- Capturar el comportamiento **de hoy** de las 6 funciones como tests que
  fallan si ese comportamiento cambia sin querer.
- Establecer la convención de testing del repo: proyecto único
  `Chunker.Tests`, xUnit, asserts nativos.
- Mantener cada función en su propio archivo de test → una tarea revisable
  por separado.

**Non-Goals:**
- No se corrige ni "mejora" ninguna función: si un comportamiento parece
  raro, se documenta con un comentario en el test, no se cambia el código.
- No se prueba la parte async de `VelocidadRepaso` ni `IPuenteRepository`
  (eso implicaría mock/BD, fuera de alcance).
- No se tocan controllers ni EF.
- No se crea solución nueva: se reutiliza `Chunker.slnx` existente.

## Decisions

- **xUnit + Assert nativo** (decidido con Irving). Es el default de facto en
  .NET moderno; cero librerías de aserción extra que licenciar o aprender.
  Alternativas descartadas: Shouldly/FluentAssertions (más legibles pero suman
  dependencia y, en el caso de FluentAssertions reciente, licencia), NUnit
  (válido, pero xUnit es el camino más convencional).

- **Un proyecto, un archivo de test por función.** `Chunker.Tests` con
  `Sm2SchedulerTests.cs`, `MarkdownParserTests.cs`, etc. (11 archivos). Así cada
  tarea del plan toca un solo archivo y Irving la revisa aislada. El csproj
  referencia `Chunker.Application` (que ya trae `Domain` transitivo).

- **El proyecto se agrega a `Chunker.slnx`** (no se crea solución nueva):
  `dotnet sln Chunker.slnx add backend/Chunker.Tests`. Así `dotnet build`/`test`
  a nivel solución lo incluyen y queda junto a los otros 4 proyectos. Es la
  única edición fuera de `openspec/` que toca archivos existentes.

- **Funciones dependientes de zona horaria → caracterización por invariantes.**
  `BitacoraMarkdownExporter.Generar` (`Fecha.ToLocalTime()`) y
  `EvidenciaService.RangoUtcDelDiaLocal` (`DateTimeKind.Local` +
  `ToUniversalTime()`) producen salida que varía con la TZ de la máquina, así
  que **no se asertan valores absolutos** (romperían en CI con otra TZ). En su
  lugar:
  - `RangoUtcDelDiaLocal`: se asertan invariantes — `DesdeUtc.Kind == Utc`,
    `DesdeUtc < HastaUtc`, span = `23:59:59.999`, y la igualdad frente a la
    misma conversión recalculada en el test (`DateTime.SpecifyKind(...,
    Local).ToUniversalTime()`). Opcional: un caso que fije `TimeZoneInfo` no es
    viable (usa la TZ del proceso), así que se documenta el acoplamiento en vez
    de ocultarlo.
  - `BitacoraMarkdownExporter`: se caracteriza la estructura (encabezados,
    conteo, viñetas condicionales de Trabajo/Estudio, saneo del nombre de
    archivo) y, para las fechas, se compara contra `e.Fecha.ToLocalTime()`
    calculado en el test, no contra un literal.
  Si en la revisión se decide que caracterizar algo dependiente de TZ no vale
  la pena, estas dos salen sin afectar a las otras 9.

- **`Environment.NewLine`.** `RondaMarkdownExporter`, `PromptEvaluacionRonda` y
  los demás exporters usan `AppendLine`/`Environment.NewLine`. Los tests
  **normalizan saltos de línea** (`Replace("\r\n","\n")`) antes de comparar, o
  asertan por `Contains`/líneas, para no atarse a `\r\n` vs `\n`.

- **Caracterización, no especificación.** Los valores esperados se obtienen
  de lo que el código produce HOY, no de lo que "debería". Donde un valor
  sorprenda (p. ej. `Dificil` con `Intervalo` inicial 0 → `Max(1, round(1*1.2))`
  = 1; o `Facil` que suma ease aunque sea 1.ª repetición), el test lleva un
  comentario `// caracteriza: ...` para que el lector sepa que es intencional.

- **`Sm2Scheduler.Aplicar` se prueba por mutación**: se construye un
  `ReviewSchedule` (vía `CrearInicial` o a mano), se llama `Aplicar(s, cal,
  ahora)` con un `ahora` fijo (p. ej. `new DateTime(2026,1,1,0,0,0,
  DateTimeKind.Utc)`), y se asertan los campos de `s` y `ProximoRepaso`
  relativo a `ahora`. Nunca `DateTime.UtcNow` en los tests.

- **Entradas derivadas del log se fabrican en memoria.** Para
  `IlusionDetector` → `List<string>` de calificaciones (más reciente
  primero). Para `VelocidadRepaso.Calcular` → `List<DateTime>` ascendente,
  construida sumando segundos a una fecha base. Es exactamente la proyección
  que `IPuenteRepository.GetFechasReviewLogAsync` devolvería, así que
  "pasamos el log por parámetro" se cumple sin BD ni mock. Opcional: un
  helper que, dado un `List<ReviewLog>`, proyecte a `List<DateTime>`
  ordenada, para que el test se lea como "parte de un log" — pero el sujeto
  bajo prueba sigue siendo la lista.

- **Floats con tolerancia donde aplique.** `EaseFactor` es `double`; las
  comparaciones usan `Assert.Equal(esperado, actual, precision)` con
  precisión de decimales, no igualdad exacta, para no romper por el último
  bit. Los intervalos son `int` (ya redondeados) → igualdad exacta.

## Risks / Trade-offs

- **[Caracterizar algo dependiente de TZ da falsa sensación de pureza]** → Se
  acota a invariantes/relaciones y se documenta el acoplamiento a la TZ del
  proceso en el propio test; si no convence, las 2 funciones salen sin tocar
  las otras 9.
- **[Caracterizar un bug lo "bendice"]** → Mitigación: comentario explícito
  `// caracteriza (no es necesariamente el ideal)` en los casos dudosos, para
  que un cambio intencional futuro se haga a conciencia y actualice el test.
- **[Paquetes de test net10.0]** → xUnit y `Microsoft.NET.Test.Sdk` soportan
  net10.0; si alguna versión no resolviera, se fija una versión compatible en
  la tarea de scaffolding (riesgo de entorno, no de diseño).
- **[La parte async de `VelocidadRepaso` queda sin red]** → Aceptado: es I/O
  sobre `IPuenteRepository`, fuera del alcance "solo lógica pura". El cálculo,
  que es donde está la sutileza, sí queda cubierto.
