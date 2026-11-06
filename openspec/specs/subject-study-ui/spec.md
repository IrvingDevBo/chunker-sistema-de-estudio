# subject-study-ui Specification

## Purpose

Define la UI de estudio por materia: cómo el hub presenta el estado de repaso de
cada materia y su orden, cómo se lanza el repaso (cola global barajada como vía
recomendada y mezclas como atajo), y cómo la página de la materia muestra sus
videos. Hace visible la señal que el backend ya expone, orientando sin obligar.

## Requirements

### Requirement: Estado de repaso en la tarjeta de materia

La tarjeta de cada materia en el hub SHALL mostrar cuántas tarjetas tiene para
repasar hoy (`reviewsDue`) y la fecha del próximo repaso (`nextReview`). La fecha
SHALL mostrarse como fecha concreta, NO como texto relativo ("mañana", "ayer",
"pasado"). La tarjeta NO SHALL mostrar porcentajes de avance ni contadores de
"terminado". El resto de los datos actuales de la tarjeta se conservan.

#### Scenario: Materia con repasos pendientes

- **WHEN** una materia tiene `reviewsDue` mayor que cero
- **THEN** su tarjeta muestra "N para repasar hoy" con ese número

#### Scenario: Materia sin repasos pendientes pero con próximo repaso

- **WHEN** una materia tiene `reviewsDue` igual a cero y un `nextReview` futuro
- **THEN** su tarjeta muestra la fecha concreta del próximo repaso
- **AND** no usa texto relativo como "mañana" ni "en 3 días"

#### Scenario: Materia sin agenda de repaso

- **WHEN** una materia no tiene `nextReview` (nulo)
- **THEN** su tarjeta no muestra fecha de próximo repaso (sin error)

### Requirement: Orden del hub por urgencia

El hub SHALL ordenar las materias usando `reviewUrgency` como criterio, de más a
menos urgente (vencido antes que aTiempo antes que opcional). Una materia
"opcional" que tenga tarjetas para repasar hoy SHALL ordenarse como aTiempo, no
al final. Una materia en pausa SHALL ordenarse después de todas las activas. La
urgencia SHALL usarse solo para ordenar: NO SHALL mostrarse como alerta ni badge
de color que sugiera obligación. Una materia "opcional" SHALL permanecer visible
en la lista, nunca oculta.

#### Scenario: Materias ordenadas por urgencia

- **WHEN** el hub lista materias con urgencias vencido, aTiempo y opcional
- **THEN** las de urgencia vencido aparecen antes que las aTiempo, y estas antes
  que las opcionales

#### Scenario: Materia dominada con tarjetas para hoy

- **WHEN** una materia es "opcional" (todos sus temas dominados) pero tiene
  tarjetas para repasar hoy
- **THEN** aparece junto a las aTiempo, antes de las opcionales sin tarjetas para
  hoy

#### Scenario: Materia en pausa al final

- **WHEN** el hub lista una materia en pausa y otras activas
- **THEN** la materia en pausa aparece después de todas las activas

#### Scenario: La urgencia no se muestra como alerta

- **WHEN** una materia tiene urgencia vencido
- **THEN** la tarjeta no la presenta como alerta/badge de obligación (la urgencia
  solo afecta el orden)

#### Scenario: Materia opcional sigue visible

- **WHEN** una materia tiene urgencia opcional (todos sus temas dominados)
- **THEN** sigue apareciendo en la lista del hub, no se oculta

### Requirement: Cola global barajada como acción primaria del repaso

Al iniciar el repaso desde el hub, la UI SHALL llevar a una página de lanzamiento
donde "Repasar todo" (la cola global barajada entre todas las materias) es la
acción PRIMARIA y visualmente dominante, presentada como la vía recomendada
(intercalado, LHTL ficha 7). La sesión de repaso en sí SHALL seguir ocurriendo en
la pantalla de repaso existente.

#### Scenario: Entrar al lanzamiento de repaso desde el hub

- **WHEN** el usuario toca el acceso de repaso en el hub
- **THEN** llega a la página de lanzamiento con "Repasar todo" como acción
  principal arriba

#### Scenario: Repasar todo lanza la cola global barajada

- **WHEN** el usuario elige "Repasar todo"
- **THEN** inicia la sesión de repaso con la cola global barajada (sin filtro de
  materias)

### Requirement: Mezclas como atajo secundario con su porqué

