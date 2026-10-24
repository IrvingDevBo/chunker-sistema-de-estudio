# Spec Delta

## MODIFIED Requirements

### Requirement: Señal de enfoque en los momentos de recuperación

En los momentos de recuperación activa —escribir una nota; escribir la respuesta en rondas; ver la pregunta en repaso e intercalar— la pantalla SHALL mostrar una señal de enfoque: una indicación en teal con el microtexto "Recupera de memoria" acompañado de un ícono de objetivo, con el acento en teal vivo y el campo de trabajo calmo. La señal SHALL ser estática, sin animación ni parpadeo. La señal NO SHALL tener apariencia de control accionable: no SHALL presentarse como un bloque relleno con forma de botón ni responder al puntero como si se pudiera pulsar.

#### Scenario: Escribir una nota de memoria

- **WHEN** el usuario pasa a escribir la nota tras la fase de foco
- **THEN** la pantalla SHALL mostrar la señal de enfoque teal con su microtexto

#### Scenario: Intentar recordar en repaso

- **WHEN** se muestra la pregunta de una tarjeta y aún no se reveló la respuesta
- **THEN** la pantalla SHALL mostrar la señal de enfoque

#### Scenario: La señal no parece un botón

- **WHEN** se muestra la señal de enfoque junto a la tarjeta en repaso
- **THEN** la señal se distingue de los botones de la pantalla y no reacciona al puntero como un control

## ADDED Requirements

### Requirement: Límites de controles distinguibles

Los bordes que delimitan controles interactivos (campos de texto, selectores y botones secundarios) SHALL tener un contraste de al menos 3:1 contra la superficie sobre la que están, en ambos temas.

#### Scenario: Campo de texto en modo claro

- **WHEN** se muestra un campo de texto sobre una tarjeta en modo claro
- **THEN** su borde alcanza al menos 3:1 de contraste contra la tarjeta

#### Scenario: Botón secundario en modo oscuro

- **WHEN** se muestra un botón secundario sobre una tarjeta en modo oscuro
- **THEN** su límite alcanza al menos 3:1 de contraste contra la tarjeta

### Requirement: Estados de los controles reconocibles

Un control deshabilitado SHALL distinguirse claramente de uno habilitado por algo más que una leve transparencia. Una etiqueta de estado (por ejemplo "aprobado") NO SHALL tener la misma apariencia que un botón. Las acciones destructivas SHALL usar una variante visual de peligro.

#### Scenario: Botón principal deshabilitado

- **WHEN** el botón principal de un formulario está deshabilitado
- **THEN** se percibe como inactivo y distinto del mismo botón habilitado

#### Scenario: Estado junto a una acción

- **WHEN** un tema muestra su estado "aprobado" junto al botón "Devolver a la práctica"
- **THEN** el estado se lee como información y el botón como acción

#### Scenario: Eliminar una materia

- **WHEN** se muestra la acción de eliminar una materia
- **THEN** usa la variante de peligro

### Requirement: Foco de teclado visible

Todo control interactivo SHALL mostrar un indicador de foco visible cuando recibe el foco por teclado, con contraste suficiente en ambos temas, incluso sobre fondos teal.

#### Scenario: Navegar con Tab

- **WHEN** el usuario recorre los controles con la tecla Tab
- **THEN** el control enfocado muestra un indicador de foco visible

### Requirement: Un ícono por significado

Cada ícono de la interfaz SHALL tener un único significado en toda la app, y un mismo significado SHALL representarse siempre con el mismo ícono. Los íconos de interfaz SHALL verse igual en todos los sistemas operativos.

#### Scenario: Tema oscuro y planificar mañana

- **WHEN** el usuario ve el alternador de tema y la acción "Planificar mañana" en la misma pantalla
- **THEN** cada uno usa un ícono distinto

#### Scenario: Fase sin pantalla

- **WHEN** se muestra la fase "sin pantalla"
- **THEN** su ícono no es el mismo que el del alternador de tema ni el de planificar
