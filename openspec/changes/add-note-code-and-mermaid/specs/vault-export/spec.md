# vault-export Specification

## MODIFIED Requirements

### Requirement: Texto inerte conforme al contrato

El artefacto emitido SHALL ser texto inerte para el motor de repaso del vault: NO
SHALL contener `#flashcards`, el separador `::` de tarjeta nativa, ni marcadores
`^` **usados como marcadores de repaso** (el tag de flashcards, el separador
`pregunta :: respuesta`, el ancla `^id`). Esta prohibición NO SHALL aplicar a esos
caracteres cuando aparecen de forma legítima dentro del contenido o del código del
cuerpo (por ejemplo `std::vector`, `crate::module`, el `:::` de Mermaid o un `#` de
comentario): ese contenido viaja verbatim. Las tarjetas, cuando existan, SHALL
emitirse como lista de datos (id de la tarjeta, pregunta y respuesta) bajo una
sección de solo-archivo.

#### Scenario: Las tarjetas viajan como datos inertes

- **WHEN** se exporta una nota con tarjetas
- **THEN** sus tarjetas aparecen como lista de id/pregunta/respuesta, sin
  `#flashcards`, sin `::` y sin marcadores `^`

#### Scenario: El código del cuerpo viaja sin alterarse

- **WHEN** el cuerpo de la nota contiene código con `::` (p. ej. `std::vector`) o un
  bloque ` ```mermaid ` con `:::`
- **THEN** ese contenido se emite verbatim en la sección `## Content`
- **AND** no se trata como marcador de repaso ni se modifica

## ADDED Requirements

### Requirement: El artefacto nunca incluye un tag llamado flashcards

El artefacto exportado al vault NO SHALL incluir en su frontmatter un tag llamado
literalmente `flashcards`, por ser el único tag que activaría el motor de repaso del
vault. Los demás tags temáticos de la nota SHALL emitirse sin cambios.

#### Scenario: Se omite el tag flashcards

- **WHEN** una nota tiene un tag llamado `flashcards` junto con otros tags
- **THEN** el artefacto emitido no incluye `flashcards` en su lista de tags
- **AND** los demás tags (por ejemplo `python`, `recursion`) sí aparecen

#### Scenario: Tags temáticos intactos

- **WHEN** una nota tiene solo tags temáticos (ninguno llamado `flashcards`)
- **THEN** el artefacto emite todos esos tags sin cambios
