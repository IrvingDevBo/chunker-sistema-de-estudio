# Spec Delta

## ADDED Requirements

### Requirement: Deshacer la última calificación

Tras calificar una tarjeta en el repaso, la UI SHALL ofrecer "Deshacer" durante 5 segundos. Deshacer SHALL eliminar esa calificación del historial, devolver la agenda de la tarjeta exactamente al estado previo y volver a mostrar esa tarjeta. Solo se puede deshacer la última calificación; al calificar otra o al pasar el plazo, la opción desaparece.

#### Scenario: Deshacer dentro del plazo

- **WHEN** el usuario califica "Fácil" por error y pulsa "Deshacer" antes de 5 segundos
- **THEN** la calificación desaparece del historial de la tarjeta
- **AND** su próxima fecha de repaso, intervalo, facilidad y repeticiones vuelven a los valores previos
- **AND** la tarjeta se vuelve a mostrar para calificarla

#### Scenario: El plazo vence

- **WHEN** pasan 5 segundos desde la calificación
- **THEN** la opción "Deshacer" ya no está disponible

#### Scenario: Solo la última

- **WHEN** el usuario califica dos tarjetas seguidas
- **THEN** solo puede deshacer la segunda

### Requirement: Pantalla final del repaso

Al terminar la cola, el repaso SHALL mostrar la pantalla final común con cuántas tarjetas se repasaron y cuántas recibieron "Otra vez". Si hubo "Otra vez" o marcas "revisar", la acción principal SHALL ser "Revisar con IA" sobre esas tarjetas; si no, SHALL ser la acción principal que el tablero propondría en ese momento.

#### Scenario: Con tarjetas falladas

- **WHEN** el usuario termina un repaso de 12 tarjetas con 3 "Otra vez"
- **THEN** la pantalla final dice que repasó 12 y que 3 fueron "Otra vez"
- **AND** la acción principal es "Revisar con IA" sobre esas 3

#### Scenario: Sin fallas

- **WHEN** el usuario termina un repaso sin "Otra vez" ni marcas, y tiene un plan de hoy con un tema pendiente
- **THEN** la acción principal es estudiar ese tema

### Requirement: Repaso sin tarjetas vencidas

Cuando no hay tarjetas que repasar, el repaso SHALL indicar cuándo vence la próxima tarjeta (fecha y cuántas vencen ese día) y ofrecer "Ir a Practicar" como acción principal. Si no existe ninguna tarjeta agendada, SHALL decirlo sin inventar una fecha.

#### Scenario: Nada vence hoy

- **WHEN** el usuario abre el repaso sin tarjetas vencidas y el jueves vencen 5
- **THEN** ve "Nada vence hoy · próximo: jueves (5)"
- **AND** la acción principal lleva a Practicar

#### Scenario: Sin agenda

- **WHEN** el usuario no tiene ninguna tarjeta aprobada
- **THEN** el repaso dice que no hay tarjetas agendadas y ofrece ir a Practicar

### Requirement: Adelantar tarjetas es una excepción advertida

La opción de repasar tarjetas que aún no vencen SHALL mostrarse como enlace pequeño, nunca como acción principal, y SHALL ir acompañada de la advertencia de que adelantar acorta el beneficio del espaciado y conviene solo si no se podrá repasar a tiempo.

#### Scenario: El adelanto no compite con la acción principal

- **WHEN** el usuario termina la cola de hoy y hay tarjetas que vencen mañana
- **THEN** "Seguir con las de mañana" aparece como enlace pequeño con su advertencia
- **AND** la acción principal es otra
