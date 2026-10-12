# Tasks

## 1. Scaffolding del proyecto de tests

- [x] 1.1 Crear `backend/Chunker.Tests` (xUnit, net10.0) con `Microsoft.NET.Test.Sdk`, `xunit` y `xunit.runner.visualstudio`, y `ProjectReference` a `Chunker.Application`. Agregarlo a la solución existente: `dotnet sln Chunker.slnx add backend/Chunker.Tests`. Verificar: `Chunker.slnx` lista el proyecto y `dotnet test` compila y corre (0 tests, 0 errores).

## 2. Caracterización por función (una tarea por función, revisable por separado)

- [x] 2.1 `Sm2SchedulerTests.cs` — caracterizar `CrearInicial` (intervalo 0, ease 2.5, reps 0, próximo = ahora), los 4 ramos de `Aplicar` con un `ahora` UTC fijo (OtraVez: reps→0, intervalo→0, ease −0.20 piso 1.3, vuelve hoy; Dificil: intervalo `Max(1,round(Max(1,int)*1.2))`, ease −0.15; Bien: 1→1d, 2→6d, luego ×ease; Facil: 1→2d, 2→8d, luego ×ease×1.3, ease +0.15), el piso de ease 1.3 tras fallos repetidos, y `ACadena`/`Parsear` (incluido `Parsear` de texto inválido → null). Verificar: `dotnet test --filter FullyQualifiedName~Sm2Scheduler` en verde.

- [x] 2.2 `MarkdownParserTests.cs` — caracterizar frontmatter mínimo (id/titulo/tags, titulo con comillas escapadas, tags en minúscula), corte de cuerpo en la primera sección especial, extracción de `**Metáfora:**`, flashcards con y sin `^marker` (sin marker → `Marker` null = tarjeta nueva), secciones `## Conecta con` / `## Referencia de video` NO reimportadas, y fallback `tituloFm ?? tituloH1`. Verificar: `dotnet test --filter FullyQualifiedName~MarkdownParser` en verde.

- [x] 2.3 `NoteMarkdownExporterTests.cs` — caracterizar la estructura generada HOY por `Generar` (frontmatter completo, `# Título` + cuerpo, metáfora opcional, `## Conecta con` con wikilinks ordenados, `## Referencia de video`, y el bloque `#flashcards` que **ya emite** con respuesta aplanada a una línea y `^marker`), `NombreArchivo` (saneo de caracteres inválidos) y el escape de comillas YAML. Construir una `Note` en memoria con sus relaciones. Verificar: `dotnet test --filter FullyQualifiedName~NoteMarkdownExporter` en verde.

- [x] 2.4 `IlusionDetectorTests.cs` — caracterizar `EsIlusion` con la entrada fabricada en memoria (lista de calificaciones, más reciente primero): menos de 3 → false; 3+ todas "facil" → true; 3+ con al menos una no-"facil" entre las 3 primeras → false; que solo miran las primeras `Umbral`=3. Verificar: `dotnet test --filter FullyQualifiedName~IlusionDetector` en verde.

- [x] 2.5 `CalculadoraDescansoTests.cs` — caracterizar los 4 tramos de `DescansoMin` y sus bordes exactos (24→5, 25→8, 49→8, 50→10, 89→10, 90→15) y `DescansoMinDesdeSegundos` (floor a minutos: 1499s→24min→5; 1500s→25min→8; negativo → tratado como 0 → 5). Verificar: `dotnet test --filter FullyQualifiedName~CalculadoraDescanso` en verde.

- [x] 2.6 `VelocidadRepasoTests.cs` — caracterizar `Calcular` con `List<DateTime>` ascendente fabricada (proyección del ReviewLog, sin BD ni mock): filtro de huecos (`<2s` y `>300s` descartados; el primero de cada tanda cae por hueco largo), `< MinimoMuestras`(20) válidos → DTO respaldo (30, count, "respaldo"), y mediana con conteo par e impar → DTO "derivado". Comparar `double` con tolerancia donde aplique. Verificar: `dotnet test --filter FullyQualifiedName~VelocidadRepaso` en verde.

- [x] 2.7 `DominioDetectorTests.cs` — caracterizar `EsTemaDominado` (tema sin tarjetas → false; alguna tarjeta con <3 repasos → false; total 0 → false; tasa ≥0.90 → true y el `out tasa` calculado; justo por debajo → false) y `EstaAtascada` (listas de calificaciones en memoria, más reciente primero: <3 → false; últimos 3 todos "otraVez"/"dificil" → true; mezcla → false). Verificar: `dotnet test --filter FullyQualifiedName~DominioDetector` en verde.

- [x] 2.8 `RondaMarkdownExporterTests.cs` — caracterizar `Generar(ronda)` con `RondaDetalleDto` en memoria: cabecera (temas, modo, conteo), auto-marcado solo si hay `Resultado`, orden por `Orden`, numeración, marker en la cabecera, "(sin responder)" cuando `MiRespuesta` vacía, y las marcas ⚠️/📌 solo cuando existen; y `Generar(ronda, conPrompt:true)` antepone el prompt. Normalizar saltos de línea antes de comparar. Verificar: `dotnet test --filter FullyQualifiedName~RondaMarkdownExporter` en verde.

- [x] 2.9 `PromptEvaluacionRondaTests.cs` — caracterizar `Componer`: con temas → interpola la lista; con lista vacía → fallback `[escribe aquí los temas]`; presencia de las secciones fijas y del formato `pregunta --- respuesta ===`. Comparar por `Contains`/líneas normalizadas, no por el bloque entero. Verificar: `dotnet test --filter FullyQualifiedName~PromptEvaluacionRonda` en verde.

- [x] 2.10 `BitacoraMarkdownExporterTests.cs` — ⚠️ función dependiente de TZ: caracterizar ESTRUCTURA (encabezado, conteo, periodo y foco solo con entradas, viñetas de Objetivo/Logrado solo en Trabajo, nombre de archivo saneado con colapso de `--`) y para las fechas comparar contra `Fecha.ToLocalTime()` recalculado en el test, nunca contra literales. Normalizar saltos de línea. Verificar: `dotnet test --filter FullyQualifiedName~BitacoraMarkdownExporter` en verde en la TZ local de la máquina.

- [x] 2.11 `EvidenciaServiceRangoTests.cs` — ⚠️ función dependiente de TZ: caracterizar SOLO el método estático `RangoUtcDelDiaLocal` (la parte async con `IPuenteRepository` queda fuera) por invariantes: `DesdeUtc.Kind == Utc`, `DesdeUtc < HastaUtc`, span exacto `23:59:59.999`, e igualdad frente a la misma conversión recalculada en el test. No instanciar `EvidenciaService`. Verificar: `dotnet test --filter FullyQualifiedName~EvidenciaServiceRango` en verde.

## 3. Verificación integral

- [x] 3.1 Correr la suite completa (`dotnet test Chunker.slnx` o apuntando al proyecto) y confirmar que las 11 clases de test pasan juntas, sin dependencias de BD/HTTP ni de `DateTime.Now`. Las 2 clases dependientes de TZ pasan por invariantes (no por valores absolutos). Verificar: salida `Passed!` con el total esperado de tests.

## Workflow follow-up

- Pendiente separado (NO parte de este change): corregir el doc-comment desactualizado de `NoteMarkdownExporter` que dice que las flashcards son trabajo futuro, cuando el método ya las emite. Abrir como cambio aparte.
- Archivar el change una vez que Irving revise cada tarea y el tester/tutor cierren la fase.