La página de lanzamiento SHALL ofrecer las mezclas guardadas como atajo
SECUNDARIO, debajo y subordinado a "Repasar todo". Elegir una mezcla SHALL iniciar
el repaso filtrado a las materias de esa mezcla (barajado entre ellas). Al crear
una mezcla, la UI SHALL mostrar una línea que recomiende agrupar materias
relacionadas (mezclar dominios ajenos es ruido, no intercalado).

#### Scenario: Lanzar una mezcla guardada

- **WHEN** el usuario elige una mezcla guardada
- **THEN** inicia el repaso con la cola filtrada a las materias de esa mezcla

#### Scenario: Consejo al crear una mezcla

- **WHEN** el usuario está creando una mezcla
- **THEN** la UI muestra una línea que sugiere agrupar materias relacionadas y
  explica por qué (intercalado, no bloques de dominios ajenos)

#### Scenario: Las mezclas no compiten con la vía recomendada

- **WHEN** la página de lanzamiento muestra mezclas
- **THEN** quedan debajo y subordinadas a "Repasar todo", no como acción primaria

### Requirement: Gestión de mezclas

La página de lanzamiento SHALL permitir crear, listar y borrar mezclas usando el
servicio de mezclas existente. Cada mezcla agrupa una o más materias.

#### Scenario: Crear una mezcla

- **WHEN** el usuario crea una mezcla eligiendo una o más materias y un nombre
- **THEN** la mezcla queda guardada y aparece en la lista de mezclas

#### Scenario: Borrar una mezcla

- **WHEN** el usuario borra una mezcla
- **THEN** la mezcla desaparece de la lista y no afecta materias ni tarjetas

### Requirement: Videos de la materia en su página

La página de la materia SHALL mostrar los videos asociados a esa materia,
consultando la lista de videos filtrada por materia. Hoy ese acceso está
deshabilitado ("pendiente de backend"); con el backend disponible, SHALL quedar
habilitado y mostrar los videos de la materia.

#### Scenario: Ver los videos de la materia

- **WHEN** el usuario abre la vista de videos dentro de la página de una materia
- **THEN** ve solo los videos asociados a esa materia

#### Scenario: Materia sin videos

- **WHEN** la materia no tiene videos asociados
- **THEN** la vista de videos se muestra vacía (sin error)

### Requirement: Repasar esta materia desde su página

