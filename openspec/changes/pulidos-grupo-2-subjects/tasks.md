# Tasks

> Pulido puro (`skip_specs`): no hay escenarios nuevos, así que no hay test rojo
> previo por comportamiento. Los tests EXISTENTES de los componentes son la red
> del refactor cosmético: deben quedar VERDES tras los renombres. Verificación en
> navegador: ÚNICA al final (grupo 4).

## 1. Espaciado del chip "N sin cerrar"

- [ ] 1.1 En `frontend/src/index.css`, separar el chip `chip-quieto` del texto
  del tema en el modal informativo: agregar un margen a la izquierda al chip en
  el contexto de `.peek-temas` (o ajustar `.chip-quieto`), de modo que no quede
  pegado a "· N bloques". Revisar que no afecte otros usos de `.chip-quieto`.

## 2. Espaciado de los botones de accesos

- [ ] 2.1 En `frontend/src/index.css`, crear la regla `.materia-accesos`
  (hoy inexistente) con separación: `display: flex` + `gap` entre controles y un
  margen entre secciones, para que "Importar notas y tarjetas"
  (`ImportIntoSubject.tsx`) y "Eliminar" (`SubjectPage.tsx`) dejen de quedar
  apretados. Verificar las varias instancias de `.materia-accesos` en
  `SubjectPage.tsx` (incluida `materia-videos` y `importar-en-materia`) para no
  romper su layout.

## 3. Deuda cosmética: renombres acotados a los archivos tocados

- [ ] 3.1 Renombrar a inglés los identificadores locales en español SOLO en
  `SubjectPeekModal.tsx`, `SubjectPage.tsx` e `ImportIntoSubject.tsx` (variables,
  funciones, props internas). Respetar `GLOSARIO.md` (mapeo de términos de
  dominio) y NO tocar: UI visible en español, valores congelados (JSON del
  puente, rutas como `/subjects/{id}/bitacora`, frontmatter, literales de
  exportación), ni identificadores de otros módulos. No desparramar el renombre.
- [ ] 3.2 Actualizar los tests correspondientes
  (`SubjectPeekModal.test.tsx`, `SubjectPeekModal.edge.test.tsx`,
  `SubjectPage.test.tsx`, `SubjectPage.cierre.test.tsx`) para que sigan VERDES
  con los nuevos nombres. Correr la suite del frontend y confirmar que pasa.

## 4. Verificación en navegador (cierre guiado) — ÚNICA al final

- [ ] 4.1 Levantar la app contra la base de prueba aislada, completar un pomodoro
  de estudio real y confirmar que aparece el cierre guiado
  ("✍️ Crear las tarjetas de esta nota"). De paso, revisar visualmente en esa
  misma sesión que los espaciados de los grupos 1 y 2 quedaron bien (chip
  separado, botones con aire). Limpiar los datos de prueba al cerrar.
