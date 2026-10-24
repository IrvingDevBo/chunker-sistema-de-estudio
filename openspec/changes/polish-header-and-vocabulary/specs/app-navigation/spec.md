## MODIFIED Requirements

### Requirement: Sin navegación durante el ciclo de estudio

Mientras un pomodoro está en curso (foco, notas, sin pantalla o cierre), la barra de navegación NO SHALL mostrarse, para no ofrecer distracciones durante el foco ni durante el modo difuso. En el formulario de preparación de la sesión, la barra SHALL mostrarse.

#### Scenario: Entrar a la fase de foco

- **WHEN** el usuario empieza un pomodoro y entra a la fase de foco
- **THEN** la barra de navegación no se muestra

#### Scenario: Fase sin pantalla

- **WHEN** el ciclo pasa a la fase "sin pantalla"
- **THEN** la barra de navegación sigue sin mostrarse

#### Scenario: Preparando la sesión

- **WHEN** el usuario está en el formulario para preparar una sesión de estudio
- **THEN** la barra de navegación se muestra

#### Scenario: Al terminar o cancelar el ciclo

- **WHEN** el usuario cancela la sesión o termina el cierre del pomodoro
- **THEN** la barra de navegación vuelve a mostrarse

#### Scenario: Fase desconocida

- **WHEN** la pantalla de estudio recibe un pomodoro cuya fase no es ninguna de las conocidas
- **THEN** la barra de navegación se muestra, para que el usuario nunca quede sin salida

## ADDED Requirements

### Requirement: La barra acompaña el scroll

Cuando la barra está visible, SHALL quedar fija en la parte superior de la ventana mientras el usuario hace scroll, sin tapar el contenido al cargar la página.

#### Scenario: Bajar en una página larga

- **WHEN** el usuario hace scroll hacia abajo en el tablero
- **THEN** la barra sigue visible arriba

### Requirement: Menú colapsado en pantallas angostas

En pantallas de menos de 768 px de ancho, las secciones de la barra, el alternador de tema y cerrar sesión SHALL agruparse detrás de un único botón de menú. El botón SHALL indicar si el menú está abierto o cerrado de forma accesible. En pantallas de 768 px o más, la barra SHALL mostrarse completa, como hoy.

#### Scenario: Abrir el menú en el celular

- **WHEN** la pantalla mide 400 px de ancho y el usuario pulsa el botón de menú
- **THEN** ve Estudiar, Repasar, Practicar, Biblioteca, Más, el alternador de tema y Cerrar sesión

#### Scenario: Elegir una sección cierra el menú

- **WHEN** el menú está abierto en una pantalla angosta y el usuario elige "Biblioteca"
- **THEN** llega a la Biblioteca y el menú queda cerrado

#### Scenario: Pantalla ancha

- **WHEN** la pantalla mide 1280 px de ancho
- **THEN** la barra muestra sus secciones directamente, sin botón de menú

### Requirement: Los menús de la barra se cierran sin elegir

El menú "Más" y el menú colapsado SHALL cerrarse al pulsar Escape o al hacer clic fuera de ellos. Al cerrarse con Escape, el foco SHALL volver al botón que los abrió.

#### Scenario: Cerrar "Más" con Escape

- **WHEN** el menú "Más" está abierto y el usuario pulsa Escape
- **THEN** el menú se cierra y el foco vuelve al botón "Más"

#### Scenario: Cerrar "Más" con clic fuera

- **WHEN** el menú "Más" está abierto y el usuario hace clic en otra parte de la página
- **THEN** el menú se cierra

### Requirement: Sin navegación durante una sesión de repaso

Mientras hay una sesión en curso de Repaso espaciado, Práctica (ronda abierta) o Intercalar, la barra de navegación NO SHALL mostrarse, y la sesión SHALL ofrecer una salida visible propia en todo momento. Antes de empezar la sesión y al terminarla o salir de ella, la barra SHALL mostrarse.

#### Scenario: Repasando tarjetas

- **WHEN** el usuario está respondiendo tarjetas en el repaso espaciado
- **THEN** la barra de navegación no se muestra

#### Scenario: Ronda de práctica abierta

- **WHEN** el usuario empieza una ronda de práctica
- **THEN** la barra de navegación no se muestra mientras responde

#### Scenario: Elegir qué practicar

- **WHEN** el usuario está en la pantalla de Practicar eligiendo temas, sin una ronda abierta
- **THEN** la barra de navegación se muestra

#### Scenario: Terminar la sesión

- **WHEN** el usuario termina el repaso o cierra la ronda
- **THEN** la barra de navegación vuelve a mostrarse

#### Scenario: Salir a mitad de la sesión

- **WHEN** el usuario está a mitad de un repaso espaciado o de una sesión de Intercalar y elige salir
- **THEN** la sesión termina, llega a una pantalla con la barra visible y las tarjetas ya calificadas conservan su calificación
