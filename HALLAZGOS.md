# 🔍 HALLAZGOS.md

Candidatos a deuda técnica encontrados al escribir la red de tests de
caracterización sobre la lógica pura (`openspec/changes/archive/2026-10-12-tests-caracterizacion-logica-pura/`).

**Nada de esto se corrigió.** Cada ítem es exactamente lo que el código
produce HOY, documentado en un comentario `// caracteriza:` del test
correspondiente. Esta lista es solo el índice para decidir, en una
inspección de deuda técnica aparte, cuáles vale la pena atender y cuáles
son comportamiento intencional que simplemente no estaba escrito en
ningún lado.

---

## Sm2Scheduler
*(`backend/Chunker.Tests/Sm2SchedulerTests.cs`)*

- **`Parse` es sensible a mayúsculas/minúsculas.** `"OTRAVEZ"` o `"otravez"` no matchean `"otraVez"` y devuelven `null` en vez de parsear. **Candidato a mejora:** si alguna fuente externa (import, API) pudiera mandar el texto con otro casing, esto fallaría en silencio en vez de calificar la tarjeta. Vale decidir si conviene normalizar (`ToLowerInvariant`) antes de comparar.

- **La calificación "Bien" no modifica el `EaseFactor`.** Solo `Dificil`, `Facil` y `OtraVez` lo mueven; `Bien` solo avanza el intervalo. **Candidato a mejora:** no es necesariamente un bug (SM-2 clásico tampoco lo toca en el acierto "normal"), pero no es intuitivo leyendo el PRD y merece quedar explícito en la documentación de producción, no solo en el test.

## MarkdownParser
*(`backend/Chunker.Tests/MarkdownParserTests.cs`)*

- **Un `id` corrupto en el frontmatter se ignora en silencio.** `id: no-es-un-guid` no lanza excepción ni deja rastro: la línea no matchea ningún `case` del switch y `Id` queda `null`, como si la nota nunca hubiera tenido id. **Candidato a mejora:** en un round-trip esto podría terminar creando una nota duplicada en vez de avisar que el `.md` traía un dato corrupto. — ✅ **RESUELTO** (change archivado `2026-10-13-import-reject-invalid-id`): `MarkdownParser` distingue ahora el id ausente del corrupto (flag `idInvalido`) y el import lo rechaza por archivo con el status `id-invalido`.

- **La línea `---` es un no-op en cualquier posición del cuerpo**, no solo "antes de `#flashcards`" como sugiere el formato documentado. Un `---` suelto en medio de texto normal (sin relación con flashcards) también desaparece silenciosamente del `Body`. **Candidato a mejora:** si alguna nota real usara `---` como separador visual dentro del texto (no como marcador de sección), el parser se lo comería sin avisar.

- **Escape de comillas en `titulo:` en dos pasos independientes** (`Trim('"')` seguido de `Replace("\\\"", "\"")`). Funciona para el caso típico, pero un título con una comilla simple sin cerrar en el borde (ej. `titulo: Dijo "hola`) se comportaría de forma no obvia. **Candidato a mejora:** no tiene test (fuera del alcance pedido), solo quedó anotado como caso límite a revisar si aparece en la práctica.

## NoteMarkdownExporter
*(`backend/Chunker.Tests/NoteMarkdownExporterTests.cs`)*

- **El doc-comment de la clase está desactualizado.** Dice que el bloque `#flashcards` lo "añadirá la Fase 3", pero el código ya lo emite hoy si la nota tiene tarjetas. **Candidato a mejora:** corregir el comentario (ya anotado como pendiente aparte, fuera de este change, por ser edición de comentario y no de comportamiento).

- **Asimetría entre exportar e importar:** al exportar, los tags se ordenan alfabéticamente pero **no se normalizan a minúscula**; al reimportar (`MarkdownParser`), sí se normalizan. **Candidato a mejora:** si alguien edita un tag con mayúsculas en Obsidian y reimporta, el tag cambia silenciosamente de forma. Convendría normalizar en ambos sentidos o documentar la asimetría como intencional.

- **`materia:`/`tema:` quedan vacíos en el YAML cuando `Topic` es `null`** (la línea sale como `materia: ` sin valor, no se omite ni lleva un placeholder). **Candidato a mejora:** podría generar YAML ambiguo o difícil de distinguir de "materia vacía a propósito" si alguna vez se reimporta ese campo.

- **`NombreArchivo` hace `.Trim()` sobre el string completo**, no carácter por carácter, después de sanear. **Candidato a mejora:** no afectó ningún caso probado (sin espacios en los bordes del título), pero vale revisar si algún título real empieza/termina con espacio.

