# subject-video-filter Specification

## Purpose
Permite ver la biblioteca de videos acotada a una materia ("Videos de esta
materia") sin perder la vista global de todos los videos.

## Requirements

### Requirement: Filtrar videos por materia

La lista de videos SHALL aceptar una materia opcional y, cuando se especifica,
devolver solo los videos asociados a notas de esa materia (vía nota → tema →
materia). Sin materia especificada, SHALL devolver todos los videos como antes.

#### Scenario: Pedir videos de una materia

- **WHEN** se piden los videos especificando una materia
- **THEN** la lista incluye solo videos asociados a notas de esa materia

#### Scenario: Pedir todos los videos

- **WHEN** se piden los videos sin especificar materia
- **THEN** la lista incluye todos los videos

#### Scenario: Materia sin videos asociados

- **WHEN** se filtra por una materia que no tiene videos asociados
- **THEN** la lista vuelve vacía (sin error)
