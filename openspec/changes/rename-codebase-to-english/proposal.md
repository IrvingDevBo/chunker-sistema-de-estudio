# Proposal

## Why

El código es hoy una mezcla de español e inglés: entidades en inglés con
propiedades en español (`Card.Pregunta`), servicios enteros en español
(`CalculadoraDescanso`, `DominioDetector`), entidades en español (`Pendiente`,
`RondaPractica`) y un frontend con el mismo mestizaje. Esa inconsistencia
obliga a recordar en qué idioma está cada identificador, ensucia el
autocompletado y hace más lento leer el propio código. Unificar todo el
**código** a inglés — dejando la **UI visible en español** — quita esa fricción
sin tocar la experiencia de Irving ni el comportamiento del sistema.

## What Changes

Es **SOLO un rename** (refactor puro): no cambia comportamiento, no agrega ni
quita features, y **no arregla** los hallazgos de `HALLAZGOS.md` (asimetría de
tags, `Sanear` con tildes, etc.) — esos van aparte.

- Entidades, enums (tipo + miembros), propiedades, servicios, interfaces,
  repositorios, controllers y DTOs del backend pasan a inglés.
- Feature folders, servicios, tipos y componentes del frontend pasan a inglés.
- Los **archivos de código** (`.cs`, `.ts`, `.tsx`) se renombran siguiendo a su
  clase/componente (`RepasoPage.tsx` → `ReviewPage.tsx`).
- Los archivos de documentación `.md` **no** se renombran, pero su **contenido**
  se actualiza: la prosa sigue en español; solo los identificadores citados
  cambian al nombre nuevo.
- Se agrega `GLOSARIO.md` en la raíz: tabla español ↔ inglés de los términos de
  dominio renombrados (el "idioma" del proyecto), generado por el tutor.

**Fronteras CONGELADAS** (se renombra el identificador C#/TS que las rodea, pero
NO el string/valor que cruza una frontera externa):

- Contrato del puente: nombres de propiedad de las DTOs en `DTOs/Puente/` y los
  valores string de `NombresContrato` (`repaso`, `temaDificil`, `aTiempo`,
  `vencido`, `derivado`, `respaldo`...). La ruta HTTP del puente también.
- Frontmatter de Obsidian (`id, titulo, materia, tema, tags, fecha, tecnica`,
  valor `recuerdo-activo`) y los literales markdown del export.
- Valores de enum que viven en el wire/BD (`otraVez/dificil/bien/facil`,
  `Estudio/Trabajo`, `Temporizador/Cronometro`, `RepasoNocturno/SesionDiaria`,
  `PorTema/Intercalada/Turbo`, `Saque/Falle`): los miembros del enum C# se
  renombran, pero la conversión a string sigue emitiendo estos textos.
- Nombres físicos de tabla/columna de la BD (preservados vía Fluent API).
- Rutas de React (`/repaso`, `/estudiar`...): son UI visible, se quedan.

## Capabilities

### New Capabilities
<!-- Ninguna: es un refactor puro, no introduce comportamiento. -->

### Modified Capabilities
<!-- Ninguna: no cambia comportamiento observable. El cambio declara
     skip_specs: true en su .openspec.yaml. -->

## Impact

- **Backend** (`backend/Chunker.*`): Domain (entidades, enums), Application
  (servicios, interfaces, DTOs, funciones puras), Infrastructure (DbContext,
  repositorios, Google), Api (controllers). Mapeo físico de BD preservado con
  `.ToTable()`/`.HasColumnName()` en `ChunkerDbContext` — **cero migración**.
- **Frontend** (`frontend/src`): feature folders, servicios, tipos, hooks y
  componentes.
- **Tests** (`backend/Chunker.Tests`): las 11 pruebas de caracterización se
  renombran (clases y archivos); las aserciones NO cambian y deben seguir en
  **verde** tras cada capa. Un test rojo = el rename rompió algo → parar.
- **Docs** (`.md` en la raíz): contenido actualizado con los nombres nuevos.
  Nuevo `GLOSARIO.md`.
- **Sin impacto externo**: el contrato del puente, el formato Obsidian y el
  esquema físico de la BD quedan idénticos. No cambia nada para el
  planificador, para Obsidian ni para la base de datos existente.
