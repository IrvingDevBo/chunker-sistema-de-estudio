# study-phases Specification

## Purpose
Define el modelo de dos fases del estudio y la frontera entre ellas: una fase de
práctica donde se responden y se mejoran las tarjetas sin tocar el calendario, y
una fase de repaso espaciado donde vuelven las tarjetas ya aprobadas en el momento
que el algoritmo calcula. El paso de una fase a la otra es la aprobación explícita
del usuario, que se ejerce sobre un tema y alcanza a sus tarjetas.

## Requirements

### Requirement: Las dos fases del estudio están nombradas y separadas

El sistema SHALL presentar la práctica y el repaso espaciado como dos fases con
nombres propios y distintos: **"Practicar y mejorar tarjetas"** para la fase de
práctica y **"Repaso espaciado"** para la fase de retención. Ningún nombre visible
SHALL referirse a una de las dos fases con un término que también designe a la
otra.

#### Scenario: Entrar a la fase de práctica

- **WHEN** el usuario entra a la fase de práctica
- **THEN** la vista se identifica como "Practicar y mejorar tarjetas"

#### Scenario: Entrar a la fase de repaso

- **WHEN** el usuario entra a la fase de retención
- **THEN** la vista se identifica como "Repaso espaciado"

### Requirement: Cada fase declara su propósito al entrar

Cada una de las dos fases SHALL mostrar, al entrar, un texto que declare qué se
hace ahí, qué NO se hace ahí, y cómo se relaciona con la otra fase. El texto de la
práctica SHALL aclarar que practicar no mueve el calendario del repaso. El texto
del repaso espaciado SHALL aclarar que solo trae tarjetas ya aprobadas y que el
sistema elige cuáles tocan.

#### Scenario: Propósito de la práctica

- **WHEN** el usuario entra a la fase de práctica
- **THEN** ve un texto que explica que ahí se responden y se mejoran las tarjetas
- **AND** que practicar no altera el calendario del repaso espaciado

#### Scenario: Propósito del repaso espaciado

- **WHEN** el usuario entra al repaso espaciado
- **THEN** ve un texto que explica que ahí vuelven las tarjetas ya aprobadas
- **AND** que el sistema decide cuáles tocan hoy

### Requirement: La práctica no altera la agenda de repaso

Responder, acertar o fallar una tarjeta durante la fase de práctica NO SHALL
modificar la agenda de repaso de esa tarjeta ni agregar entradas al historial que
alimenta el algoritmo de espaciado. La práctica SHALL poder repetirse el mismo día
tantas veces como el usuario quiera sin consecuencias sobre el calendario.

#### Scenario: Fallar en la práctica no adelanta el repaso

- **WHEN** el usuario falla una tarjeta durante la práctica
- **THEN** el próximo repaso de esa tarjeta queda igual que antes de la práctica

#### Scenario: Acertar en la práctica no alarga el intervalo

- **WHEN** el usuario acierta una tarjeta durante la práctica
- **THEN** el intervalo y el próximo repaso de esa tarjeta quedan igual que antes

#### Scenario: Practicar el mismo tema dos veces en un día

- **WHEN** el usuario practica el mismo tema dos veces en el mismo día
- **THEN** ninguna de las dos prácticas modifica la agenda de sus tarjetas

### Requirement: La aprobación es un estado de la tarjeta

Cada tarjeta SHALL tener un estado que distingue "en práctica" de "aprobada". Una
tarjeta recién creada SHALL nacer en práctica, sin importar el estado de las demás
tarjetas de su tema ni de su nota. Así una tarjeta nueva nunca entra a la fase de
retención sin haber pasado por la práctica.

#### Scenario: Tarjeta nueva nace en práctica

- **WHEN** se crea una tarjeta
- **THEN** la tarjeta queda en práctica

#### Scenario: Tarjeta nueva en un tema ya aprobado

- **WHEN** se agregan tarjetas nuevas a un tema cuyas tarjetas anteriores ya
  estaban aprobadas
- **THEN** las tarjetas nuevas quedan en práctica
- **AND** las anteriores siguen aprobadas

#### Scenario: Tarjeta importada nace en práctica

