# Spec Delta

## ADDED Requirements

### Requirement: Salir de la sesión es una acción terciaria

En el repaso espaciado y en intercalar, "Salir de la sesión" SHALL ser un botón terciario (solo borde), chico y centrado bajo la tarjeta. La salida debe verse, pero sin competir con recordar.

#### Scenario: Salir en el repaso

- **WHEN** el usuario está en una sesión de repaso espaciado
- **THEN** "Salir de la sesión" aparece centrado bajo la tarjeta, con estilo terciario y tamaño chico

#### Scenario: Salir en intercalar

- **WHEN** el usuario está en una sesión de intercalar
- **THEN** "Salir de la sesión" tiene el mismo estilo terciario, chico y centrado

### Requirement: El texto de un botón no se sale de su caja

El texto de un botón o enlace con estilo de botón SHALL bajar de línea cuando no cabe en el ancho disponible. NO SHALL recortarse con "…" ni salirse del botón, porque el texto dice qué se va a hacer, por ejemplo qué materia se va a estudiar.

#### Scenario: Continuar con un nombre largo a 400 px

- **WHEN** la pantalla mide 400 px y el botón dice "▶ Continuar: {materia con nombre largo}"
- **THEN** el texto baja de línea dentro del botón y se lee completo

### Requirement: Flecha propia de los combos

Todo selector desplegable (`<select>`) SHALL mostrar una flecha propia, separada unos 12 px del borde derecho, con el color de texto del tema activo. Su comportamiento SHALL seguir siendo el nativo.

#### Scenario: Flecha separada del borde

- **WHEN** el usuario ve cualquier combo de la app
- **THEN** la flecha queda separada del borde derecho y no se pega a él

#### Scenario: Flecha en ambos temas

- **WHEN** el usuario cambia entre modo claro y oscuro
- **THEN** la flecha del combo cambia de color con el tema y se distingue del fondo
