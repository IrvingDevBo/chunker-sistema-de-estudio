# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante para el enfoque:

- **EF mapea por convención**, sin un solo `[Table]`/`[Column]` ni
  `.ToTable()`/`.HasColumnName()`: el nombre de tabla sale del nombre de la
  propiedad `DbSet<T>` (`PlanDiarios`, `Recordatorios`...) y el de columna del
  nombre de propiedad C# (`Nombre`, `Texto`, `Fecha`...). Renombrar a inglés
  cambiaría los nombres físicos salvo que se fijen explícitamente.
- `Program.cs` usa `AddControllers()` sin opciones → `System.Text.Json` web
  defaults → **camelCase**. El nombre de propiedad de cada DTO de la API *es*
  la clave JSON que consume el frontend (`pregunta`, `easeFactor`,
  `proximoRepaso`...). Backend-DTO y frontend son un único contrato interno.
- `ChunkerDbContext` documenta que el esquema se configura en Fluent API "para
  mantener el Domain libre de dependencias de EF (Clean Architecture)".
- Hay 11 pruebas de caracterización sobre funciones puras; son la red de
  seguridad del refactor.

## Goals / Non-Goals

**Goals:**
- Código 100% inglés (identificadores, nombres de archivo), UI visible en
  español.
- **Cero cambio de comportamiento** y **cero migración de BD**, con prueba
  objetiva de ambos.
- Que cada capa (A–E) deje el sistema compilando y con los 11 tests en verde.

**Non-Goals:**
- Arreglar los hallazgos de `HALLAZGOS.md` (van aparte).
- Cambiar los contratos externos (puente, Obsidian) ni el esquema físico de BD.
- Traducir la UI visible ni las rutas de React.
- Renombrar los archivos `.md` de documentación (solo su contenido se actualiza).

## Decisions

### D1 — Fijar nombres físicos de BD con Fluent API, no con atributos
`.ToTable("PlanDiarios")` / `.HasColumnName("Nombre")` en `ChunkerDbContext`.
**Por qué, no atributos:** respeta la decisión ya documentada de mantener el
Domain libre de concerns de persistencia; centraliza el mapeo en un archivo.
*Alternativa descartada:* `[Table]`/`[Column]` en cada entidad — ~60+ atributos
que ensucian el Domain y contradicen la convención del proyecto.
**Nota clave:** el nombre de tabla por convención sale del nombre de la
propiedad `DbSet`, no del tipo. Al renombrar tipo **y** propiedad `DbSet` a
inglés, hay que anclar la tabla con `.ToTable()`. Las N:N (`NoteTags`,
`NoteVideoReferences`) ya están ancladas por string en `UsingEntity("...")` y
se dejan igual.

### D2 — Frontera API ↔ frontend: renombrar ambos lados juntos (slice vertical)
Cada feature se renombra de punta a punta (entidad→DTO→servicio→controller→
frontend) en su propio commit. El wire JSON queda 100% inglés.
**Por qué, no `[JsonPropertyName]`:** el objetivo es unificar TODO el código; es
un contrato interno (ambos lados son nuestros), así que no hay razón para
congelarlo. *Alternativa descartada:* congelar el wire con `[JsonPropertyName]`
y renombrar el frontend aparte — dejaría atributos de compatibilidad por todos
lados sin beneficio.

### D3 — `[JsonPropertyName]` SOLO en fronteras externas congeladas
Las DTOs de `DTOs/Puente/` serializan al JSON que consume el planificador, que
NO podemos cambiar. Sus clases/namespace pueden ir a inglés, pero cada
propiedad renombrada lleva `[JsonPropertyName("<camelCase actual>")]` para
preservar la clave. Igual criterio para cualquier valor que cruce una frontera
congelada (ver `proposal.md`).

### D4 — Traducciones de dominio firmadas
Criterio: usar vocabulario de Anki/Pomodoro donde exista, no traducir literal.
Casos no obvios: `Pendiente→ActionItem`, `Bitacora→Journal` (evita choque con
"logging"), `Saque/Falle→Correct/Missed`, `ACadena→Serialize`,
`EstimadoSinConsumir→UnusedEstimate`, `Dominio→Mastery`. El mapa completo vive
en `tasks.md` y se cristaliza en `GLOSARIO.md` al cierre.

### D5 — Orden por capas A→E
A funciones puras+tests · B entidades+enums+Fluent pins · C interfaces+clases de
servicio/repo · D DTOs↔frontend (vertical por feature) · E docs+GLOSARIO.
**Por qué este orden:** A–C son backend-only y el wire queda estable mientras
las DTOs conserven sus props (B no toca el frontend porque los mapeos siguen
copiando a propiedades de DTO aún en español); D es el único paso acoplado y se
sub-rebana por feature para no romper la app entre commits.

## Risks / Trade-offs

- **[Un rename de columna se cuela y genera migración no vacía]** → Tras la capa
  B, `dotnet ef migrations add Verify` debe producir una migración **vacía**
  (sin `RenameColumn`/`DropColumn`). Si no lo es, el pin falló; se corrige y se
  descarta esa migración. Es la prueba objetiva de "cero migración".
- **[Un rename rompe comportamiento silenciosamente]** → Las 11 pruebas de
  caracterización deben seguir verdes tras **cada** capa. Un test rojo = parar y
  avisar a Irving (el rename rompió algo, no es "ajustar el test").
- **[La frontera congelada se renombra por accidente]** → Checklist explícito en
  `tasks.md` por cada frontera; verificación de que el JSON del puente y el
  frontmatter de Obsidian salen byte-idénticos (los exporters tienen tests).
- **[Entre commits del slice vertical D la app queda a medias]** → Cada feature
  es un commit completo de punta a punta; el criterio de "listo" de cada tarea D
  es build + tests verdes + la feature funcionando end-to-end.
- **[Deuda: el español queda en prosa de docs y en la UI]** → Es deliberado
  (Non-Goal). `GLOSARIO.md` deja el puente español↔inglés para quien lea ambos.

## Migration Plan

Sin migración de datos (ese es el punto). Despliegue por capas con commit por
tarea; rollback = revertir el commit de la capa (cada una es autocontenida y
deja el sistema verde). La verificación EF de la capa B es un chequeo local que
se descarta, no un artefacto que se commitea.
