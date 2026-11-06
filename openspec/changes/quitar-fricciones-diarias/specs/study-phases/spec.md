## ADDED Requirements

### Requirement: El tamaño de ronda elegido se recuerda

Al armar una ronda, la pantalla SHALL proponer por defecto el último tamaño que el usuario eligió en ese navegador. Si nunca eligió uno, propone 15. Los temas elegidos NO SHALL recordarse: se eligen cada vez.

#### Scenario: Volver a armar una ronda

- **WHEN** el usuario armó una ronda de 10 y vuelve a `/practicar`
- **THEN** el tamaño propuesto es 10
- **AND** ningún tema viene marcado por haberlo elegido la vez anterior

#### Scenario: Primera vez

- **WHEN** el usuario nunca eligió un tamaño en ese navegador
- **THEN** el tamaño propuesto es 15
