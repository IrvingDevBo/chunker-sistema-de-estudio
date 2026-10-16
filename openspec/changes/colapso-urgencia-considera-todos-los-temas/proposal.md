# Proposal

## Why

El hub calcula la urgencia de repaso por materia colapsando la urgencia de sus
temas, pero hoy solo mira los temas que tienen tarjetas vencidas. Por eso una
materia con un tema dominado (con vencidas) y otro tema NO dominado (sin
vencidas) sale "opcional" cuando debería salir "aTiempo": el tema no dominado se
pierde del colapso. Esto contradice la regla ya decidida de que "opcional" a
nivel materia significa que TODOS sus temas están dominados.

## What Changes

- `CargarDatosPorMateriaAsync` (en `SubjectService`) pasa a considerar TODOS los
  temas de cada materia, con su estado de dominio, no solo los temas que tienen
  tarjetas vencidas.
- Regla de colapso para los temas SIN tarjetas vencidas: un tema dominado aporta
  `opcional`; un tema NO dominado (que tiene tarjetas pero ninguna vencida)
  aporta `aTiempo`. Los temas sin NINGUNA tarjeta se ignoran (no hay nada que
  repasar). El peor caso de la materia se calcula igual que hoy (vencido >
  aTiempo > opcional).
- **Cambio de comportamiento observable:** una materia como la descrita pasa de
  reportar `opcional` a reportar `aTiempo`. No es BREAKING (no cambia contratos
  ni rutas), pero sí corrige el valor que ve el hub.

## Capabilities

### New Capabilities
<!-- Ninguna. -->

### Modified Capabilities
- `subject-study-overview`: el requirement "Urgencia de repaso por materia" suma
  el caso del colapso que considera los temas sin vencidas (dominado → opcional;
  no dominado → aTiempo), de modo que "opcional" a nivel materia exige que TODOS
  los temas estén dominados.

## Impact

- **Código:** `backend/Chunker.Application/Services/SubjectService.cs`
  (`CargarDatosPorMateriaAsync` y el colapso por materia). Posible lectura
  adicional de temas por materia con su dominio.
- **Tests:** `backend/Chunker.Tests/SubjectServiceOverviewTests.cs` (caso borde
  nuevo). Suite hoy en 251, verde.
- **NO se toca:** `ReviewUrgencyCalculator` (sigue exigiendo grupo no vacío; no
  se le pasan temas sin vencidas), ni `SuggestionService` / el Puente, ni
  `CONTRATO-PUENTE.md`. Sin cambios de ruta, DTO ni API.
