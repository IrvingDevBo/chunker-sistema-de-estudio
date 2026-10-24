# Spec Delta

## MODIFIED Requirements

### Requirement: Frontmatter obligatorio del curso

El sistema SHALL exigir `materia`, `tipo` (`Estudio` o `Trabajo`) y, para
`Estudio`, `fecha-estudio` en formato `YYYY-MM-DD`. Un archivo que carezca de un
campo obligatorio, o cuyo `tipo` o `fecha-estudio` sea inválido, SHALL rechazarse
sin escribir nada y reportar el motivo. "Hoy", para decidir si `fecha-estudio` es
futura, SHALL ser el día LOCAL del usuario, no el día UTC.

#### Scenario: Falta un campo obligatorio

- **WHEN** el frontmatter no incluye `materia` o `tipo`
- **THEN** el archivo se rechaza con un motivo que nombra el campo faltante
- **AND** no se crea ninguna materia, tema, nota ni tarjeta

#### Scenario: `fecha-estudio` inválida o ausente en Estudio

- **WHEN** el tipo es `Estudio` y `fecha-estudio` falta o no es una fecha
  `YYYY-MM-DD` válida
- **THEN** el archivo se rechaza con un motivo que nombra la fecha
- **AND** no se crea nada

#### Scenario: `fecha-estudio` en el futuro

- **WHEN** el tipo es `Estudio` y `fecha-estudio` es posterior a hoy
- **THEN** el archivo se rechaza con un motivo (no se puede retrodatar desde el
  futuro)
- **AND** no se crea nada

#### Scenario: `fecha-estudio` de hoy local cuando en UTC ya es mañana

- **WHEN** el usuario, en UTC-4, carga a las 21:00 locales un curso con
  `fecha-estudio` igual a la fecha local de hoy
- **THEN** la fecha se acepta (no es futura en el día local)

#### Scenario: `fecha-estudio` de mañana local cuando en UTC ya es mañana

- **WHEN** el usuario, en UTC-4, carga a las 21:00 locales un curso con
  `fecha-estudio` igual a la fecha local de mañana
- **THEN** el archivo se rechaza por fecha futura
