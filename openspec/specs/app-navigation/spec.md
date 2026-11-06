# app-navigation Specification

## Purpose

Define la navegación común entre las páginas autenticadas de Chunker: qué secciones son de primer nivel, dónde viven las secundarias, cómo se marca la sección actual y cuándo la navegación se retira para no distraer del estudio.

## Requirements

### Requirement: Barra de navegación común en las páginas autenticadas

Toda página autenticada SHALL mostrar la misma barra de navegación, con acceso directo a las secciones principales Estudiar, Repasar, Practicar y Biblioteca, además del tablero (inicio), el alternador de tema y cerrar sesión. Ninguna página autenticada SHALL dibujar una cabecera de navegación propia distinta de esa barra.

#### Scenario: La barra aparece en una página secundaria

- **WHEN** el usuario abre una página autenticada como Bancos o Métricas
- **THEN** ve la barra común con Estudiar, Repasar, Practicar y Biblioteca

#### Scenario: Volver al tablero desde cualquier página

- **WHEN** el usuario está en cualquier página autenticada fuera del pomodoro y elige ir al inicio desde la barra
- **THEN** llega al tablero

### Requirement: Secciones secundarias en un menú "Más"

Las secciones que no son principales SHALL estar accesibles desde un menú "Más" de la barra común, sin ocupar espacio de primer nivel, agrupadas en tres bloques con encabezado: Contenido (Bancos, Importar, Videos), Seguimiento (Planificar, Métricas, Puente) y Sistema (Metodología, Ajustes). El menú no incluye Intercalar.

#### Scenario: Abrir una sección secundaria

- **WHEN** el usuario abre el menú "Más" y elige "Métricas"
- **THEN** llega a la página de Métricas

#### Scenario: Bloques con encabezado

- **WHEN** el usuario abre el menú "Más"
- **THEN** ve los encabezados Contenido, Seguimiento y Sistema, cada uno con sus secciones, y ningún ítem "Intercalar"

### Requirement: Sección activa visible

La barra SHALL indicar cuál es la sección en la que está el usuario, de forma perceptible sin depender solo del color: el ítem activo SHALL marcarse con una señal de **forma** (no solo de tono) y SHALL exponer su estado de forma accesible mediante `aria-current`. El indicador NO SHALL leerse como un botón flotante ni como un subrayado encerrado en un recuadro. La señal de forma del ítem activo SHALL ser coherente entre los enlaces de primer nivel de la barra y las opciones del menú "Más"; el desplegable NO SHALL marcar su opción activa con un subrayado propio.

#### Scenario: Estar en la Biblioteca

- **WHEN** el usuario está en la Biblioteca
- **THEN** la entrada "Biblioteca" de la barra se muestra como activa

#### Scenario: Estar en una sección del menú "Más"

- **WHEN** el usuario está en una sección del menú "Más"
- **THEN** la barra indica que la sección activa está dentro de "Más"

#### Scenario: El estado activo no depende solo del color

- **WHEN** el usuario está en una sección de la barra
- **THEN** el ítem activo se distingue por algo más que el tono (una señal de forma y el peso del texto), de modo que se perciba sin necesidad de distinguir colores

#### Scenario: El indicador del menú "Más" es coherente con la barra

- **WHEN** el usuario está en una sección del menú "Más" y abre el desplegable
- **THEN** la opción activa usa la misma señal de forma que un enlace activo de primer nivel, no un subrayado encerrado en el desplegable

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

El menú "Más" y el menú colapsado SHALL cerrarse al pulsar Escape o al hacer clic fuera de ellos. Al cerrarse con Escape, el foco SHALL volver al botón que los abrió, aunque el navegador no le haya dado el foco al hacer clic, como pasa en Safari.

#### Scenario: Cerrar "Más" con Escape

- **WHEN** el menú "Más" está abierto y el usuario pulsa Escape
- **THEN** el menú se cierra y el foco vuelve al botón "Más"

#### Scenario: Cerrar "Más" con clic fuera

- **WHEN** el menú "Más" está abierto y el usuario hace clic en otra parte de la página
- **THEN** el menú se cierra

#### Scenario: Escape cuando el clic no dio foco al botón

- **WHEN** el menú "Más" se abrió con un clic que no dejó el foco en el botón y el usuario pulsa Escape
- **THEN** el foco vuelve al botón "Más", no al cuerpo de la página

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

