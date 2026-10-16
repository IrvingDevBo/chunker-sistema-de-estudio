# Spec Delta

## ADDED Requirements

### Requirement: Último tema estudiado por materia

La materia SHALL exponer el nombre (y el identificador) del tema del pomodoro más
reciente registrado en ella —el mismo pomodoro que define la última actividad—.
Si la materia nunca tuvo un pomodoro, el último tema SHALL ser nulo. Este dato
permite sugerir "dónde lo dejó" el usuario; NO altera la agenda de repaso de
ninguna tarjeta ni obliga a elegir ese tema.

#### Scenario: Materia con pomodoros en distintos temas

- **WHEN** una materia tuvo su pomodoro más reciente en el tema "Hooks"
- **THEN** su último tema es "Hooks" (el tema de ese pomodoro más reciente)

#### Scenario: Materia sin pomodoros

- **WHEN** una materia nunca tuvo un pomodoro
- **THEN** su último tema es nulo (sin error)

#### Scenario: Coherencia con la última actividad

- **WHEN** se piden la última actividad y el último tema de una materia
- **THEN** ambos provienen del mismo pomodoro: el de `StartedAt` más reciente
