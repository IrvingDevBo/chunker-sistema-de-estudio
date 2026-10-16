# Tasks

## 1. Paleta teal y estados (base oscuro)

- [x] 1.1 Recolorear los tokens de `:root` en `frontend/src/index.css` a la paleta teal: `--accent` a `#0d9488` (+ `--accent-hover`, `--accent-soft`, `--accent-line` derivados), y los estados a vencido `#ef4444`, pendiente `#f59e0b`, hecho `#22c55e`, **informaciÃ³n `#3b82f6`** (antes celeste) y **proyecto `#b06a4f`** (antes teal). Verificar en navegador que el acento aparece solo en acciÃ³n/enlaces y que info ya no es celeste.
- [x] 1.2 Hacer que el fondo se derive del acento con escalera de luz (pÃ¡gina â†’ tarjeta â†’ caja) y dejar `--black` intacto. Verificar en navegador que las cajas no se funden y que la fase "sin pantalla" sigue negra.

## 2. Modo claro, alternador y persistencia

- [x] 2.1 (ROJO) Escribir el test de la lÃ³gica de tema inicial: sin preferencia guardada usa `prefers-color-scheme`; con preferencia guardada la respeta. El test debe fallar antes de implementar.
- [x] 2.2 Implementar esa lÃ³gica + el script anti-flash en `index.html` que fija `data-theme` en `<html>` antes del render. Verificar que el test 2.1 pasa y que al recargar NO hay flash del tema equivocado.
- [x] 2.3 Agregar el bloque de tema claro en `index.css` siguiendo el contrato de 3 estados (sistema / `[data-theme="light"]` / `[data-theme="dark"]`): acento claro `#0f766e`, bases claras, estados en sus variantes oscuras legibles. Verificar en navegador que el tema claro se ve coherente.
- [x] 2.4 (ROJOâ†’VERDE) Test del `ThemeToggle` (cambia `data-theme` y persiste en `localStorage`) y luego implementarlo; montarlo en el `topbar` de las pÃ¡ginas protegidas y en la cabecera de login/register. Verificar que el test pasa y que el toggle funciona en login y en una pÃ¡gina protegida.

## 3. Identidad de materia (presets Okabe-Ito)

- [x] 3.1 (ROJO) Test del helper "preset mÃ¡s cercano": un color igual a un preset devuelve ese preset; un hex arbitrario devuelve el preset Okabe-Ito mÃ¡s cercano. Debe fallar antes de implementar.
- [x] 3.2 Implementar el helper (7 presets Okabe-Ito + distancia en RGB). Verificar que el test 3.1 pasa.
- [x] 3.3 Reemplazar el `<input type="color">` del alta/ediciÃ³n de materia (`DashboardPage`) por la elecciÃ³n entre los 7 presets. Verificar en navegador que solo se puede elegir un preset.
- [x] 3.4 Renderizar el color de materia como filete lateral + tinte suave (reemplazando el punto de 14px) en las pantallas que hoy lo pintan (`DashboardPage`, `SubjectPage`, `ReviewPage`, `RoundsPage`, `InterleavePage`, `LibraryPage`), aplicando el helper 3.2 para las materias con color viejo. Verificar en navegador con una materia de color antiguo que se pinta con el preset mÃ¡s cercano.

## 4. SeÃ±al de enfoque (energizar)

- [x] 4.1 Agregar en `index.css` los estilos de "energizar" (cabecera teal estÃ¡tica + acento teal vivo, adaptados a cada modo; campo calmo). Verificar en navegador que no hay animaciÃ³n/parpadeo.
- [x] 4.2 (ROJO) Test de que la seÃ±al de enfoque estÃ¡ presente en el sub-estado de recuperaciÃ³n y ausente al revelar (p. ej. `ReviewPage`: visible con la pregunta, oculta tras "Mostrar respuesta"). Debe fallar antes de implementar.
- [x] 4.3 Aplicar la seÃ±al en los cuatro momentos: `StudyPage` (escribir nota), `ReviewPage` e `InterleavePage` (fase pregunta, antes de revelar) y `RoundsPage` (escribir la respuesta, antes de revelar). Verificar que el test 4.2 pasa y, en navegador, que aparece al recuperar y desaparece al revelar.

## 5. VerificaciÃ³n integral y accesibilidad

- [x] 5.1 Verificar contraste WCAG AA de los pares texto/fondo en AMBOS temas (botÃ³n teal con texto blanco, estados, filetes de materia); oscurecer el teal del botÃ³n si no pasa en claro.
- [x] 5.2 VerificaciÃ³n integral en navegador (escritorio y mÃ³vil) contra la base de prueba aislada (`launch-profile test`, `:5226`): recorrer tablero, estudiar/escribir nota, repaso, rondas, intercalar, biblioteca, alta de materia y login; alternar claro/oscuro; confirmar que "sin pantalla" queda negro en ambos.
