# visual-theme Specification

## Purpose

Define el sistema de color de Chunker: una paleta por roles con acento teal, modo claro y oscuro, y la señal visual que marca los momentos de enfoque, para estudiar con calma y acompañar el ciclo foco/difuso de *Learning How to Learn*.

## Requirements

### Requirement: Modo claro y oscuro con alternador persistente

La app SHALL ofrecer un alternador de tema (claro/oscuro) accesible desde la cabecera en las páginas protegidas y en login/register. La elección SHALL persistir entre sesiones en el navegador.

#### Scenario: Cambiar y recordar el tema

- **WHEN** el usuario cambia a modo claro y recarga la app
- **THEN** la app SHALL mostrarse en modo claro

### Requirement: Tema inicial según la preferencia del sistema

En la primera visita, sin elección guardada, la app SHALL usar el tema que indique la preferencia del sistema operativo (`prefers-color-scheme`).

#### Scenario: Primera visita con el sistema en claro

- **WHEN** el usuario abre la app por primera vez y su sistema está configurado en claro
- **THEN** la app SHALL mostrarse en modo claro

#### Scenario: Primera visita con el sistema en oscuro

- **WHEN** el usuario abre la app por primera vez y su sistema está configurado en oscuro
- **THEN** la app SHALL mostrarse en modo oscuro

### Requirement: Acento teal racionado a la acción principal

El acento SHALL ser teal (oscuro `#0d9488`, claro `#0f766e`) y SHALL reservarse a la acción principal y a los enlaces; el resto de la UI SHALL ser neutra. El acento NO SHALL usarse como decoración generalizada.

#### Scenario: Acción principal frente a controles secundarios

- **WHEN** una pantalla muestra una acción principal junto a controles secundarios
- **THEN** solo la acción principal y los enlaces SHALL llevar el acento teal; los controles secundarios SHALL ser neutros

### Requirement: Fondo derivado del acento con escalera de luz

El fondo SHALL llevar un tinte sutil del acento y SHALL mantener una escalera de luz creciente página → tarjeta/pantalla → caja interna, de modo que cada contenedor se distinga del que lo contiene.

#### Scenario: Las cajas no se funden con el fondo

- **WHEN** se muestra una tarjeta con una caja interna sobre el fondo de la página
- **THEN** la página, la tarjeta y la caja interna SHALL tener niveles de luz distintos y distinguibles entre sí

#### Scenario: El tinte se conserva en las superficies de modo claro

- **WHEN** la app se muestra en modo claro y se ven la página, la tarjeta y la caja interna
- **THEN** las tres superficies SHALL conservar un tinte perceptible del acento (no SHALL lavarse a blanco neutro) manteniendo igual la escalera de luz distinguible entre niveles

### Requirement: La fase sin pantalla permanece oscura

La fase "sin pantalla" (descanso / modo difuso) SHALL mostrarse en negro en AMBOS temas, sin importar el modo elegido (LHTL ficha 1: descanso visual).

#### Scenario: Sin pantalla estando en modo claro

- **WHEN** el usuario está en modo claro y entra a la fase "sin pantalla"
- **THEN** el fondo de esa fase SHALL ser negro

### Requirement: Colores de estado con significado fijo

Los estados SHALL ser: vencido rojo `#ef4444`, pendiente ámbar `#f59e0b`, hecho verde `#22c55e`, información azul puro `#3b82f6` (ya no celeste) y proyecto arcilla `#b06a4f` (ya no teal). El acento NO SHALL compartir color con ningún estado.

#### Scenario: Información y acción no se confunden

- **WHEN** se muestran juntos un botón de acción (teal) y una marca de información
- **THEN** la información SHALL ser azul y claramente distinguible del teal de la acción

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

### Requirement: La señal de enfoque desaparece al revelar

Al revelar o comparar la respuesta (repaso, intercalar, rondas) la pantalla SHALL volver al tema calmo, sin la cabecera de enfoque.

#### Scenario: Revelar la respuesta en repaso

- **WHEN** el usuario revela la respuesta de una tarjeta
- **THEN** la señal de enfoque SHALL desaparecer y la pantalla SHALL mostrarse en el tema calmo

### Requirement: Contraste accesible en ambos temas

Todo par de texto/fondo SHALL cumplir WCAG AA en los dos temas. El teal usado como fondo de un botón con texto blanco SHALL oscurecerse lo necesario para cumplir AA. Los hex de estado y de acento fijados en esta spec son los colores de relleno y marca; cuando un color se usa como TEXTO y su hex no alcanza AA sobre el fondo del tema (p. ej. en oscuro), el texto SHALL usar una variante más clara del mismo matiz sin cambiar el hex fijado.

#### Scenario: Botón de acción legible en modo claro

- **WHEN** se muestra el botón primario en modo claro
- **THEN** el texto del botón SHALL cumplir contraste AA contra su fondo teal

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
