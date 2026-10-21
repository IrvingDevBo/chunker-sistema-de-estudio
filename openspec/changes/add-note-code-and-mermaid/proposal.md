# Proposal

## Why

Al estudiar temas técnicos, las notas necesitan **código** (fragmentos que el usuario
recrea de memoria) y, a veces, un **diagrama de flujo** para entender la estructura de
una idea. Hoy el cuerpo de la nota se muestra en crudo: un bloque ` ``` ` aparece con
los backticks visibles, ilegible. Además, hacer un diagrama obliga a reconstruir la
idea con tus propias manos (generación activa), justo lo que el método busca —a
diferencia de pegar una captura de pantalla, que es recepción pasiva y produce ilusión
de aprendizaje.

## What Changes

- El cuerpo de la nota, **al leerlo**, muestra los bloques de código ` ```lang ` con
  formato (cuadro monoespaciado, etiqueta de lenguaje) en lugar del texto crudo, y el
  `code` inline entre backticks. Se reutiliza el componente `TextWithCode` que ya
  formatea así las respuestas de tarjetas, rondas y metáforas.
- Un bloque ` ```mermaid ` se trata como un bloque de código más: se guarda y se
  muestra su **código fuente** (el usuario lo dibuja en mermaid.live, pega el código,
  y lo copia cuando estudia). NO se renderiza el diagrama dentro de Chunker en este
  cambio.
- La edición del cuerpo sigue siendo un `textarea` de texto plano (se escribe/pega el
  markdown y el código). No se agrega editor visual ni toolbar: tipear la estructura
  es parte del aprendizaje y evita invitar al copy-paste pasivo.
- El código y el Mermaid **ya viajan al vault verbatim** (`VaultSourceWriter` emite
  `## Content` con el cuerpo tal cual): no requiere cambio de exportación ni del
  contrato. El Second Brain lo confirmó.
- Se cierra un hueco del contrato: el exportador al vault NUNCA emite un tag llamado
  literalmente `flashcards` (es el único tag que dispararía el motor de repaso del
  vault). Los tags temáticos (`python`, `recursion`) no se tocan.

Fuera de alcance (posibles cambios posteriores, decisiones aparte):
- Renderizar el diagrama Mermaid **dentro** de Chunker (requiere la dependencia
  `mermaid.js`, que tensiona la decisión del proyecto de no usar librerías de render).
- Guardar imágenes / capturas de pantalla (descartado: anti-método).
- Render de markdown general (encabezados, negritas, listas) más allá de bloques de
  código: no es necesario para el objetivo y abriría la puerta a una librería o a HTML
  inyectado.

## Capabilities

### New Capabilities
- `note-rich-content`: Cómo se presenta el contenido del cuerpo de una nota al leerla:
  los bloques de código cercados y los bloques Mermaid se muestran formateados (no en
  crudo), con el `code` inline resaltado. Es una capacidad transversal al modo de ver
  una nota, independiente de la autoría de tarjetas.

### Modified Capabilities
- `vault-export`: (a) Se **aclara** el requisito de "texto inerte": la prohibición de
  `#flashcards`, `::` y `^` aplica a su uso como **marcadores de repaso** (tag de
  flashcards, separador `pregunta :: respuesta`, ancla `^id`), NO a esos caracteres
  cuando aparecen de forma legítima dentro del contenido o del código (p. ej.
  `std::vector`, el `:::` de Mermaid). (b) Se añade una guarda: el artefacto NUNCA
  incluye un tag llamado literalmente `flashcards`.

## Impact

- **Frontend**: `NoteDetail.tsx` (vista de lectura del cuerpo, línea 204) pasa a usar
  `TextWithCode`. Posible ajuste de CSS para que los estilos de `.nota-cuerpo` convivan
  con el contenedor de `TextWithCode`. Sin dependencias nuevas.
- **Backend**: `VaultSourceWriter` (o la validación de tags) omite/rechaza el tag
  `flashcards` al exportar. Sin migración de datos.
- **Dependencias**: ninguna nueva.
- **Contrato Second Brain**: sin cambios (confirmado); el cuerpo ya viaja verbatim.