- **WHEN** se importa un lote de tarjetas
- **THEN** todas las tarjetas importadas quedan en práctica

### Requirement: Aprobar un tema aprueba sus tarjetas en práctica

El usuario SHALL poder aprobar un tema, lo que aprueba todas las tarjetas de ese
tema que estaban en práctica. La aprobación SHALL ser una acción manual; el
sistema NO SHALL aprobar por su cuenta a partir de aciertos, conteos ni ningún
otro automatismo.

#### Scenario: Aprobar un tema

- **WHEN** el usuario aprueba un tema con cinco tarjetas en práctica
- **THEN** las cinco tarjetas quedan aprobadas
- **AND** se registra la fecha de la aprobación

#### Scenario: El sistema no aprueba solo

- **WHEN** el usuario acierta todas las tarjetas de un tema varias veces en la
  práctica
- **THEN** las tarjetas siguen en práctica hasta que el usuario apruebe el tema

### Requirement: El tema muestra cuántas tarjetas tiene en práctica

El tema SHALL exponer cuántas de sus tarjetas están en práctica, para que el
usuario vea que hay material sin aprobar y pueda aprobarlo. Un tema con tarjetas
aprobadas y tarjetas en práctica a la vez SHALL reportar solo las que están en
práctica.

#### Scenario: Tema con tarjetas mezcladas

- **WHEN** un tema tiene ocho tarjetas aprobadas y tres en práctica
- **THEN** el tema reporta tres tarjetas en práctica

#### Scenario: Tema enteramente aprobado

- **WHEN** todas las tarjetas de un tema están aprobadas
- **THEN** el tema reporta cero tarjetas en práctica

### Requirement: Aprobar ancla el primer repaso a la fecha de aprobación

Al aprobar, las tarjetas que todavía NO tienen historial de repaso SHALL quedar
agendadas a partir de la fecha de aprobación, no de la fecha en que se crearon.
Las tarjetas que YA tienen historial SHALL conservar su agenda intacta. La
resiembra NO SHALL fabricar calificaciones previas.

#### Scenario: Tarjeta sin historial se resiembra

- **WHEN** se aprueba un tema cuya tarjeta se creó tres semanas antes y nunca fue
  repasada
- **THEN** el próximo repaso de esa tarjeta se cuenta desde la fecha de aprobación
- **AND** la tarjeta no queda con tres semanas de atraso

#### Scenario: Tarjeta con historial conserva su agenda

- **WHEN** se aprueba un tema que contiene una tarjeta ya repasada antes
- **THEN** el intervalo, el factor de facilidad y el próximo repaso de esa tarjeta
  quedan sin cambios

#### Scenario: La resiembra no inventa aciertos

- **WHEN** se aprueba un tema y se resiembran sus tarjetas
- **THEN** esas tarjetas siguen sin calificaciones registradas en su historial

### Requirement: La aprobación se puede revertir

El usuario SHALL poder devolver un tema a la práctica. Hacerlo SHALL poner en
práctica sus tarjetas aprobadas, y NO SHALL borrar su agenda de repaso ni su
historial de calificaciones.

#### Scenario: Devolver un tema a la práctica

- **WHEN** el usuario devuelve un tema a la práctica
- **THEN** sus tarjetas quedan en práctica
- **AND** dejan de aparecer en el repaso espaciado

#### Scenario: Devolver a la práctica conserva el progreso

- **WHEN** el usuario devuelve a la práctica un tema cuyas tarjetas ya fueron
  repasadas
- **THEN** el intervalo, el factor de facilidad y el historial de esas tarjetas se
  conservan

### Requirement: Las tarjetas que ya existían quedan aprobadas

Las tarjetas que existen antes de este cambio SHALL quedar aprobadas. Muchas
llevan historial de repaso real, así que ponerlas en práctica las sacaría del
repaso y perdería ese estado. El usuario SHALL poder devolver a la práctica los
temas que considere que no estaban listos.

#### Scenario: El repaso no se vacía al aplicar el cambio

- **WHEN** se aplica este cambio sobre una base con tarjetas ya agendadas
- **THEN** esas tarjetas siguen apareciendo en el repaso espaciado
- **AND** su intervalo, factor de facilidad e historial quedan sin cambios

