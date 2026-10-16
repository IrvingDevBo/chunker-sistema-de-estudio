# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante: el CSS está **ya tokenizado** (los ~20 colores viven en `:root` de `frontend/src/index.css`; los acentos se usan como `var(--accent)` en ~38 reglas), hay **un solo tema oscuro** (sin `prefers-color-scheme` ni `data-theme`), la fase "sin pantalla" usa `.overlay-descanso { background: var(--black) /* #000 */ }`, cada página dibuja su propio `<header class="topbar">`, y `Subject.Color` se elige hoy con `<input type="color">` (hex libre) y se pinta como punto de 14px (`.subject-color`). No hay backend que tocar: el color de materia es un dato que ya existe y el tema es presentación + preferencia local.

## Goals / Non-Goals

**Goals:**
- Recolorear a teal **editando tokens**, sin tocar los ~38 `var(--accent)`.
- Soportar claro/oscuro con el contrato de 3 estados de tema, sin "flash" del tema equivocado al cargar.
- Mantener "sin pantalla" negro en ambos temas.
- Dar identidad de materia (filete + tinte, presets) sin migrar datos ni tocar el backend.
- Señal de enfoque coherente en las 4 pantallas de recuperación.

**Non-Goals:**
- Selector de tema/paleta elegible por el usuario (candidato futuro en BACKLOG).
- Varianza de luz por pantalla más allá de la señal de enfoque ("color según el momento" general queda fuera).
- Cambios de API/BD/entidades. `Subject.Color` no cambia de forma ni se migra.
- Tema claro para la fase "sin pantalla".

## Decisions

- **Tema por tokens + atributo `data-theme` en `<html>`.** Oscuro en `:root`; claro bajo `prefers-color-scheme` y `[data-theme="light"]`, siguiendo el contrato de 3 estados (sistema / claro explícito / oscuro explícito). Alternativa descartada: clases por componente (no escala a 38 usos).
- **Persistencia y anti-flash.** La preferencia vive en `localStorage`; en primera visita se usa `prefers-color-scheme`. Para evitar el flash del tema equivocado, un **script mínimo en `index.html` (antes del render)** lee `localStorage`/`matchMedia` y fija `data-theme` en `<html>`. El estado de React (contexto de tema) solo refleja y actualiza ese atributo. Alternativa descartada: fijarlo recién en `main.tsx`/efecto (produce flash).
- **`ThemeToggle` como componente reutilizable** montado en el `topbar` de cada página protegida y en la cabecera de login/register. Alternativa descartada: un botón flotante global único (menos coherente con la cabecera existente y tapa contenido).
- **Color de materia: mapeo a preset en el RENDER, sin migración.** Un helper mapea cualquier `Subject.Color` al preset Okabe-Ito más cercano (distancia en RGB) al pintarlo; las materias nuevas guardan directamente un hex de preset. Alternativa descartada: migración de BD (cambia backend, es irreversible y no aporta — el mapeo en render es suficiente y reversible).
- **"Sin pantalla" queda negro** dejando `--black` sin redefinir en el bloque claro. Es la forma más simple y robusta de honrar la ficha 1.
- **Señal de enfoque atada al SUB-ESTADO de recuperación**, no a la ruta entera: en `StudyPage` al escribir la nota; en `ReviewPage`/`InterleavePage` mientras la respuesta no está revelada; en `RoundsPage` mientras se escribe la respuesta (antes de revelar). Se implementa con el acento vivo + una cabecera teal estática. Fundamento en `proposal.md` (testing effect, atención, Yerkes-Dodson).

## Risks / Trade-offs

- **Flash de tema al cargar (FOUC)** → script pre-render en `index.html` que fija `data-theme` antes del primer pintado.
- **Contraste AA del teal en claro** (teal medio + texto blanco puede no pasar) → usar `#0f766e` como acento claro y verificar cada par texto/fondo en el apply; oscurecer el teal del botón si hace falta.
- **Habituación de la señal de enfoque** si se usa de más → se limita a 4 pantallas (minoría frente a ~10 calmas), preservando el contraste; señal estática, no animada.
- **`color-mix()` para derivar el fondo del acento** → soportado en navegadores modernos; Chunker es local y de un solo usuario en navegador actual, así que es aceptable sin fallback. Si se quisiera blindar, se pueden precomputar los fondos como tokens.
- **Mapeo al preset más cercano puede elegir un match discutible** para un hex raro → aceptable; los 7 presets cubren el espectro y es solo para materias viejas.

## Migration Plan

Sin migración de datos ni despliegue especial (frontend). Reversible: quitar el bloque de tema claro y el toggle vuelve todo al oscuro actual. El `localStorage` del tema es descartable.
