# Tasks

## 1. Paleta teal y estados (base oscuro)

- [ ] 1.1 Recolorear los tokens de `:root` en `frontend/src/index.css` a la paleta teal: `--accent` a `#0d9488` (+ `--accent-hover`, `--accent-soft`, `--accent-line` derivados), y los estados a vencido `#ef4444`, pendiente `#f59e0b`, hecho `#22c55e`, **información `#3b82f6`** (antes celeste) y **proyecto `#b06a4f`** (antes teal). Verificar en navegador que el acento aparece solo en acción/enlaces y que info ya no es celeste.
- [ ] 1.2 Hacer que el fondo se derive del acento con escalera de luz (página → tarjeta → caja) y dejar `--black` intacto. Verificar en navegador que las cajas no se funden y que la fase "sin pantalla" sigue negra.

## 2. Modo claro, alternador y persistencia

- [ ] 2.1 (ROJO) Escribir el test de la lógica de tema inicial: sin preferencia guardada usa `prefers-color-scheme`; con preferencia guardada la respeta. El test debe fallar antes de implementar.
- [ ] 2.2 Implementar esa lógica + el script anti-flash en `index.html` que fija `data-theme` en `<html>` antes del render. Verificar que el test 2.1 pasa y que al recargar NO hay flash del tema equivocado.
- [ ] 2.3 Agregar el bloque de tema claro en `index.css` siguiendo el contrato de 3 estados (sistema / `[data-theme="light"]` / `[data-theme="dark"]`): acento claro `#0f766e`, bases claras, estados en sus variantes oscuras legibles. Verificar en navegador que el tema claro se ve coherente.
- [ ] 2.4 (ROJO→VERDE) Test del `ThemeToggle` (cambia `data-theme` y persiste en `localStorage`) y luego implementarlo; montarlo en el `topbar` de las páginas protegidas y en la cabecera de login/register. Verificar que el test pasa y que el toggle funciona en login y en una página protegida.

## 3. Identidad de materia (presets Okabe-Ito)

- [ ] 3.1 (ROJO) Test del helper "preset más cercano": un color igual a un preset devuelve ese preset; un hex arbitrario devuelve el preset Okabe-Ito más cercano. Debe fallar antes de implementar.
- [ ] 3.2 Implementar el helper (7 presets Okabe-Ito + distancia en RGB). Verificar que el test 3.1 pasa.
- [ ] 3.3 Reemplazar el `<input type="color">` del alta/edición de materia (`DashboardPage`) por la elección entre los 7 presets. Verificar en navegador que solo se puede elegir un preset.
- [ ] 3.4 Renderizar el color de materia como filete lateral + tinte suave (reemplazando el punto de 14px) en las pantallas que hoy lo pintan (`DashboardPage`, `SubjectPage`, `ReviewPage`, `RoundsPage`, `InterleavePage`, `LibraryPage`), aplicando el helper 3.2 para las materias con color viejo. Verificar en navegador con una materia de color antiguo que se pinta con el preset más cercano.

## 4. Señal de enfoque (energizar)

- [ ] 4.1 Agregar en `index.css` los estilos de "energizar" (cabecera teal estática + acento teal vivo, adaptados a cada modo; campo calmo). Verificar en navegador que no hay animación/parpadeo.
- [ ] 4.2 (ROJO) Test de que la señal de enfoque está presente en el sub-estado de recuperación y ausente al revelar (p. ej. `ReviewPage`: visible con la pregunta, oculta tras "Mostrar respuesta"). Debe fallar antes de implementar.
- [ ] 4.3 Aplicar la señal en los cuatro momentos: `StudyPage` (escribir nota), `ReviewPage` e `InterleavePage` (fase pregunta, antes de revelar) y `RoundsPage` (escribir la respuesta, antes de revelar). Verificar que el test 4.2 pasa y, en navegador, que aparece al recuperar y desaparece al revelar.

## 5. Verificación integral y accesibilidad

- [ ] 5.1 Verificar contraste WCAG AA de los pares texto/fondo en AMBOS temas (botón teal con texto blanco, estados, filetes de materia); oscurecer el teal del botón si no pasa en claro.
- [ ] 5.2 Verificación integral en navegador (escritorio y móvil) contra la base de prueba aislada (`launch-profile test`, `:5226`): recorrer tablero, estudiar/escribir nota, repaso, rondas, intercalar, biblioteca, alta de materia y login; alternar claro/oscuro; confirmar que "sin pantalla" queda negro en ambos.
