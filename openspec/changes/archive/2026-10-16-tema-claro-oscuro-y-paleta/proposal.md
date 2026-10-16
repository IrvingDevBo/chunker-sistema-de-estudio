# Proposal

## Why

Hoy la paleta de Chunker es un **morado por defecto** (heredado del logo/tecnología), usado en ~38 lugares sin jerarquía, con la identidad de materia reducida a un punto de 14px y un único tema oscuro. Falta un sistema de color **pensado para estudiar**: calmo, con roles claros, que acompañe el ciclo foco/difuso de *Learning How to Learn* y ofrezca modo claro para quien lo prefiera. Esta decisión de producto/diseño ya se exploró y validó con un mockup interactivo.

## What Changes

- **Paleta por roles, acento teal.** El acento pasa de morado a **teal** (oscuro `#0d9488`, claro `#0f766e`) y se **raciona** a la acción principal; el resto de la UI queda neutro. El fondo se **deriva del acento** (lleva un tinte sutil) con una escalera de luz (página → pantalla → caja) para que nada se funda.
- **Modo claro / oscuro con toggle.** Nuevo control de tema en la cabecera (y en login/register). Primera visita: sigue el sistema (`prefers-color-scheme`); después recuerda la elección (localStorage).
- **La fase "sin pantalla" se mantiene NEGRA** en ambos modos (descanso visual, LHTL ficha 1: foco ↔ difuso). Es una decisión deliberada, no un olvido.
- **Estados con dos ajustes:** *información* pasa de celeste `#0ea5e9` a **azul puro `#3b82f6`** (para no confundirse con el teal); *proyecto* deja de ser teal y pasa a **arcilla `#b06a4f`** (separa Trabajo de Estudio sin competir con la acción). *vencido/pendiente/hecho* se conservan.
- **Identidad de materia con presets Okabe-Ito.** El selector de color libre del alta de materia se reemplaza por **7 presets seguros para daltonismo**, renderizados como **filete lateral + tinte suave** (no el punto de 14px). Los colores existentes se **mapean al preset más cercano** al pintarse (sin migración de base de datos).
- **Señal de enfoque ("energizar").** En los momentos de **recuperación activa** (escribir nota, repaso, intercalar, rondas) la pantalla muestra una **cabecera teal con microtexto "🎯 Recuperá de memoria"** y el acento sube a teal vivo; al **revelar/comparar** la respuesta vuelve a la calma. El campo de trabajo queda calmo (señal, no estímulo sostenido). Fundado en testing effect + atención (señal estática y relevante) + Yerkes-Dodson (material complejo → activación baja).
- **Fuera de alcance (a candidato futuro, ya en BACKLOG):** selector de tema/paleta elegible por el usuario con todas las rampas.

## Capabilities

### New Capabilities
- `visual-theme`: sistema de color de la app — paleta por roles con acento teal, modo claro/oscuro con toggle persistente (default por sistema, luego recordado), fase "sin pantalla" siempre oscura, y la señal de enfoque (cabecera teal + acento vivo) en los momentos de recuperación.
- `subject-appearance`: identidad visual de una materia — presets de color Okabe-Ito que reemplazan el color libre, renderizados como filete + tinte, con mapeo de los colores existentes al preset más cercano.

### Modified Capabilities
<!-- Ninguna: las capacidades existentes (subject-study-ui, etc.) no describen color ni tema; este cambio no altera sus requisitos. -->

## Impact

- **Solo frontend.** No toca API, backend ni base de datos: el tema vive en CSS + localStorage; el color de materia se mapea a preset en el render (el campo `Subject.Color` sigue igual).
- **CSS:** `frontend/src/index.css` — tokens en `:root` (recolor a teal), bloque de tema claro (contrato de 3 estados del selector de tema), clases de "energizar", `--black` intacto para "sin pantalla".
- **Componente nuevo + estado de tema:** un `ThemeToggle` + contexto/persistencia de tema, montado en la cabecera de las páginas protegidas y en login/register (cada página hoy dibuja su propio `<header class="topbar">`).
- **Identidad de materia:** formulario de alta (`DashboardPage`) pasa de `<input type="color">` a presets; render de filete + tinte en las ~6 pantallas que hoy pintan el punto (`DashboardPage`, `SubjectPage`, `ReviewPage`, `RoundsPage`, `InterleavePage`, `LibraryPage`).
- **Señal de enfoque:** se aplica en `StudyPage` (escribir nota), `ReviewPage` e `InterleavePage` (fase pregunta), `RoundsPage` (escribir respuesta antes de revelar).
- **Riesgo a cuidar:** contraste WCAG AA de cada par texto/fondo en los DOS temas (el teal claro debe oscurecerse para texto blanco en botones); se verifica en el apply.
