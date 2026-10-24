# Spec Delta

## ADDED Requirements

### Requirement: Cancelar el foco cierra el pomodoro en el servidor

Cancelar el foco de un pomodoro en curso SHALL marcarlo como cancelado en el servidor antes de limpiar el estado local. Un pomodoro cancelado NO SHALL contar como completado ni como pendiente de cierre, y NO SHALL impedir empezar uno nuevo. Si el servidor no responde, la UI SHALL avisar y conservar el estado local para reintentar.

#### Scenario: Cancelar y volver a estudiar

- **WHEN** el usuario cancela el foco y vuelve a `/estudiar`
- **THEN** no aparece "pomodoro en curso en otro dispositivo" y puede empezar uno nuevo

#### Scenario: El cancelado no suma

- **WHEN** el usuario cancela un pomodoro
- **THEN** no cuenta en "pomodoros de hoy" ni queda pendiente de cierre

#### Scenario: Cancelar un pomodoro ya cerrado

- **WHEN** se pide cancelar un pomodoro ya completado o ya cancelado
- **THEN** el servidor rechaza el pedido y el pomodoro conserva su estado

#### Scenario: Falla de red al cancelar

- **WHEN** el servidor no responde al cancelar
- **THEN** la UI avisa que no se pudo cancelar y no borra el estado local
