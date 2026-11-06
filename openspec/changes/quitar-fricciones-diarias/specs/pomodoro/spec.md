## ADDED Requirements

### Requirement: La salida de emergencia no se confunde con terminar el foco

En la pantalla de foco, la salida de emergencia que deja el bloque pendiente de cierre SHALL llamarse "Interrumpir", y ningún otro control de esa pantalla SHALL compartir con ella la palabra "Terminar". Mantiene su estilo discreto y su confirmación antes de actuar.

#### Scenario: Foco en cronómetro

- **WHEN** el usuario está en el foco en modo cronómetro
- **THEN** ve "Terminar foco" como salida normal y "Interrumpir" como salida de emergencia
- **AND** solo un control contiene la palabra "Terminar"

#### Scenario: Interrumpir pide confirmación

- **WHEN** el usuario pulsa "Interrumpir"
- **THEN** se le pide confirmar antes de dejar el bloque pendiente de cierre
