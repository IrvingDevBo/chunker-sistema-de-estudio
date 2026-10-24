# study-session-setup Specification

## Purpose

Define cómo el usuario elige qué estudiar antes de empezar un pomodoro: un único flujo para elegir materia y tema, con atajos a los temas difíciles que muestran su materia y dejan ver cuál quedó elegido.

## Requirements

### Requirement: Atajos de temas difíciles con su materia

Los atajos "Empezar por lo difícil" del formulario de sesión SHALL mostrar, en cada tema, a qué materia pertenece.

#### Scenario: Temas de dos materias

- **WHEN** el formulario ofrece atajos de temas que pertenecen a materias distintas
- **THEN** cada atajo muestra el nombre de su materia junto al tema

### Requirement: El atajo elegido queda marcado

Al elegir un atajo de tema, el formulario SHALL marcar visiblemente ese atajo como elegido y SHALL completar la materia y el tema correspondientes. Si después el usuario cambia la materia o el tema por otro medio, el atajo NO SHALL seguir marcado.

#### Scenario: Elegir un atajo

- **WHEN** el usuario elige el atajo "Árboles AVL"
- **THEN** ese atajo se ve marcado y la materia y el tema quedan completados con Árboles AVL y su materia

#### Scenario: Cambiar el tema después

- **WHEN** con un atajo marcado el usuario elige otro tema en el selector
- **THEN** el atajo deja de verse marcado

### Requirement: Crear un tema nuevo como opción explícita

El formulario SHALL presentar la creación de un tema nuevo como una opción explícita dentro de la elección del tema, no como un campo independiente siempre visible que compite con el selector. Crear el tema SHALL dejarlo elegido para la sesión.

#### Scenario: Crear un tema al preparar la sesión

- **WHEN** el usuario elige crear un tema nuevo, escribe su nombre y lo confirma
- **THEN** el tema se crea en la materia elegida y queda seleccionado para la sesión

#### Scenario: Sin intención de crear

- **WHEN** el usuario solo elige un tema existente
- **THEN** no ve un campo de creación de tema compitiendo con el selector
