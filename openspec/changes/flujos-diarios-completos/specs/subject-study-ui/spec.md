# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
