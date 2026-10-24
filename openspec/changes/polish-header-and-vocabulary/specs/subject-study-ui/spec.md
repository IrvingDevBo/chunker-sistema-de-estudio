## ADDED Requirements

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