La página de la materia SHALL permitir iniciar el repaso acotado a esa sola
materia, iniciando la sesión de repaso filtrada a sus tarjetas vencidas (barajado
dentro de la materia). Hoy ese acceso está deshabilitado ("pendiente de
backend"); con el backend disponible, SHALL quedar habilitado. Es una acción que
el usuario elige, no una obligación.

#### Scenario: Lanzar el repaso de una materia

- **WHEN** el usuario elige "Repasar esta materia" en la página de la materia
- **THEN** inicia la sesión de repaso con la cola filtrada a esa materia

#### Scenario: Materia sin tarjetas vencidas

- **WHEN** el usuario pide repasar una materia que no tiene tarjetas vencidas
- **THEN** la cola queda vacía y la UI lo informa sin error

### Requirement: La acción de estudio domina el hub por jerarquía

El hub SHALL presentar la acción de estudio (empezar/continuar) como el elemento
visualmente dominante: el de mayor tamaño y en la posición de lectura primaria.
Las estadísticas informativas (racha, pomodoros del día, totales) SHALL mostrarse
de forma subordinada —tipografía chica y atenuada— y NUNCA con más peso visual que
la acción de estudio. El hub NO SHALL mostrar las estadísticas como cifras
destacadas que compitan con la acción.

#### Scenario: La acción pesa más que las cifras

- **WHEN** el hub muestra a la vez la acción de estudio y las estadísticas
- **THEN** la acción de estudio es el elemento de mayor peso visual (tamaño y
  posición) y las estadísticas quedan subordinadas, atenuadas

#### Scenario: Las estadísticas no gritan

- **WHEN** el hub muestra racha o pomodoros del día
- **THEN** se presentan en tipografía chica y atenuada, no como el texto más
  grande de la pantalla

### Requirement: El alta de materia no ocupa espacio primario

El formulario de alta de materia SHALL estar colapsado por defecto tras un control
"+ Nueva materia", y SHALL expandirse solo cuando el usuario lo pide. Colapsado, no
SHALL ocupar la columna/posición primaria del hub.

#### Scenario: Alta de materia colapsada por defecto

- **WHEN** el usuario entra al hub
- **THEN** ve un control "+ Nueva materia" en vez del formulario completo

#### Scenario: Expandir el alta de materia

- **WHEN** el usuario activa "+ Nueva materia"
- **THEN** el formulario de alta se despliega para completarlo

### Requirement: Tarjeta de materia calma con estado quieto

La tarjeta de materia en el hub SHALL mostrar, siempre visibles, solo: el nombre
con su color de identidad, la acción "Empezar", y un estado QUIETO. El estado
quieto SHALL incluir un indicio de cierre pendiente ("N sin tarjetas") ÚNICAMENTE
cuando la materia tiene notas sin tarjetas, y el estado de repaso del día cuando lo
hay. La acción "Eliminar" NO SHALL estar en la tarjeta. El cuerpo de la tarjeta
SHALL abrir el detalle informativo de la materia; la acción "Empezar" SHALL
ejecutarse sin abrir ese detalle.

#### Scenario: Materia sin cierre pendiente

- **WHEN** una materia no tiene notas sin tarjetas
- **THEN** su tarjeta no muestra el indicio "sin tarjetas" (queda calma)

#### Scenario: Materia con cierre pendiente

- **WHEN** una materia tiene notas sin tarjetas
- **THEN** su tarjeta muestra un indicio quieto "N sin tarjetas"

#### Scenario: Eliminar no está en la tarjeta

- **WHEN** se muestra la tarjeta de una materia en el hub
- **THEN** no hay una acción "Eliminar" en la tarjeta

#### Scenario: Abrir el detalle vs. empezar

- **WHEN** el usuario toca el cuerpo de la tarjeta
- **THEN** se abre el detalle informativo de la materia
- **WHEN** el usuario toca "Empezar" en esa tarjeta
- **THEN** inicia el estudio de esa materia sin abrir el detalle

### Requirement: Detalle informativo de materia como mirador

El hub SHALL ofrecer un detalle informativo de la materia (solo lectura) que se
abre desde la tarjeta y se cierra al interactuar fuera de él, SIN reemplazar la
página de la materia (que conserva accesos y creación). El detalle SHALL resaltar
lo necesario para retomar —próximo repaso o repasos vencidos, notas sin tarjetas de
la materia, última vez estudiada y último tema— y SHALL mostrar el desglose por
tema (notas y cuántas sin cerrar) y el contexto informativo (pomodoros, bloques,
videos) de forma calma. El detalle NO SHALL ofrecer los accesos accionables de la
materia (repasar, rondas, bancos, biblioteca, métricas); SHALL ofrecer una única
puerta de navegación "Entrar a la materia". El detalle NO SHALL mostrar barras de
progreso ni porcentajes de avance.

#### Scenario: Abrir y cerrar el detalle

- **WHEN** el usuario abre el detalle de una materia y luego interactúa fuera de él
- **THEN** el detalle se cierra y el hub queda como estaba

#### Scenario: El detalle resalta lo de retomar

- **WHEN** una materia tiene repasos pendientes y notas sin tarjetas
- **THEN** el detalle los muestra resaltados como lo prioritario para retomar

#### Scenario: El detalle no tiene los accesos de la materia

- **WHEN** se muestra el detalle informativo
- **THEN** no incluye los accesos accionables (repasar/rondas/bancos/biblioteca/
  métricas); solo una puerta "Entrar a la materia"

#### Scenario: El detalle no es un panel de logros

- **WHEN** se muestra el detalle informativo
- **THEN** no muestra barras de progreso ni porcentaje de avance

### Requirement: Puerta canónica para empezar a estudiar

El hub SHALL ofrecer una única acción primaria, elegida por prioridad (la primera que aplique): 1) un pomodoro pendiente de cierre → "Cerrar bloque pendiente"; 2) repasos vencidos → "Repasar N · ~X min", con N como máximo 20 ("Repasar 20 de 45" si hay más); 3) un ítem del plan de hoy sin estudiar → "Estudiar [tema]"; 4) "Continuar" con la última materia o, sin ninguna, empezar eligiendo materia. Las acciones de empezar de otros lugares SHALL tener etiquetas que indiquen su destino.

#### Scenario: Pendiente de cierre manda

- **WHEN** existe un pomodoro pendiente de cierre y además hay repasos vencidos
- **THEN** la acción primaria es "Cerrar bloque pendiente"

#### Scenario: Repasos vencidos

- **WHEN** no hay pendiente y vencen 12 tarjetas
- **THEN** la acción primaria es "Repasar 12" con su tiempo estimado y lleva directo a la sesión de repaso

#### Scenario: Tope de repaso

- **WHEN** vencen 45 tarjetas
- **THEN** la acción primaria dice "Repasar 20 de 45" y la sesión que abre tiene 20 tarjetas

#### Scenario: Plan de hoy

