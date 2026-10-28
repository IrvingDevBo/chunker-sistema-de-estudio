# Tasks

## 1. Indicador activo del menú "Más" coherente con la barra (app-navigation)

- [x] 1.1 (ROJO) Test de intención sobre `index.css` (en `frontend/src/shared/theme/buttonHierarchy.test.ts`, extendiendo el bloque `describe('desplegable "Más"...')`): `.app-nav-menu a.activa` NO declara subrayado inferior (`box-shadow: inset 0 -3px 0 ...`) y SÍ usa la señal de columna de luz coherente con `.app-nav > a.activa` (barra de acento a la izquierda vía `box-shadow: inset 3px 0 0 ...`, tinte de acento suave en el `background` y `font-weight: 700`). Verifica que el test falla antes de implementar.
- [x] 1.2 (VERDE) Reemplazar la regla `.app-nav-menu a.activa` en `index.css`: quitar el `box-shadow` inset inferior; poner barra de acento a la izquierda (`inset 3px 0 0 var(--accent)`), `background` con tinte de acento suave (≈ 9 %, dentro del tope del 15 % de `visual-theme`) y `font-weight: 700`. Verifica que 1.1 pasa en verde. El `aria-current` del ítem activo ya lo pone el componente; esta tarea es solo la señal visual.

## 2. Variante de peligro visible en reposo (visual-theme)

- [x] 2.1 (ROJO) Test de intención sobre `index.css` (mismo archivo de tema): `button.ghost.danger` declara un `background` con tinte de peligro en REPOSO (p. ej. `color-mix(in srgb, var(--danger) 10%, transparent)`), no transparente; y el `:hover` sube ese tinte. El test debe convivir con el existente `describe('botón terciario (.ghost) sin cambio')` (que exige `button.ghost` transparente) sin romperlo, porque `button.ghost.danger` es más específico. Verifica que el test falla antes de implementar.
- [x] 2.2 (VERDE) Agregar `background` de entrada a `button.ghost.danger` en `index.css` (tinte rojizo suave) y subirlo en `button.ghost.danger:hover`. Mantener intactos el texto y borde rojos ya existentes. Verifica que 2.1 pasa en verde.

## 3. Ride-along: rutas en docs y deuda cosmética #6

- [x] 3.1 Corregir las rutas `D:\SistemaParaEstudiar` → `F:\01 Sistemas\SistemaParaEstudiar` en `COMANDOS.md`, `INSTALACION.md` y `README.md` (edición directa de docs; no genera test ni spec). Dejar las demás ocurrencias de rutas intactas si ya apuntan a `F:`.
- [x] 3.2 (Deuda cosmética #6) Revisar las reglas CSS que tocó este change (`.app-nav-menu a.activa`, `button.ghost.danger`) y sus tests nuevos en busca de identificadores LOCALES en español renombrables a inglés SIN tocar componentes `.tsx` fuera de alcance. Documentar el resultado en el cierre: se espera vacío, porque los selectores `.activa`/`.ghost`/`.danger` son contrato compartido con los componentes (renombrarlos saldría del alcance, CLAUDE.md). No forzar ningún renombrado.

## 3b. Hallazgo en la verificación: el enlace activo del menú "Más" no recibe la clase `activa`

- [x] 3b.1 (ROJO) Test en `AppNavigation.test.tsx`: con la ruta `/metricas`, al abrir "Más" el enlace "Métricas" lleva la clase `activa` y los demás enlaces del menú no. Verifica que falla antes de implementar.
- [x] 3b.2 (VERDE) En `AppNavigation.tsx`, dar al `NavLink` del menú `className={({ isActive }) => (isActive ? 'activa' : undefined)}` (react-router le ponía `active`, y el CSS usa `.activa`). Verifica que 3b.1 pasa en verde.
- [x] 3b.3 Corregir `COMANDOS.md`: poner entre comillas las rutas con espacios que dejó la tarea 3.1 (`F:\01 Sistemas\...`) para que funcionen en PowerShell.

## 4. Verificación final (única)

- [x] 4.1 Verificación única: (a) correr la suite de tests de tema (`npx vitest run src/shared/theme`) y confirmar verde, incluidos los dos tests nuevos y los de contraste (`tokenContrast.test.ts`) — el tinte de peligro en reposo no debe bajar el contraste del texto rojo por debajo de lo exigido; (b) revisión en navegador en ambos temas (claro/oscuro): el desplegable "Más" muestra la opción activa como columna de luz (no subrayado), y un botón `ghost danger` (p. ej. "Eliminar materia") se ve con tinte rojizo en reposo, sin hover. Este change no toca datos, así que no requiere base de prueba aislada; no se crea ni modifica ningún dato.
