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
menos urgente (vencido antes que aTiempo antes que opcional). La urgencia SHALL
usarse solo para ordenar: NO SHALL mostrarse como alerta ni badge de color que
sugiera obligación. Una materia "opcional" SHALL permanecer visible en la lista,
nunca oculta.

#### Scenario: Materias ordenadas por urgencia

- **WHEN** el hub lista materias con urgencias vencido, aTiempo y opcional
- **THEN** las de urgencia vencido aparecen antes que las aTiempo, y estas antes
  que las opcionales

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
