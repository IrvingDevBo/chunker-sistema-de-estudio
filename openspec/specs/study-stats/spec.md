# study-stats Specification

## Purpose

Las estadísticas de estudio (hoy, racha, pomodoros del día y de la semana, repasos hechos hoy) se cuentan en el día LOCAL del usuario y no en el día UTC.

## Requirements

### Requirement: Las estadísticas usan el día local

Las estadísticas que cuentan "hoy", "esta semana" o una racha de días SHALL agrupar los eventos por el día local del usuario. Un evento cuenta para el día local en que ocurrió, aunque en UTC ya sea otro día.

#### Scenario: Pomodoro a las 20:00 en UTC-4

- **WHEN** el usuario, en UTC-4, completa un pomodoro a las 20:00 locales (00:00 UTC del día siguiente)
- **THEN** el pomodoro cuenta en "pomodoros de hoy" del día local en que se hizo

#### Scenario: Repasos hechos hoy

- **WHEN** el usuario califica 5 tarjetas entre las 19:00 y las 23:00 locales en UTC-4
- **THEN** "repasos de hoy" muestra 5 durante todo ese día local

#### Scenario: Racha sin cortes falsos

- **WHEN** el usuario estudia todos los días a las 21:00 locales en UTC-4
- **THEN** la racha cuenta un día por cada día local, sin huecos ni días dobles
