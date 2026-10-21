# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante:

- El cuerpo de la nota se muestra en crudo en un solo lugar: `NoteDetail.tsx:204`
  (`<p className="nota-cuerpo nota-protagonista">{nota.body}</p>`). Es la vista de
  lectura/protagonista.
- Ya existe `shared/components/TextWithCode.tsx` (Fase 7.6): parte el texto por fences
  ` ``` `, renderiza bloques de código monoespaciados con etiqueta de lenguaje y
  `code` inline. Decisión histórica del proyecto (ligada a D-28): **sin librería de
  resaltado** y **nunca** `dangerouslySetInnerHTML` (el cuerpo lo escribe/pega el
  usuario; interpretarlo como HTML sería inyección). Ya se usa en tarjetas, repaso,
  rondas, metáforas y bitácora.
- El export al vault (`VaultSourceWriter.Generate`) ya emite `## Content` con
  `note.Body` verbatim (`VaultSourceWriter.cs:44`) y los tags en `cs:116`. El Second
  Brain confirmó que código/Mermaid y `::`/`#`/`^` dentro del contenido son inertes
  porque la nota no lleva el tag `#flashcards`.

## Goals / Non-Goals

**Goals:**
- Mostrar código y Mermaid del cuerpo con formato al leer, reutilizando lo que existe.
- Cerrar la guarda del tag `flashcards` en el export, sin cambiar el contrato.

**Non-Goals (nivel diseño):**
- Renderizar el diagrama Mermaid dentro de Chunker (sería otra decisión: dependencia
  `mermaid.js`).
- Markdown general (encabezados, negritas, listas), imágenes, o editor visual.

## Decisions

### D1 — Reusar `TextWithCode` en la vista de lectura del cuerpo

En `NoteDetail.tsx:204` se cambia el `<p>{nota.body}</p>` por
`<TextWithCode texto={nota.body} className="nota-cuerpo nota-protagonista" />`.

- **Por qué**: cero dependencias, consistente con cómo ya se ven las respuestas de
  tarjetas, y seguro (nodos de React, sin `innerHTML`).
- **Alternativa descartada**: `react-markdown`/`markdown-it`. Añade dependencia y carga
  de saneado (XSS) justo donde el texto es del usuario, y va contra la postura del
  proyecto de no meter librerías de render. No se justifica en una app personal.
- **Mermaid "piso" sale gratis**: el regex de fences de `TextWithCode` ya captura
  `mermaid` como lenguaje, así que un bloque ` ```mermaid ` se muestra como cuadro de
  código con su etiqueta, sin tocar el componente.

### D2 — La edición del cuerpo sigue en `textarea` plano

No se agrega toolbar ni WYSIWYG. Se escribe/pega markdown y código como hoy. Tipear la
estructura (incluido el código Mermaid) es parte de la recreación activa; un editor
visual invitaría al copy-paste pasivo.

### D3 — La guarda del tag `flashcards` va en el export, no en la creación de tags

Se filtra en `VaultSourceWriter.WriteFrontmatter` (donde se arma la línea `tags:`),
omitiendo cualquier tag cuyo nombre sea `flashcards` (comparación **insensible a
mayúsculas**, por seguridad ante `Flashcards`/`FLASHCARDS`).

- **Por qué en el export**: la restricción del contrato es sobre **lo que se deposita**
  en el vault; dentro de Chunker un tag `flashcards` es inofensivo. Filtrar en la
  frontera mantiene la regla donde importa y no restringe cómo el usuario etiqueta.
- **Alternativa descartada**: rechazar el tag al crearlo (`NoteValidators`). Restringe
  al usuario por un motivo que solo existe del lado del vault, y no cubriría notas ya
  etiquetadas.

## Risks / Trade-offs

- [El contenedor de `TextWithCode` es un `<div>`, no el `<p>` actual] → los estilos de
  `.nota-cuerpo`/`.nota-protagonista` deben seguir aplicando al contenedor; se pasa el
  `className` (ya soportado) y se ajusta el CSS si algún estilo asumía `<p>`
  (márgenes, saltos de línea). Se verifica en navegador en la verificación final.
- [El salto de línea del usuario en la prosa] → `TextWithCode` conserva saltos con
  `white-space: pre-wrap` en `.texto-plano`; confirmar que el cuerpo multilínea se ve
  igual que antes.
- [Omitir el tag `flashcards` cambia el `ExportHash`] → es el comportamiento deseado
  (el artefacto cambia de contenido); solo afectaría a una nota que hoy tenga ese tag,
  caso prácticamente inexistente.

## Migration Plan

Sin migración de datos. Cambios de código desplegables directamente; reversión =
revertir los commits (volver al `<p>` y quitar el filtro de tag).
