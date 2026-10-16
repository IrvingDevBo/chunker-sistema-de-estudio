# Tasks

> Ciclo SDD+TDD: por cada slice de comportamiento el test va en ROJO antes del
> código. La verificación integral (API + navegador) es ÚNICA al final (grupo 6),
> y NO lleva tests (esos se escriben por slice).

## 1. Parser del curso jerárquico

- [ ] 1.1 Test (rojo) de `CourseMarkdownParser`: un `.md` con frontmatter de
  materia, dos temas, varias notas con cuerpo/metáfora y flashcards produce la
  estructura esperada (materia, tipo, fecha-estudio, tags; temas en orden; notas
  con cuerpo y metáfora; tarjetas `pregunta :: respuesta` sin exigir `^marker`).
- [ ] 1.2 Implementar `CourseMarkdownParser` (función pura, sin BD) hasta que pase
  1.1. No tocar `MarkdownParser` existente.
- [ ] 1.3 Tests (rojo→verde) de frontmatter obligatorio: falta `materia`/`tipo`,
  `fecha-estudio` ausente o no `YYYY-MM-DD` en Estudio, y `fecha-estudio` futura →
  cada caso se reporta como inválido (el parser expone el motivo, no escribe nada).

## 2. Backdating en el scheduler

- [ ] 2.1 Test (rojo) de `Sm2Scheduler`: una sobrecarga que crea la agenda con un
  `NextReview` dado deja `Interval=0`, `EaseFactor=2.5`, `Repetitions=0` y
  `NextReview` = la fecha pasada (sin fabricar historial).
- [ ] 2.2 Implementar la sobrecarga (p. ej. `CreateInitial(cardId, firstReview)`) y
  hacer que `CreateInitial(cardId)` delegue con `UtcNow`, verificando que el
  comportamiento del alta normal queda idéntico (test de regresión del alta "hoy").

## 3. Servicio de carga (crear-o-reutilizar + backdating + Trabajo)

- [ ] 3.1 Test (rojo) de `CourseImportService`: curso de Estudio con materia nueva
  crea materia (con su tipo), temas, notas y tarjetas; el resumen reporta los
  conteos.
- [ ] 3.2 Implementar el alta de la jerarquía en `CourseImportService` hasta pasar
  3.1 (reutiliza SubjectService/TopicService/NoteService/CardService; una sola
  unidad de trabajo).
- [ ] 3.3 Test (rojo→verde) de crear-o-reutilizar: materia existente por nombre no
  se duplica (se le agregan temas); tema existente dentro de la materia no se
  duplica (se le agregan notas); una nota con título repetido se crea igual (no
  reconcilia por GUID).
- [ ] 3.4 Test (rojo→verde) del backdating a nivel servicio: `fecha-estudio` ayer →
  primer repaso hoy; hace 7 días → vencida; repeticiones en cero en ambos casos
  (el primer recuerdo real sigue siendo el primero para SM-2).
- [ ] 3.5 Test (rojo→verde) de Trabajo: `tipo: Trabajo` crea materia/temas/notas pero
  NO crea tarjetas ni agendas, aunque el archivo traiga `#flashcards`.
- [ ] 3.6 Test (rojo→verde) del resumen de rechazo: archivo inválido/no parseable →
  resumen con motivo y conteos en cero, sin escribir nada.

## 4. Endpoint de carga

- [ ] 4.1 Test (rojo) del endpoint `POST /api/import/course`: un `.md` válido
  devuelve 200 con el `CourseImportSummaryDto`; uno inválido devuelve el resumen con
  el motivo de rechazo.
- [ ] 4.2 Implementar DTOs (request/summary), acción en `ImportController` y cableado
  de DI hasta pasar 4.1.

## 5. UI en la página Importar

- [ ] 5.1 Agregar a la página Importar un control de subida del `.md` de curso
  (separado del round-trip) que llame al endpoint y muestre el resumen (materia
  nueva/reutilizada + conteos de temas/notas/tarjetas) o el motivo de rechazo.
  Verificar en el navegador con un archivo de ejemplo del formato.
- [ ] 5.2 Actualizar `FORMATO-CARGA-IA.md`: quitar el aviso "la feature todavía NO
  está implementada" y reflejar el endpoint/flujo real de subida.

## 6. Verificación integral (ÚNICA, API + navegador — sin tests nuevos)

- [ ] 6.1 Contra la base de prueba aislada: subir un `.md` de Estudio con fecha de
  estudio pasada; confirmar por API que la jerarquía se creó y que las tarjetas
  quedaron agendadas desde la fecha de estudio (vencidas/por vencer según la fecha),
  con repeticiones en cero; confirmar que un segundo archivo con la misma materia
  reutiliza la materia; subir uno de Trabajo y confirmar que no generó tarjetas.
  Verificar el mismo flujo end-to-end en el navegador desde la página Importar.
  Limpiar los datos de prueba (`[TEST]` / `*@test.local`) al cerrar.
