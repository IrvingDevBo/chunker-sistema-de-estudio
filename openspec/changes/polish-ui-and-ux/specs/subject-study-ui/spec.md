# Spec Delta

## ADDED Requirements

### Requirement: Cada tema de la materia lleva a sus notas

En la página de la materia, cada tema SHALL ofrecer ir a sus notas, abriendo la Biblioteca con esa materia y ese tema ya elegidos.

#### Scenario: Ir a las notas de un tema

- **WHEN** el usuario elige el tema "Búsqueda binaria" en la página de su materia
- **THEN** llega a la Biblioteca con esa materia y ese tema elegidos y ve sus notas

### Requirement: La eliminación de la materia está separada

La acción de eliminar la materia SHALL estar separada de las acciones de uso habitual (estudiar, importar, aprobar temas), en una zona propia al final de la página, y SHALL seguir pidiendo confirmación.

#### Scenario: Acciones habituales y eliminación

- **WHEN** el usuario ve la página de una materia
- **THEN** "Eliminar" no está junto a "Importar notas y tarjetas" ni junto a las acciones de los temas
- **AND** al pulsarla se pide confirmación

### Requirement: La configuración de la materia vive en su página

La página de la materia SHALL permitir ver y cambiar el tipo (materia o proyecto) y la URL del curso de esa materia.

#### Scenario: Cambiar la URL del curso

- **WHEN** el usuario guarda una URL de curso desde la página de la materia
- **THEN** la materia queda con esa URL

#### Scenario: Cambiar el tipo

- **WHEN** el usuario cambia la materia a tipo proyecto desde su página
- **THEN** la materia queda como proyecto

### Requirement: Crear materia junto a la lista de materias

El control "+ Nueva materia" del tablero SHALL estar junto a la lista "Mis materias", no en un bloque separado de ella. Sigue colapsado por defecto.

#### Scenario: Buscar dónde crear una materia

- **WHEN** el usuario mira la lista de sus materias en el tablero
- **THEN** encuentra "+ Nueva materia" en esa misma sección
