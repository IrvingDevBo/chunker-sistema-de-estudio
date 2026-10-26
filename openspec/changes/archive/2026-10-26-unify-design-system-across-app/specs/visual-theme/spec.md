# Spec Delta — visual-theme

## MODIFIED Requirements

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

## ADDED Requirements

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
