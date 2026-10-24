# Spec Delta

## ADDED Requirements

### Requirement: Guardar una mezcla de temas

El sistema SHALL permitir guardar con nombre una mezcla de TEMAS, que pueden venir de materias distintas, además de las mezclas de materias. Al usarla, la cola de repaso espaciado SHALL filtrarse solo por esos temas. Una mezcla es de materias o de temas, no de ambos.

#### Scenario: Crear una mezcla de temas de dos materias

- **WHEN** el usuario guarda la mezcla "Concurrencia" con 2 temas de "C#" y 1 de "Sistemas operativos"
- **THEN** la mezcla queda disponible
- **AND** al usarla, la cola trae solo las tarjetas vencidas y aprobadas de esos 3 temas

#### Scenario: Mezcla vacía

- **WHEN** el usuario intenta guardar una mezcla sin temas ni materias
- **THEN** el sistema la rechaza con un motivo

#### Scenario: Tema borrado de una mezcla

- **WHEN** se borra un tema que formaba parte de una mezcla de temas
- **THEN** la mezcla deja de incluirlo y sigue funcionando con los temas restantes

### Requirement: Listar mezclas de temas

Al listar las mezclas, cada mezcla de temas SHALL mostrar su nombre y sus temas con la materia de cada uno. Borrarla NO SHALL afectar los temas, sus tarjetas ni su agenda.

#### Scenario: Ver una mezcla de temas

- **WHEN** el usuario abre sus mezclas
- **THEN** la mezcla "Concurrencia" muestra cada tema con el nombre de su materia
