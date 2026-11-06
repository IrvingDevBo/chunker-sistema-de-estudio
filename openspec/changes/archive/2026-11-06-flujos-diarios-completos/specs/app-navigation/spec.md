# Spec Delta

## MODIFIED Requirements

### Requirement: Secciones secundarias en un menú "Más"

Las secciones que no son principales SHALL estar accesibles desde un menú "Más" de la barra común, sin ocupar espacio de primer nivel, agrupadas en tres bloques con encabezado: Contenido (Bancos, Importar, Videos), Seguimiento (Planificar, Métricas, Puente) y Sistema (Metodología, Ajustes). El menú no incluye Intercalar.

#### Scenario: Abrir una sección secundaria

- **WHEN** el usuario abre el menú "Más" y elige "Métricas"
- **THEN** llega a la página de Métricas

#### Scenario: Bloques con encabezado

- **WHEN** el usuario abre el menú "Más"
- **THEN** ve los encabezados Contenido, Seguimiento y Sistema, cada uno con sus secciones, y ningún ítem "Intercalar"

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

## ADDED Requirements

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
