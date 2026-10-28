# Spec Delta

## MODIFIED Requirements

### Requirement: Estados de los controles reconocibles

Un control deshabilitado SHALL distinguirse claramente de uno habilitado por algo más que una leve transparencia. Una etiqueta de estado (por ejemplo "aprobado") NO SHALL tener la misma apariencia que un botón. Las acciones destructivas SHALL usar una variante visual de peligro, perceptible en reposo (sin requerir hover ni foco para revelarla).

#### Scenario: Botón principal deshabilitado

- **WHEN** el botón principal de un formulario está deshabilitado
- **THEN** se percibe como inactivo y distinto del mismo botón habilitado

#### Scenario: Estado junto a una acción

- **WHEN** un tema muestra su estado "aprobado" junto al botón "Devolver a la práctica"
- **THEN** el estado se lee como información y el botón como acción

#### Scenario: Eliminar una materia

- **WHEN** se muestra la acción de eliminar una materia
- **THEN** usa la variante de peligro

#### Scenario: La acción destructiva se reconoce en reposo

- **WHEN** se muestra un botón de acción destructiva sin que el puntero esté encima ni el foco puesto
- **THEN** ya se percibe como de peligro, sin necesidad de hover ni foco para revelar su variante
