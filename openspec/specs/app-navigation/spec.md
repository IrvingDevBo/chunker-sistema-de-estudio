# app-navigation Specification

## Purpose

Define la navegación común entre las páginas autenticadas de Chunker: qué secciones son de primer nivel, dónde viven las secundarias, cómo se marca la sección actual y cuándo la navegación se retira para no distraer del estudio.

## Requirements

### Requirement: Barra de navegación común en las páginas autenticadas

Toda página autenticada SHALL mostrar la misma barra de navegación, con acceso directo a las secciones principales Estudiar, Repasar, Practicar y Biblioteca, además del tablero (inicio), el alternador de tema y cerrar sesión. Ninguna página autenticada SHALL dibujar una cabecera de navegación propia distinta de esa barra.

#### Scenario: La barra aparece en una página secundaria

- **WHEN** el usuario abre una página autenticada como Bancos o Métricas
- **THEN** ve la barra común con Estudiar, Repasar, Practicar y Biblioteca

#### Scenario: Volver al tablero desde cualquier página

- **WHEN** el usuario está en cualquier página autenticada fuera del pomodoro y elige ir al inicio desde la barra
- **THEN** llega al tablero

### Requirement: Secciones secundarias en un menú "Más"

Las secciones que no son principales (Bancos, Métricas, Planificar, Intercalar, Importar, Videos, Puente, Metodología y Ajustes) SHALL estar accesibles desde un menú "Más" de la barra común, sin ocupar espacio de primer nivel.

#### Scenario: Abrir una sección secundaria

- **WHEN** el usuario abre el menú "Más" y elige "Métricas"
- **THEN** llega a la página de Métricas

### Requirement: Sección activa visible

La barra SHALL indicar cuál es la sección en la que está el usuario, de forma perceptible sin depender solo del color.

#### Scenario: Estar en la Biblioteca

- **WHEN** el usuario está en la Biblioteca
- **THEN** la entrada "Biblioteca" de la barra se muestra como activa

#### Scenario: Estar en una sección del menú "Más"

- **WHEN** el usuario está en una sección del menú "Más"
- **THEN** la barra indica que la sección activa está dentro de "Más"

### Requirement: Sin navegación durante el ciclo de estudio

Mientras un pomodoro está en curso (foco, notas, sin pantalla o cierre), la barra de navegación NO SHALL mostrarse, para no ofrecer distracciones durante el foco ni durante el modo difuso. En el formulario de preparación de la sesión, la barra SHALL mostrarse.

#### Scenario: Entrar a la fase de foco

- **WHEN** el usuario empieza un pomodoro y entra a la fase de foco
- **THEN** la barra de navegación no se muestra

#### Scenario: Fase sin pantalla

- **WHEN** el ciclo pasa a la fase "sin pantalla"
- **THEN** la barra de navegación sigue sin mostrarse

#### Scenario: Preparando la sesión

- **WHEN** el usuario está en el formulario para preparar una sesión de estudio
- **THEN** la barra de navegación se muestra

#### Scenario: Al terminar o cancelar el ciclo

- **WHEN** el usuario cancela la sesión o termina el cierre del pomodoro
- **THEN** la barra de navegación vuelve a mostrarse
