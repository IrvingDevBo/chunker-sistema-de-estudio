# Tasks

## 1. Colapso de urgencia que considera todos los temas

- [ ] 1.1 Escribir el test ROJO en
  `backend/Chunker.Tests/SubjectServiceOverviewTests.cs`: materia con un tema
  dominado que tiene tarjetas vencidas y otro tema NO dominado con tarjetas pero
  SIN vencidas; esperar urgencia `aTiempo` (OnTime), no `opcional`. Verificar que
  el test falla contra el código actual (sale `opcional`).
- [ ] 1.2 Implementar el fix en
  `backend/Chunker.Application/Services/SubjectService.cs`
  (`CargarDatosPorMateriaAsync` y el colapso por materia): considerar TODOS los
  temas de la materia con su estado de dominio; para temas sin vencidas aplicar
  dominado → `opcional`, no dominado → `aTiempo`; ignorar temas sin ninguna
  tarjeta; mantener el peor caso (vencido > aTiempo > opcional). No tocar
  `ReviewUrgencyCalculator` ni `SuggestionService`. Verificar que el test 1.1
  pasa a verde.
- [ ] 1.3 Correr `dotnet test backend/Chunker.Tests/Chunker.Tests.csproj` y
  verificar la suite completa en verde (hoy 251; debe quedar en 252 o más, sin
  regresiones).
