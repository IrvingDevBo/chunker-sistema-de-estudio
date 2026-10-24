## ADDED Requirements

### Requirement: Una tecla mantenida no repite el atajo

Los atajos de teclado del repaso SHALL actuar una sola vez por pulsación. La repetición automática que genera una tecla mantenida NO SHALL revelar ni calificar otra vez.

#### Scenario: Mantener pulsada la tecla 3

- **WHEN** la respuesta está revelada y el usuario mantiene pulsada la tecla 3
- **THEN** se califica una sola tarjeta como Bien y la siguiente no se califica sola

#### Scenario: Mantener pulsado Espacio

- **WHEN** la respuesta no está revelada y el usuario mantiene pulsado Espacio
- **THEN** la respuesta se revela una vez y ninguna tecla repetida la califica
