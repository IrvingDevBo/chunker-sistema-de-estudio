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

El acento SHALL ser teal (oscuro `#0d9488`, claro `#0f766e`). El acento **sólido** SHALL reservarse a la acción principal y a los enlaces. Los controles secundarios PUEDEN llevar un tinte diluido del acento (como máximo un 15 %) para mostrar que se pueden pulsar, pero NUNCA el acento sólido ni más peso visual que la acción principal. El acento NO SHALL usarse como decoración generalizada.

#### Scenario: Acción principal frente a controles secundarios

- **WHEN** una pantalla muestra una acción principal junto a controles secundarios
- **THEN** solo la acción principal y los enlaces SHALL llevar el acento teal sólido; los controles secundarios SHALL ser neutros o llevar como máximo un tinte diluido del acento

### Requirement: Fondo derivado del acento con escalera de luz

El fondo SHALL llevar un tinte sutil del acento y SHALL mantener una escalera de luz creciente página → tarjeta/pantalla → caja interna, de modo que cada contenedor se distinga del que lo contiene. En modo claro, la tarjeta SHALL quedar claramente más luminosa que la página (sin lavarse a blanco neutro), para que la separación entre niveles sea evidente y no un matiz.

#### Scenario: Las cajas no se funden con el fondo

- **WHEN** se muestra una tarjeta con una caja interna sobre el fondo de la página
- **THEN** la página, la tarjeta y la caja interna SHALL tener niveles de luz distintos y distinguibles entre sí

#### Scenario: El tinte se conserva en las superficies de modo claro

- **WHEN** la app se muestra en modo claro y se ven la página, la tarjeta y la caja interna
- **THEN** las tres superficies SHALL conservar un tinte leve pero perceptible del acento (no SHALL lavarse a blanco neutro) manteniendo igual la escalera de luz distinguible entre niveles

#### Scenario: La tarjeta destaca sobre la página en modo claro

- **WHEN** la app se muestra en modo claro y una tarjeta está sobre el fondo de la página
- **THEN** la tarjeta SHALL ser notoriamente más luminosa que la página, de modo que su borde no sea lo único que la separa del fondo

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

Un control deshabilitado SHALL distinguirse claramente de uno habilitado por algo más que una leve transparencia. Una etiqueta de estado (por ejemplo "aprobado") NO SHALL tener la misma apariencia que un botón. Las acciones destructivas SHALL usar una variante visual de peligro, perceptible en reposo (sin requerir hover ni foco para revelarla).

#### Scenario: Botón principal deshabilitado

- **WHEN** el botón principal de un formulario está deshabilitado
- **THEN** se percibe como inactivo y distinto del mismo botón habilitado

#### Scenario: Estado junto a una acción

- **WHEN** un tema muestra su estado "aprobado" junto al botón "Devolver a la práctica"
- **THEN** el estado se lee como información y el botón como acción

#### Scenario: Eliminar una materia

- **WHEN** se muestra la acción de eliminar una materia
- **THEN** usa la variante de peligro

#### Scenario: La acción destructiva se reconoce en reposo

- **WHEN** se muestra un botón de acción destructiva sin que el puntero esté encima ni el foco puesto
- **THEN** ya se percibe como de peligro, sin necesidad de hover ni foco para revelar su variante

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

### Requirement: Barra de navegación con color de marca neutro

La barra de navegación SHALL tener un fondo de marca oscuro ("pizarra", teal casi negro) igual en ambos temas, distinto del fondo de la página y de las tarjetas. Ese fondo NO SHALL ser el acento teal de la acción principal. Sus textos y controles SHALL usar tonos claros que cumplan contraste AA contra ese fondo.

#### Scenario: La barra se distingue en modo claro

- **WHEN** la app se muestra en modo claro
- **THEN** la barra SHALL verse oscura sobre la página clara, distinta de las tarjetas

#### Scenario: La barra es la misma en ambos temas

- **WHEN** el usuario alterna entre modo claro y oscuro
- **THEN** la barra SHALL conservar el mismo fondo pizarra

#### Scenario: La acción principal sigue siendo el único teal brillante

- **WHEN** el tablero muestra la barra y el botón "Continuar"
- **THEN** solo el botón SHALL llevar el acento teal; la barra NO SHALL usarlo de fondo

#### Scenario: Textos de la barra legibles

- **WHEN** se muestra la barra en cualquier tema
- **THEN** la marca, los enlaces, el saludo y los botones de la barra SHALL cumplir contraste AA contra el fondo pizarra

### Requirement: Sección activa visible sobre la barra de marca

El indicador de la sección activa de la barra SHALL usar un tono que alcance al menos 3:1 de contraste contra el fondo pizarra, en ambos temas.

#### Scenario: Subrayado de la sección activa

- **WHEN** el usuario está en la Biblioteca
- **THEN** el subrayado de "Biblioteca" en la barra alcanza al menos 3:1 contra el fondo de la barra

### Requirement: Tres niveles de botón reconocibles