- **WHEN** no hay pendiente ni repasos vencidos y el plan de hoy tiene un tema
- **THEN** la acción primaria es "Estudiar" ese tema y abre el setup con materia y tema elegidos

#### Scenario: Continuar la última materia

- **WHEN** no aplica ninguna de las anteriores y existe una materia con actividad reciente
- **THEN** la acción primaria es "Continuar" con esa materia

#### Scenario: Sin nada que continuar

- **WHEN** no aplica ninguna de las anteriores y no hay materia con actividad reciente
- **THEN** la acción primaria del hub invita a empezar eligiendo una materia

#### Scenario: Etiquetas sin ambigüedad

- **WHEN** el hub muestra su acción primaria y una tarjeta muestra su "Empezar"
- **THEN** sus etiquetas dejan claro el destino de cada una (no son idénticas con
  comportamiento distinto)

### Requirement: Cada tema de la materia lleva a sus notas

En la página de la materia, cada tema SHALL ofrecer ir a sus notas, abriendo la Biblioteca con esa materia y ese tema ya elegidos.

#### Scenario: Ir a las notas de un tema

- **WHEN** el usuario elige el tema "Búsqueda binaria" en la página de su materia
- **THEN** llega a la Biblioteca con esa materia y ese tema elegidos y ve sus notas

### Requirement: La eliminación de la materia está separada

La acción de eliminar la materia SHALL estar separada de las acciones de uso habitual (estudiar, importar, aprobar temas), en una zona propia al final de la página, y SHALL seguir pidiendo confirmación.

#### Scenario: Acciones habituales y eliminación

- **WHEN** el usuario ve la página de una materia
- **THEN** "Eliminar" no está junto a "Importar notas y tarjetas" ni junto a las acciones de los temas
- **AND** al pulsarla se pide confirmación

### Requirement: La configuración de la materia vive en su página

La página de la materia SHALL permitir ver y cambiar el tipo (materia o proyecto) y la URL del curso de esa materia.

#### Scenario: Cambiar la URL del curso

- **WHEN** el usuario guarda una URL de curso desde la página de la materia
- **THEN** la materia queda con esa URL

#### Scenario: Cambiar el tipo

- **WHEN** el usuario cambia la materia a tipo proyecto desde su página
- **THEN** la materia queda como proyecto

### Requirement: Crear materia junto a la lista de materias

El control "+ Nueva materia" del tablero SHALL estar junto a la lista "Mis materias", no en un bloque separado de ella. Sigue colapsado por defecto.

#### Scenario: Buscar dónde crear una materia

- **WHEN** el usuario mira la lista de sus materias en el tablero
- **THEN** encuentra "+ Nueva materia" en esa misma sección

### Requirement: Renombrar un tema desde la página de la materia

En la página de la materia, cada tema SHALL ofrecer cambiarle el nombre. El nombre nuevo SHALL guardarse sin alterar sus notas, tarjetas, agenda de repaso, pendientes ni historial. Un nombre vacío NO SHALL aceptarse.

#### Scenario: Cambiar el nombre de un tema

- **WHEN** el usuario renombra el tema "Arboles" a "Árboles binarios"
- **THEN** la lista de temas muestra "Árboles binarios" con las mismas notas y tarjetas de antes

#### Scenario: Nombre vacío

- **WHEN** el usuario intenta guardar un tema con el nombre vacío
- **THEN** no se guarda y la interfaz indica que el tema necesita un nombre

### Requirement: Borrar un tema con confirmación explícita

En la página de la materia, cada tema SHALL ofrecer borrarlo, separado de sus acciones habituales y con estilo de peligro. Antes de borrar, la interfaz SHALL pedir confirmación diciendo cuántas notas y tarjetas se perderán y que también se borran sus pendientes y sus sesiones de estudio. Borrar NO SHALL poder deshacerse.

#### Scenario: Confirmación que dice qué se pierde

- **WHEN** el usuario pide borrar un tema con 3 notas y 12 tarjetas
- **THEN** la confirmación dice que se borrarán 3 notas y 12 tarjetas, junto con sus pendientes y sus sesiones de estudio

#### Scenario: Cancelar el borrado

- **WHEN** el usuario cancela la confirmación
- **THEN** el tema y todo su contenido siguen intactos

#### Scenario: Confirmar el borrado

- **WHEN** el usuario confirma el borrado
- **THEN** el tema desaparece de la lista de temas de la materia

### Requirement: Aviso contra el repaso en piloto automático

