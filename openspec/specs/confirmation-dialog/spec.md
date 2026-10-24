# confirmation-dialog Specification

## Purpose

Confirmación in-app de acciones irreversibles o de descarte de trabajo mediante un modal
propio de la aplicación, en lugar del diálogo nativo del navegador, con distinción visual
de lo destructivo y un comportamiento de teclado que evita confirmaciones accidentales.

## Requirements

### Requirement: Confirmación mediante un modal in-app

El sistema SHALL pedir confirmación de las acciones marcadas como irreversibles o de
descarte de trabajo mediante un modal propio de la aplicación, sin usar el diálogo nativo
del navegador.

#### Scenario: El usuario confirma la acción

- **WHEN** el usuario dispara una acción que requiere confirmación y pulsa el botón de
  confirmar del modal
- **THEN** la acción se ejecuta
- **AND** el modal se cierra

#### Scenario: El usuario cancela la acción

- **WHEN** el modal de confirmación está abierto y el usuario pulsa el botón seguro
- **THEN** la acción NO se ejecuta
- **AND** el modal se cierra

### Requirement: Distinción visual de las acciones destructivas

El sistema SHALL mostrar el botón de confirmar con un estilo destructivo cuando la acción
borra datos de forma irreversible, y con el estilo normal cuando no los borra.

#### Scenario: Confirmar un borrado de datos

- **WHEN** el modal confirma una acción que borra datos (una tarjeta, nota, materia o
  video)
- **THEN** el botón de confirmar se muestra con el estilo destructivo

#### Scenario: Confirmar una acción que no borra datos

- **WHEN** el modal confirma una acción que no borra datos
- **THEN** el botón de confirmar se muestra con el estilo normal

### Requirement: Foco inicial seguro y cierre con Escape

El sistema SHALL colocar el foco inicial en el botón seguro (el que no ejecuta la acción)
al abrir el modal, y SHALL cerrar el modal sin ejecutar la acción cuando el usuario pulsa
la tecla Escape.

#### Scenario: El foco inicial cae en el botón seguro

- **WHEN** se abre el modal de confirmación
- **THEN** el foco inicial está en el botón seguro, no en el de confirmar

#### Scenario: Escape cierra sin confirmar

- **WHEN** el modal está abierto y el usuario pulsa la tecla Escape
- **THEN** el modal se cierra
- **AND** la acción NO se ejecuta

### Requirement: Botones con verbos que nombran la acción

Los dos botones del modal SHALL describir con un verbo explícito lo que ocurre al pulsarlos, de modo que ninguno se pueda leer al revés. Cuando la pregunta del modal contiene el verbo de una acción (por ejemplo "¿Cancelar la sesión?"), el botón seguro NO SHALL usar ese mismo verbo.

#### Scenario: Cancelar una sesión de estudio

- **WHEN** el modal pregunta si se cancela la sesión de estudio en curso
- **THEN** el botón seguro dice algo como "Seguir estudiando" y el de confirmar algo como "Sí, cancelar sesión"
- **AND** ningún botón dice solo "Cancelar" o "Confirmar"

#### Scenario: Borrar una tarjeta

- **WHEN** el modal pregunta si se borra una tarjeta
- **THEN** el botón de confirmar nombra el borrado (por ejemplo "Borrar tarjeta") y el seguro lo descarta (por ejemplo "Conservarla")