Los botones de **acción** SHALL verse como botones (pulsables, con relieve) en
ambos temas, en una de dos presentaciones: el **primario** (la acción principal)
usa el acento sólido con relieve y SHALL tener el mayor peso visual; el
**secundario** usa un tinte diluido del acento (como máximo 15 %) con relieve y
menos peso que el primario. El estilo **terciario** (solo borde, sin relieve) NO
SHALL usarse para acciones de contenido: queda reservado a la barra de navegación
y a controles deliberadamente de-enfatizados con justificación explícita (por
ejemplo "Salir de la sesión" durante la recuperación). Ningún botón de acción de
contenido SHALL quedar plano (acento sólido sin relieve) ni como simple recuadro
de solo borde, en ninguna pantalla de la app.

#### Scenario: El primario destaca sobre el secundario

- **WHEN** el tablero muestra "Continuar" junto a "Videos"
- **THEN** "Continuar" tiene el acento sólido con relieve y "Videos" un tinte diluido, con menos peso visual

#### Scenario: El secundario se ve pulsable

- **WHEN** se muestra "Repasar hoy" en el panel lateral del tablero
- **THEN** tiene fondo con tinte, borde de al menos 3:1 contra la tarjeta y relieve, y no se ve como un recuadro plano

#### Scenario: La acción principal fuera del hub también tiene relieve

- **WHEN** se muestra una acción principal fuera del tablero (por ejemplo "Importar" en Importar, o "Entrar" en el inicio de sesión)
- **THEN** usa el acento sólido con relieve, igual que el primario del tablero, y NO se ve plana

#### Scenario: Un ghost de acción se ve como botón

- **WHEN** una pantalla muestra una acción secundaria que antes era de solo borde (por ejemplo "Exportar todas las notas" o "+ Crear mezcla")
- **THEN** se muestra con tinte y relieve (secundario), no como un control de solo borde

### Requirement: Los botones responden al puntero

Al pasar el puntero, un botón primario o secundario SHALL cambiar de forma perceptible en ambos temas. Al pulsarlo, SHALL dar la sensación de hundirse. Si el usuario pidió reducir el movimiento, esos cambios NO SHALL desplazar el botón.

#### Scenario: Hover visible en modo oscuro

- **WHEN** la app está en modo oscuro y el usuario pasa el puntero sobre un botón secundario
- **THEN** el botón se ilumina de forma perceptible y su texto sigue cumpliendo contraste AA

#### Scenario: Movimiento reducido

- **WHEN** el sistema pide reducir el movimiento y el usuario pasa el puntero sobre un botón
- **THEN** el botón cambia de color o de sombra, pero no se desplaza

### Requirement: La tarjeta de materia reacciona al puntero

La tarjeta de materia del tablero SHALL mostrar que se puede abrir: al pasar el puntero SHALL elevarse y su borde SHALL teñirse, sin perder el color de identidad de la materia. Su nombre NO SHALL quedar con una mancha oscura detrás al pasar el puntero.

#### Scenario: Pasar el puntero por una tarjeta

- **WHEN** el usuario pasa el puntero sobre la tarjeta de una materia
- **THEN** la tarjeta se eleva, su borde se tiñe y conserva el tinte de su materia

#### Scenario: El nombre sigue legible

- **WHEN** el usuario pasa el puntero sobre el nombre de una materia en su tarjeta
- **THEN** el nombre se subraya sobre el mismo fondo de la tarjeta, sin un fondo oscuro detrás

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

### Requirement: Casillas y opciones con estilo propio

Las casillas de verificación y los botones de opción (checkbox/radio) SHALL mostrarse con un estilo propio del tema, no el nativo del navegador: forma redondeada y, al marcarse, el acento teal con una marca de contraste suficiente, en ambos temas.

#### Scenario: Casilla marcada

- **WHEN** el usuario marca una casilla de verificación
- **THEN** se muestra con el acento teal y una marca visible, no como la casilla cuadrada nativa del sistema

#### Scenario: Opción (radio) marcada

- **WHEN** el usuario marca un botón de opción
- **THEN** se muestra redondo con el acento teal, distinto del control de opción nativo

### Requirement: Cajas de controles nativos coherentes con el tema

Las cajas de los controles nativos de formulario (select, hora, fecha, número) SHALL usar el borde, el fondo y el radio del tema, coherentes con los campos de texto, en ambos temas. Su comportamiento (abrir el calendario, el reloj o la lista del combo) SHALL seguir siendo el nativo.

#### Scenario: Caja de un campo de hora

- **WHEN** se muestra un campo de hora
- **THEN** su caja usa el borde y el fondo del tema, coherente con los campos de texto, y al abrirlo el selector sigue siendo el del navegador

### Requirement: El selector de archivos usa un control propio

La selección de archivos SHALL presentarse con un control propio del tema —un botón con el estilo de la app y el nombre del archivo elegido— en lugar del control nativo "Elegir archivos / Ningún archivo seleccionado" del navegador. SHALL conservar el comportamiento nativo: al activarlo abre el selector del sistema, admite varios archivos donde corresponda y muestra el nombre del archivo (o la cantidad) una vez elegido.

#### Scenario: Antes de elegir un archivo

- **WHEN** el usuario abre Importar y todavía no eligió archivo
- **THEN** ve un botón con el estilo de la app ("Elegir archivo…") y el texto "Ningún archivo seleccionado", no el control gris del navegador

#### Scenario: Después de elegir

- **WHEN** el usuario selecciona uno o varios archivos
- **THEN** el control muestra el nombre del archivo, o "N archivos" si eligió varios
