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

En los momentos de recuperación activa —escribir una nota; escribir la respuesta en rondas; ver la pregunta en repaso e intercalar— la pantalla SHALL mostrar una señal de enfoque: una cabecera teal con el microtexto "🎯 Recuperá de memoria" y el acento en teal vivo, con el campo de trabajo calmo. La señal SHALL ser estática, sin animación ni parpadeo.

#### Scenario: Escribir una nota de memoria

- **WHEN** el usuario pasa a escribir la nota tras la fase de foco
- **THEN** la pantalla SHALL mostrar la cabecera teal de enfoque con su microtexto

#### Scenario: Intentar recordar en repaso

- **WHEN** se muestra la pregunta de una tarjeta y aún no se reveló la respuesta
- **THEN** la pantalla SHALL mostrar la señal de enfoque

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
