# Proposal

## Why

Al cerrar una práctica, la única forma de seguir con los mismos temas es "Practicar de nuevo", que repite las MISMAS tarjetas recién vistas: eso entrena reconocimiento, no recuerdo (LHTL ficha 6). Pedir otra ronda con los mismos temas y tamaño tampoco sirve hoy, porque la selección es determinista (orden SM-2) y la práctica no mueve la agenda: saldrían las mismas tarjetas. Es el punto C2 de SUGERENCIAS-FLUJOS, prioridad alta en BACKLOG.

## What Changes

- **C2 — "Otra ronda · N sin ver"** en la pantalla final de la práctica (acción secundaria): arma una ronda con los mismos temas y tamaño que EXCLUYE todas las tarjetas ya vistas en la cadena de rondas de esta visita (ronda 1 + 2 + …). La cadena vive en memoria de la página; no se guarda nada (D7 sigue intacta: los temas no se recuerdan para otro día).
- Si quedan menos tarjetas sin ver que el tamaño, la ronda es corta, con el aviso "Quedan N sin ver".
- Cuando no queda ninguna, el botón desaparece y la pantalla final dice "Ya recorriste todas las tarjetas de estos temas" (final natural de la cadena: señal de pausa, LHTL ficha 1).
- No aparece en rondas Turbo (ya traen todas) ni en rondas armadas eligiendo tarjetas.
- Backend: `CreateRoundDto` gana un campo **opcional** `excludeCardIds`. Aditivo: sin él, todo funciona como hoy. No cambia rutas ni campos existentes (no es `CONTRATO-PUENTE`).
- **Fix de test intermitente** (sin cambio de comportamiento): `NotePomodoroOriginTests` deja de filtrar `PRAGMA foreign_keys = OFF` a la conexión compartida del pool. Se limpian del BACKLOG el ítem 1c y el hueco del PRAGMA (los otros 3 archivos señalados no son culpables: usan su propia base `:memory:`).

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `practice-card-selection`: se agrega la acción "Otra ronda" sin repetir tarjetas, con ronda corta, fin de cadena y exclusión opcional al crear una ronda por temas.

## Impact

- **Backend:** `CreateRoundDto`, `RoundService` (filtro antes de `Seleccionar`), mensaje de conflicto cuando no queda ninguna tarjeta; tests de endpoint de rondas.
- **Frontend:** `RoundsPage` (estado de la cadena, botón y avisos en `FinalScreen`), `roundsService.create`, tipos; tests de la pantalla final.
- **Tests:** `NotePomodoroOriginTests.cs` (siembra propia con FK restaurada).
- **Docs:** `BACKLOG.md` (quitar C2, 1c y el hueco del PRAGMA), `SUGERENCIAS-FLUJOS.md` (C2 ✅).
- Sin migraciones ni cambios de esquema.