### Requirement: El menú "Más" se lee con los colores del tema

El panel desplegable del menú "Más" SHALL usar los colores de superficie y de texto del tema activo, de modo que sus opciones sean legibles con contraste AA en modo claro y en modo oscuro. NO SHALL mostrarse como texto claro sobre un fondo claro.

#### Scenario: Abrir "Más" en modo claro

- **WHEN** el usuario abre el menú "Más" en modo claro
- **THEN** el panel se ve como una superficie clara con texto oscuro legible, no como texto blanco sobre fondo blanco

#### Scenario: Abrir "Más" en modo oscuro

- **WHEN** el usuario abre el menú "Más" en modo oscuro
- **THEN** el panel usa una superficie oscura con texto claro legible

### Requirement: Los ítems de la barra se alinean entre sí

Todos los ítems de la barra de navegación (los enlaces de sección y el botón "Más") SHALL compartir la misma línea base de texto, sin que ninguno quede más arriba o más abajo que los demás, pese a que unos sean enlaces y otro un botón.

#### Scenario: "Más" alineado con los enlaces

- **WHEN** se muestra la barra con las secciones y el botón "Más"
- **THEN** el texto de "Más" queda a la misma altura que el de "Biblioteca" y las demás secciones

### Requirement: Las rutas renombradas redirigen a su destino actual

Las rutas que la app usó antes de renombrarse o retirarse SHALL redirigir a la ruta que hoy cumple esa función, en lugar de caer en el tablero por la ruta comodín: `/repaso` lleva a `/mezclas`, y `/rondas` e `/intercalar` llevan a `/practicar`. La redirección SHALL conservar los parámetros de consulta.

#### Scenario: Enlace viejo al repaso

- **WHEN** el usuario abre `/repaso`
- **THEN** la app muestra `/mezclas`, no el tablero

#### Scenario: Enlace viejo a las rondas con parámetros

- **WHEN** el usuario abre `/rondas?subject=abc`
- **THEN** la app muestra `/practicar?subject=abc`

#### Scenario: Intercalar se practica en Practicar

- **WHEN** el usuario abre `/intercalar`
- **THEN** la app muestra `/practicar`

#### Scenario: Una ruta desconocida sigue yendo al tablero

- **WHEN** el usuario abre una ruta que nunca existió
- **THEN** la app lo lleva al tablero

### Requirement: El parámetro de regreso solo acepta rutas internas

Toda pantalla que ofrezca regresar al origen mediante el parámetro `returnTo` SHALL aceptarlo solo si es una ruta interna de la app (empieza con `/` y no con `//`, sin esquema ni dominio). Un valor ausente o inválido SHALL llevar al tablero.

#### Scenario: Ruta interna

- **WHEN** el usuario pulsa "Volver" en una pantalla abierta con `returnTo=/estudiar`
- **THEN** llega a `/estudiar`

#### Scenario: URL externa

- **WHEN** una pantalla se abre con `returnTo=https://ejemplo.com` o `returnTo=//ejemplo.com`
- **THEN** "Volver" lleva al tablero y nunca fuera de la app

### Requirement: Corregir reportadas una tras otra

Al corregir una tarjeta abierta desde el panel de reportadas, la UI SHALL ofrecer "Guardar y siguiente", que guarda y abre la siguiente tarjeta reportada, y "Volver" al panel. Tras la última, regresa al panel.

#### Scenario: Pasar a la siguiente

- **WHEN** hay 3 reportadas y el usuario corrige la primera con "Guardar y siguiente"
- **THEN** se guarda la primera y se abre la segunda

#### Scenario: La última

- **WHEN** el usuario usa "Guardar y siguiente" en la última reportada
- **THEN** se guarda y regresa al panel

### Requirement: Los recordatorios llevan a su destino

Pulsar un recordatorio SHALL llevar a su destino: el de repaso nocturno, al repaso; el de sesión diaria, al setup de estudio con el primer tema del plan de hoy elegido (o al setup sin elegir si no hay plan).

#### Scenario: Recordatorio de sesión diaria con plan

- **WHEN** el usuario pulsa el recordatorio de sesión diaria y su plan de hoy empieza por un tema
- **THEN** llega al setup con ese tema y su materia elegidos, sin arrancar el foco

#### Scenario: Recordatorio de repaso nocturno

- **WHEN** el usuario pulsa el recordatorio de repaso nocturno
- **THEN** llega al repaso