## IllusionDetector
*(`backend/Chunker.Tests/IllusionDetectorTests.cs`)*

- Sin hallazgos. Comportamiento limpio y simple: solo mira el prefijo de 3 calificaciones, lo que viene después nunca influye (verificado explícitamente incluso con "otraVez" en la posición 4+).

## BreakCalculator
*(`backend/Chunker.Tests/BreakCalculatorTests.cs`)*

- Sin hallazgos nuevos. Los 4 tramos y sus bordes se comportan como se espera; el tratamiento de segundos negativos como 0 ya estaba documentado como intencional en el propio código de producción.

## ReviewSpeed
*(`backend/Chunker.Tests/ReviewSpeedTests.cs`)*

- **Hueco de cobertura (no un hallazgo de comportamiento, sino un vacío de test):** los casos de mediana con conteo par e impar se construyeron con datos que dan un resultado entero exacto, evitando a propósito el caso donde la mediana cae en `.5`. Ahí `Math.Round` usa redondeo bancario (`MidpointRounding.ToEven`), y el resultado dependería de si el entero vecino es par o impar. **Candidato a mejora:** agregar un caso de test que ejercite explícitamente ese borde, para que el comportamiento de redondeo quede caracterizado y no solo asumido.

## MasteryDetector
*(`backend/Chunker.Tests/MasteryDetectorTests.cs`)*

- **La rama `total == 0` de `IsTopicMastered` es código inalcanzable en la práctica.** Como `RepasosMinimos` (3) es mayor que 0, cualquier tarjeta con total 0 ya cae antes en el check "alguna tarjeta con menos de 3 repasos", así que el check de "suma total == 0" nunca se alcanza con una lista no vacía. **Candidato a mejora:** no cambia el resultado final (ambos caminos devuelven `false`), pero es una rama muerta que podría simplificarse o eliminarse para que el código refleje la lógica real.

## RoundMarkdownExporter
*(`backend/Chunker.Tests/RoundMarkdownExporterTests.cs`)*

- Sin hallazgos. El comportamiento es predecible y coincide con sus propios comentarios de fase (marcas condicionales, orden por `Orden`, numeración de salida).

## RoundEvaluationPrompt
*(`backend/Chunker.Tests/RoundEvaluationPromptTests.cs`)*

- **Detalle menor de formato:** el bloque generado termina en `"---\n"` (con salto de línea final por el uso de `AppendLine`), no en `"---"` pelado. **Candidato a mejora:** ninguno real — es solo un detalle a tener presente si algún día se compara el output contra un literal exacto en vez de por fragmentos.

## JournalMarkdownExporter — ⚠️ dependiente de zona horaria
*(`backend/Chunker.Tests/JournalMarkdownExporterTests.cs`)*

- **Depende de la TZ de la máquina que ejecuta el código** (usa `Date.ToLocalTime()`). No es un bug: es una limitación de diseño ya conocida, pero significa que el mismo dato produce un markdown distinto según dónde corra el proceso. **Candidato a mejora:** ninguna acción concreta salvo tenerlo presente si algún día el backend corriera en un servidor con otra TZ que la del usuario.

- **`Sanear()` conserva tildes y eñe** (usa `char.IsLetterOrDigit`, que en .NET es Unicode-aware) — `"Cálculo II: Límites!!"` sanea a `"cálculo-ii-límites"`, no a ASCII puro. **Candidato a mejora:** si ese nombre de archivo se usa en un sistema que no maneja bien Unicode en rutas, podría dar problemas; vale decidir si conviene forzar ASCII.

## EvidenceService (`RangoUtcDelDiaLocal`) — ⚠️ dependiente de zona horaria
*(`backend/Chunker.Tests/EvidenceServiceRangeTests.cs`)*

- **Depende de la TZ de la máquina** (usa `DateTimeKind.Local` + `ToUniversalTime()`), igual que `JournalMarkdownExporter`. Ya era una decisión de diseño conocida y documentada en el propio código de producción (usar la TZ del servidor, no fijar "America/La_Paz").

- **El rango cubre el día hasta `23:59:59.999`, no la medianoche exacta del día siguiente** — queda un milisegundo de "hueco" al final de cada día local al convertir a UTC. **Candidato a mejora:** ninguno real (es invariante a la TZ, ambos extremos sufren el mismo offset), pero vale tenerlo presente si algún día se necesita precisión de milisegundo en el borde del día.

---

**Total: 14 hallazgos** (9 de comportamiento/diseño a revisar, 2 dependencias de zona horaria ya conocidas y documentadas, 1 hueco de cobertura de test, 2 detalles menores sin acción concreta).
