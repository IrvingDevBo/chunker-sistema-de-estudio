# Spec Delta

## ADDED Requirements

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
