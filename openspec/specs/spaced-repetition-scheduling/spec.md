# spaced-repetition-scheduling Specification

## Purpose

Reglas del agendador de repaso espaciado (SM-2 por tarjeta) que este change fija: cómo crece el intervalo con "Difícil" y cómo se interpretan las calificaciones recibidas como texto.

## Requirements

### Requirement: "Difícil" crece al menos un día

Al calificar "Difícil", el intervalo nuevo SHALL ser el mayor entre el intervalo anterior ×1.2 (redondeado) y el intervalo anterior + 1 día, con un mínimo de 1 día. La progresión sostenida queda 1 → 2 → 3 → … → 8 → 10 → 12. Las demás calificaciones no cambian.

#### Scenario: Difícil desde intervalo 1

- **WHEN** una tarjeta con intervalo 1 se califica "Difícil"
- **THEN** su nuevo intervalo es 2 días

#### Scenario: Difícil desde intervalo 8

- **WHEN** una tarjeta con intervalo 8 se califica "Difícil"
- **THEN** su nuevo intervalo es 10 días

#### Scenario: Difícil desde una tarjeta nueva

- **WHEN** una tarjeta con intervalo 0 se califica "Difícil"
- **THEN** su nuevo intervalo es 1 día

### Requirement: Las calificaciones en texto no distinguen mayúsculas

Al interpretar una calificación recibida como texto (`otraVez`, `dificil`, `bien`, `facil`), el sistema SHALL ignorar mayúsculas y espacios alrededor. Un texto que no corresponde a ninguna calificación sigue siendo inválido.

#### Scenario: Calificación con otra capitalización

- **WHEN** se recibe la calificación `"Bien"` o `" OTRAVEZ "`
- **THEN** se interpreta como "bien" u "otra vez" respectivamente

#### Scenario: Calificación desconocida

- **WHEN** se recibe la calificación `"regular"`
- **THEN** se rechaza como inválida
