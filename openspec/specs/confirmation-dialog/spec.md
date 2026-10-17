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

- **WHEN** el modal de confirmación está abierto y el usuario pulsa Cancelar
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

El sistema SHALL colocar el foco inicial en el botón seguro (Cancelar) al abrir el modal, y
SHALL cerrar el modal sin ejecutar la acción cuando el usuario pulsa la tecla Escape.

#### Scenario: El foco inicial cae en el botón seguro

- **WHEN** se abre el modal de confirmación
- **THEN** el foco inicial está en el botón Cancelar, no en el de confirmar

#### Scenario: Escape cierra sin confirmar

- **WHEN** el modal está abierto y el usuario pulsa la tecla Escape
- **THEN** el modal se cierra
- **AND** la acción NO se ejecuta
