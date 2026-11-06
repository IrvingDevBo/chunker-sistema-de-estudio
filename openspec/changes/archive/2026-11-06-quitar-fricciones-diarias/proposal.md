# Proposal

## Why

Antes de empezar a usar Chunker a diario hay que quitar la fricción **mecánica** de los flujos frecuentes: volver a elegir lo que el sistema ya sabe, enlaces viejos que llevan en silencio al tablero, dos botones de "Terminar" que se confunden y acciones útiles escondidas. Esto sale de la auditoría de `SUGERENCIAS-FLUJOS.md`, verificada contra el código. Muchas sugerencias de ese documento ya estaban resueltas (A1–A4, C4, el modo de pomodoro de D7), así que este change cubre solo lo que sigue abierto y no toca el esquema.

## What Changes

- **Rutas viejas (B8):** `/repaso` redirige a `/mezclas` y `/rondas` a `/practicar`, en lugar de caer en el tablero por la ruta comodín. También se corrige el texto de Bancos que todavía menciona `/rondas`.
- **Interrumpir (B3):** la salida de emergencia del foco pasa a llamarse "Interrumpir". Así ningún botón de la pantalla de foco repite "Terminar". Conserva su estilo discreto y su confirmación.
- **Setup prellenado (C1):** `/estudiar` acepta `?topic=` además de `?subject=` y deja materia y tema ya elegidos. **No arranca el foco solo**: el panel de "empezar por lo difícil" y el objetivo de Trabajo siguen siendo una decisión consciente. Los ítems del plan de hoy anclados a un tema agregan un acceso "Estudiar" que lleva ahí.
- **Practicar de nuevo visible (C2):** al cerrar una práctica, "Practicar de nuevo" aparece como acción del cierre, sin depender de haber importado mejoras con la IA. Mantiene el barajado y el aviso "mejor tras un descanso o mañana".
- **Recordar el tamaño de ronda (D7):** la última elección de tamaño (10/15) se propone por defecto. **No** se recuerdan los temas, para no empujar a repetir siempre lo mismo (intercalado, LHTL ficha 7).

Fuera de alcance: "Saltar descanso" (rompería el modo difuso, LHTL ficha 1), "Aprobar tema" desde el cierre de ronda (C3, choca con la ficha 6), tablero y pantalla final (change 2), estados de sesión y de reporte (change 3) y el pulido (change 4).

## Capabilities

### New Capabilities
<!-- ninguna -->

### Modified Capabilities
- `app-navigation`: las rutas renombradas redirigen a su destino actual.
- `pomodoro`: la salida de emergencia tiene un nombre que no se confunde con terminar el foco.
- `study-session-setup`: el formulario acepta materia y tema por enlace y llega prellenado, sin arrancar solo.
- `practice-card-selection`: "Practicar de nuevo" se ofrece al cerrar cualquier práctica, no solo tras importar mejoras.
- `study-phases`: el tamaño de ronda elegido se recuerda.

## Impact

- Frontend solamente: `App.tsx`, `StudyPage`/`SetupForm`, `FocusPhase`, `DashboardPage` (plan de hoy), `RoundsPage`/`RoundReviewWithAi`, `BanksPage`.
- Sin cambios de backend, de esquema ni de API. Los endpoints `/api/rondas` no cambian: son valores congelados.
- `CONTRATO-PUENTE.md` no se toca: el `motivo` es texto plano y no tiene rutas.