### Requirement: El próximo repaso de una tarjeta es visible

Después de calificar una tarjeta en el repaso espaciado, el sistema SHALL mostrar
cuándo vuelve esa tarjeta. Las listas de tarjetas de una nota SHALL mostrar el
próximo repaso de cada tarjeta aprobada, e indicar las que están en práctica.

#### Scenario: Ver el próximo repaso al calificar

- **WHEN** el usuario califica una tarjeta en el repaso espaciado
- **THEN** ve cuándo vuelve esa tarjeta

#### Scenario: Ver el próximo repaso en la lista de una nota

- **WHEN** el usuario mira las tarjetas aprobadas de una nota
- **THEN** cada tarjeta muestra su próximo repaso

#### Scenario: Tarjeta en práctica dentro de la lista

- **WHEN** el usuario mira una nota que tiene tarjetas en práctica
- **THEN** esas tarjetas se indican como en práctica, sin fecha de repaso

### Requirement: Estado de cada tema al armar una ronda

Al elegir temas para una ronda de práctica, cada tema SHALL mostrar si está en práctica (y cuántas tarjetas tiene en práctica) o aprobado, para que el usuario sepa qué está practicando.

#### Scenario: Elegir entre temas aprobados y en práctica

- **WHEN** el usuario arma una ronda y hay un tema aprobado y otro con 2 tarjetas en práctica
- **THEN** el primero se muestra como aprobado y el segundo como "2 en práctica"

### Requirement: Aviso cuando la ronda pedida supera las tarjetas disponibles

Si el tamaño de ronda elegido es mayor que la cantidad de tarjetas disponibles en los temas elegidos, la pantalla SHALL avisar cuántas preguntas tendrá realmente la ronda antes de empezarla, y el botón para empezarla SHALL indicar ese número real. El botón NO SHALL deshabilitarse por esa diferencia, porque una ronda más corta es válida.

#### Scenario: Pedir 15 preguntas con 3 tarjetas

- **WHEN** el usuario elige un tema con 3 tarjetas y un tamaño de 15 preguntas
- **THEN** la pantalla avisa que la ronda tendrá 3 preguntas

#### Scenario: El botón dice el tamaño real

- **WHEN** el usuario elige un tema con 3 tarjetas y un tamaño de 15 preguntas
- **THEN** el botón para empezar indica que la ronda tendrá 3 preguntas y sigue habilitado

### Requirement: El tamaño de ronda elegido se recuerda

Al armar una ronda, la pantalla SHALL proponer por defecto el último tamaño que el usuario eligió en ese navegador. Si nunca eligió uno, propone 15. Los temas elegidos NO SHALL recordarse: se eligen cada vez.

#### Scenario: Volver a armar una ronda

- **WHEN** el usuario armó una ronda de 10 y vuelve a `/practicar`
- **THEN** el tamaño propuesto es 10
- **AND** ningún tema viene marcado por haberlo elegido la vez anterior

#### Scenario: Primera vez

- **WHEN** el usuario nunca eligió un tamaño en ese navegador
- **THEN** el tamaño propuesto es 15

### Requirement: "No me acuerdo" en la práctica

Mientras una tarjeta de la práctica espera respuesta, la UI SHALL ofrecer "No me acuerdo". Pulsarlo revela la respuesta oficial y marca la tarjeta como fallada en un solo paso, sin exigir texto. Junto a la opción SHALL verse un microtexto que diga que intentar y fallar también ayuda a fijar. Como toda práctica, no toca la agenda de repaso.

#### Scenario: Rendirse en un paso

- **WHEN** el usuario pulsa "No me acuerdo" con el campo de respuesta vacío
- **THEN** se muestra la respuesta oficial
- **AND** la tarjeta queda marcada como fallada en esa ronda

#### Scenario: Cuenta para el mapa

- **WHEN** el usuario usa "No me acuerdo" en una tarjeta sin fallas previas
- **THEN** la tarjeta queda con nivel "Fallada 1"

#### Scenario: Microtexto visible

- **WHEN** se muestra una tarjeta esperando respuesta
- **THEN** junto a "No me acuerdo" se lee que intentar y fallar también ayuda a fijar