La pantalla para elegir qué repasar SHALL incluir un aviso breve de que repasar en piloto automático no ayuda a recordar, e invitar a intentar recordar cada respuesta antes de verla.

#### Scenario: Elegir qué repasar

- **WHEN** el usuario abre la pantalla "¿Qué repasamos?"
- **THEN** ve el aviso de evitar repetir en piloto automático junto a la acción principal de repasar

### Requirement: Materias y Proyectos como pestañas

El tablero SHALL presentar la elección entre Materias y Proyectos como pestañas unidas a la tarjeta de la lista: la pestaña activa SHALL verse unida a la tarjeta y la inactiva, en segundo plano. Las pestañas SHALL manejarse con el teclado según el patrón de pestañas accesible: Tab entra solo a la pestaña activa, las flechas izquierda y derecha cambian de pestaña y Home/End van a la primera y a la última. Los lectores de pantalla SHALL anunciar cuál está seleccionada.

#### Scenario: Ver la pestaña activa

- **WHEN** el usuario abre el tablero con la vista de Materias
- **THEN** la pestaña "Materias" está seleccionada y se ve unida a la tarjeta "Mis materias", y "Proyectos" queda en segundo plano

#### Scenario: Cambiar con las flechas

- **WHEN** el foco está en la pestaña "Materias" y el usuario pulsa la flecha derecha
- **THEN** se selecciona "Proyectos", recibe el foco y la tarjeta muestra los proyectos

#### Scenario: Tab entra solo a la pestaña activa

- **WHEN** el usuario recorre el tablero con Tab
- **THEN** el foco pasa por la pestaña seleccionada y salta la otra

#### Scenario: Home y End

- **WHEN** el foco está en una pestaña y el usuario pulsa End
- **THEN** se selecciona la última pestaña; con Home, la primera

### Requirement: Fila del tema con acciones separadas

En la página de la materia, cada fila de tema SHALL mostrar sus acciones (estado de aprobación, "Devolver a la práctica", "Renombrar", "Borrar") con espacio entre ellas. En pantallas angostas las acciones SHALL bajar de línea en lugar de pegarse. "Borrar" SHALL quedar separado del resto. "Renombrar" SHALL verse en reposo con el mismo estilo que las demás acciones de su nivel.

#### Scenario: Acciones con espacio

- **WHEN** el usuario ve un tema aprobado en la página de la materia
- **THEN** sus acciones no se tocan entre sí y "Borrar" está apartado de las demás

#### Scenario: Pantalla angosta

- **WHEN** el ancho de la pantalla no alcanza para todas las acciones en una línea
- **THEN** las acciones bajan de línea sin superponerse

### Requirement: Pausar y retomar desde la página de la materia

La página de la materia SHALL ofrecer "Pausar materia" cuando está activa, y "Retomar" cuando está en pausa. Mientras está en pausa, SHALL mostrar el motivo guardado, si hay uno.

#### Scenario: Pausar desde la página

- **WHEN** el usuario pulsa "Pausar materia"
- **THEN** se abre la pregunta "¿por qué la pausas?" con la fecha de fin opcional

#### Scenario: Ver el motivo

- **WHEN** el usuario abre una materia pausada con motivo
- **THEN** la página muestra el motivo y el botón "Retomar"

### Requirement: Avisos del tablero

Debajo de la acción primaria, el hub SHALL mostrar como máximo 3 avisos, cada uno con su enlace: tarjetas reportadas (con su número), notas sin tarjetas (con su número) y, desde las 20:00 y sin plan para mañana, "Planificar mañana". Un aviso sin nada que contar no se muestra.

#### Scenario: Planificar mañana de noche

- **WHEN** son las 21:00 y no existe plan para mañana
- **THEN** el hub muestra el aviso "Planificar mañana"

#### Scenario: De día no aparece

- **WHEN** son las 10:00 y no existe plan para mañana
- **THEN** el hub no muestra el aviso "Planificar mañana"

#### Scenario: Reportadas

- **WHEN** hay 2 tarjetas en el panel de reportadas
- **THEN** el hub muestra un aviso con "2" que lleva al panel

### Requirement: Estudiar un tema desde la página de la materia

Cada fila de tema en la página de la materia SHALL ofrecer "Estudiar", que abre el setup con esa materia y ese tema elegidos, sin arrancar el foco. En un proyecto (Trabajo), abre la apertura del bloque de trabajo con la tarea elegida.

#### Scenario: Estudiar un tema

- **WHEN** el usuario pulsa "Estudiar" en la fila del tema "Chunking"
- **THEN** llega al setup con la materia y "Chunking" elegidos, y el foco no arranca
