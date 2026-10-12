# Proposal

## Why

Las 6 funciones puras del corazón de Chunker (SM-2, parser/exporter del
round-trip, señal de ilusión, tabla de descanso, velocidad de repaso) no
tienen ni un test. Hoy su comportamiento vive solo en el código y en los
doc-comments; cualquier refactor (p. ej. la migración futura a FSRS, o tocar
el formato del `.md`) puede cambiarlo sin que nada avise. Una red de tests de
**caracterización** fija el comportamiento de HOY como contrato ejecutable:
no juzga si es el ideal, lo deja grabado para que un cambio accidental falle
en rojo antes de llegar a producción.

## What Changes

- Se crea el **primer proyecto de tests** del repo:
  `backend/Chunker.Tests` (xUnit, net10.0, con `Microsoft.NET.Test.Sdk`),
  referenciando `Chunker.Application` (que ya arrastra `Chunker.Domain`), y se
  **agrega a la solución existente** `Chunker.slnx` para que forme parte del
  build (`dotnet sln Chunker.slnx add backend/Chunker.Tests`).
- Una batería de tests de caracterización, **una tarea por función**, revisada
  de a una. Funciones plenamente puras (entradas en memoria, sin TZ):
  1. `Sm2Scheduler` — `CrearInicial`, los 4 ramos de `Aplicar` (incluido el
     piso de ease 1.3 y los saltos 1/6 y 2/8), `ACadena`/`Parsear`.
  2. `MarkdownParser` — frontmatter mínimo, corte de cuerpo, extracción de
     metáfora, flashcards con/ sin `^marker`, secciones no reimportadas.
  3. `NoteMarkdownExporter` — estructura generada, orden de secciones,
     aplanado de respuesta, `NombreArchivo`, escape YAML. **Se captura el
     comportamiento actual tal cual** (incluido que ya emite `#flashcards`).
  4. `IlusionDetector` — umbral 3, "todas fáciles", listas cortas, mezcla.
  5. `CalculadoraDescanso` — los 4 tramos y sus bordes (24/25, 49/50, 89/90),
     y la variante por segundos (floor, no-negativo).
  6. `VelocidadRepaso.Calcular` — filtros de hueco (mín 2 s, máx 300 s),
     respaldo por pocas muestras, mediana par/impar. **Entrada fabricada como
     `List<DateTime>`** (la proyección del `ReviewLog`), sin BD ni mock.
  7. `DominioDetector` — `EsTemaDominado` (≥3 repasos por tarjeta, tasa ≥90 %,
     la `tasa` de salida) y `EstaAtascada` (últimos 3 = fallo). Listas en
     memoria, hermana de `IlusionDetector`.
  8. `RondaMarkdownExporter.Generar` — estructura de la ronda, numeración por
     `Orden`, markers, "(sin responder)", marcas de problema/observación, y la
     variante `conPrompt` que antepone `PromptEvaluacionRonda`. DTOs en memoria.
  9. `PromptEvaluacionRonda.Componer` — texto fijo + temas interpolados y el
     fallback `[escribe aquí los temas]` cuando la lista viene vacía.
- Dos funciones **puras salvo por la zona horaria de la máquina** (ver más
  abajo); se caracterizan por **invariantes/relaciones**, no por valores
  absolutos, para que el test sea estable en cualquier TZ:
  10. `BitacoraMarkdownExporter.Generar` — usa `Fecha.ToLocalTime()`.
  11. `EvidenciaService.RangoUtcDelDiaLocal` — **solo el método estático puro**;
      la parte async con `IPuenteRepository` queda fuera.
- `IlusionDetector`, `DominioDetector` y `VelocidadRepaso` se prueban pasándoles
  **sus entradas puras fabricadas en memoria** (listas de calificaciones /
  totales / fechas), que es lo que un `ReviewLog` produciría. No se instancia
  la parte async ni `IPuenteRepository`.

Hallazgo de pureza (decisión para la revisión, no forzar el test):
- `BitacoraMarkdownExporter` y `EvidenciaService.RangoUtcDelDiaLocal` **no son
  puras entre máquinas**: dependen de la TZ del servidor (`ToLocalTime()` /
  `DateTimeKind.Local` + `ToUniversalTime()`). Son deterministas dadas
  (entrada, TZ). Se incluyen caracterizando invariantes; si Irving prefiere
  dejarlas fuera del contrato ejecutable, se quitan sin afectar al resto.

Fuera de alcance (anotado para tratar aparte, NO en este change):
- El doc-comment desactualizado de `NoteMarkdownExporter` (dice que las
  flashcards son trabajo futuro cuando ya las emite). Es corrección de
  comentario, otro tema.

## Capabilities

### New Capabilities
(ninguna)

### Modified Capabilities
(ninguna)

Este change no altera ningún comportamiento del sistema: solo lo documenta con
tests. Por eso declara `skip_specs: true` en `.openspec.yaml` en vez de
inventar requisitos. Las funciones bajo prueba ya existen y no se tocan.

## Impact

- **Nuevo**: proyecto `backend/Chunker.Tests` y sus paquetes de test
  (xUnit, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`). Primera
  dependencia de testing del repo. Se añade a `Chunker.slnx`.
- **Sin cambios de producción**: no se modifica código bajo
  `Chunker.Domain`, `Chunker.Application`, `Chunker.Api` ni
  `Chunker.Infrastructure`. Solo se edita `Chunker.slnx` para incluir el
  proyecto de tests.
- **Sin BD ni HTTP**: controllers y EF quedan explícitamente fuera. De las 11
  funciones, solo se prueban las partes puras: la parte async de
  `VelocidadRepaso` y de `EvidenciaService` no se tocan.
- 9 funciones son estáticas puras; 2 (`BitacoraMarkdownExporter`,
  `EvidenciaService.RangoUtcDelDiaLocal`) dependen de la TZ de la máquina y se
  caracterizan por invariantes para no depender de dónde corra el test.
