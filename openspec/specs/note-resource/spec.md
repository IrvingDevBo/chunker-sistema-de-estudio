# note-resource Specification

## Purpose

Guarda junto a cada nota la fuente de la que salió (su Recurso) y permite juntar los recursos de un tema o una materia, para que el tutor de IA valide las tarjetas contra el material original.

## Requirements

### Requirement: La nota tiene un Recurso opcional

Cada nota SHALL tener un campo "Recurso" de texto libre y opcional, con la fuente de ESA nota: un fragmento de transcripción, apuntes, texto o enlaces. El usuario pega solo lo que corresponde a esa nota: el sistema NO SHALL recortar ni dividir el texto pegado. Las notas existentes quedan sin Recurso.

#### Scenario: Guardar el Recurso de una nota

- **WHEN** el usuario pega un fragmento de transcripción en el Recurso de una nota y guarda
- **THEN** al volver a abrir la nota el Recurso muestra el mismo texto, sin cambios

#### Scenario: Nota sin Recurso

- **WHEN** una nota no tiene Recurso
- **THEN** la nota se puede guardar, editar y estudiar igual que antes

#### Scenario: Notas existentes tras desplegar

- **WHEN** se despliega el cambio sobre una base con notas
- **THEN** todas las notas existentes conservan su contenido y quedan con el Recurso vacío

### Requirement: El Recurso no es contenido de estudio visible en el repaso

El Recurso SHALL mostrarse y editarse en la nota, pero NO SHALL aparecer en la sesión de repaso ni en la práctica, para que no se pueda leer mientras se intenta recordar.

#### Scenario: Repaso de una tarjeta cuya nota tiene Recurso

- **WHEN** el usuario repasa una tarjeta cuya nota tiene Recurso
- **THEN** la sesión no muestra el Recurso, ni antes ni después de revelar la respuesta

### Requirement: Recolectar los recursos de un tema o una materia

El tema y la materia SHALL ofrecer "Recolectar recursos". La acción copia al portapapeles un Markdown con un título por cada nota que tenga Recurso, seguido de su Recurso, en el orden de las notas. Las notas sin Recurso se omiten. Esta acción NO es el export al Second Brain y no escribe archivos.

#### Scenario: Recolectar los recursos de un tema

- **WHEN** el usuario pulsa "Recolectar recursos" en un tema con tres notas, dos con Recurso
- **THEN** el portapapeles recibe un Markdown con dos secciones, cada una con el título de su nota y su Recurso
- **AND** la UI confirma cuántos recursos se copiaron

#### Scenario: Recolectar los recursos de una materia

- **WHEN** el usuario pulsa "Recolectar recursos" en una materia con varios temas
- **THEN** el Markdown incluye los recursos de las notas de todos sus temas

#### Scenario: Nada que recolectar

- **WHEN** ninguna nota del tema tiene Recurso
- **THEN** la UI avisa que no hay recursos para copiar y no cambia el portapapeles
