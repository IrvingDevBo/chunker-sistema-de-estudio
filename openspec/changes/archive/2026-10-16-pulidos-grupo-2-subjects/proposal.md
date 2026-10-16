# Proposal

## Why

Tras `ui-hub-jerarquia-y-cierre-guiado` quedaron pulidos visuales chicos en las
pantallas de materia/proyecto: un chip pegado al texto y botones apretados sin
separación. Son asperezas de espaciado que ensucian pantallas que ya están en
uso. Se agrupan en un solo change de pulido (Grupo 2 del backlog) en vez de ir
uno por uno.

## What Changes

- **Espaciado del chip "N sin cerrar"**: hoy el chip (`chip-quieto`) va pegado al
  nombre del tema en el modal informativo, separado solo por un espacio literal.
  Se le da un margen a la izquierda en el contexto de la lista de temas.
- **Espaciado de los botones de accesos**: la clase `.materia-accesos` no tiene
  ninguna regla CSS, así que "Importar notas y tarjetas" y "Eliminar" quedan
  apretados. Se crea la regla con separación (gap entre controles y margen entre
  secciones).
- **Deuda cosmética acotada**: renombrar a inglés los identificadores locales en
  español **solo en los archivos que ya tocamos** (de forma oportunista, sin
  desparramar a otros módulos), respetando `GLOSARIO.md` y sin tocar valores
  congelados (JSON del puente, rutas, frontmatter, literales de exportación).
- **Verificación pendiente**: confirmar en navegador el cierre guiado de estudio
  ("✍️ Crear las tarjetas de esta nota" al terminar un pomodoro), que hoy solo
  tiene cobertura por tests.

No hay cambios de comportamiento observable: solo espaciado visual, renombres
internos y una verificación. Por eso el change declara `skip_specs: true`.

## Capabilities

### New Capabilities

(ninguna — `skip_specs: true`)

### Modified Capabilities

(ninguna — `skip_specs: true`; sin cambios de comportamiento a nivel spec)

## Impact

- **CSS**: `frontend/src/index.css` (`.chip-quieto`/`.peek-temas` y nueva regla
  `.materia-accesos`).
- **Refactor cosmético acotado**: `SubjectPeekModal.tsx`, `SubjectPage.tsx`,
  `ImportIntoSubject.tsx` y sus tests (renombres de identificadores en español
  presentes en esos archivos).
- **Verificación manual**: flujo de pomodoro real contra la base de prueba
  aislada (cierre guiado), ÚNICA verificación en navegador al final.
- **Sin impacto**: backend, API, specs, contrato del puente, modo oscuro/claro
  (la paleta no se toca).
