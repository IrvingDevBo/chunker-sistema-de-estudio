# Tasks

## 1. Estado de repaso en la tarjeta de materia (hub)

- [x] 1.1 Test ROJO: renderizar el hub con materias que traen `reviewsDue` y
  `nextReview` y verificar que la tarjeta muestra "N para repasar hoy" y la fecha
  concreta del próximo repaso (nunca texto relativo). Confirmar que falla contra
  el código actual.
- [x] 1.2 Implementar en `DashboardPage.tsx` (y el tipo `Subject` si falta) el
  render de `reviewsDue` y `nextReview` (fecha concreta) en `subject-card`,
  conservando color/descripción/pomodoros/métricas/botones. Verificar que el test
  1.1 pasa a verde.
- [x] 1.3 Test del caso sin agenda: materia con `nextReview` nulo no muestra fecha
  ni rompe; verificar en verde.

## 2. Orden del hub por urgencia

- [x] 2.1 Test ROJO: con materias de urgencias mezcladas (vencido/aTiempo/opcional)
  el hub las ordena vencido → aTiempo → opcional, sin ocultar las opcionales y sin
  badge de alarma. Confirmar que falla.
- [x] 2.2 Implementar el orden por `reviewUrgency` en el hub (orden estable y
  tolerante a urgencia ausente/nula). Verificar que el test 2.1 pasa a verde.

## 3. Página de lanzamiento de repaso con "Repasar todo" primario

- [x] 3.1 Test ROJO: la nueva página de lanzamiento (`/mezclas`) muestra "Repasar
  todo" como acción primaria arriba; elegirla inicia la sesión de repaso con la
  cola global (sin filtro). Confirmar que falla.
- [x] 3.2 Implementar la página de lanzamiento + su ruta en `App.tsx`, y apuntar
  el acceso de repaso del hub a esa página (en vez de `/repaso` directo). "Repasar
  todo" lanza `/repaso` global. Verificar que el test 3.1 pasa a verde.

## 4. Mezclas: atajo secundario, lanzar y gestionar, con el porqué

- [x] 4.1 Test ROJO: la página lista mezclas guardadas DEBAJO de "Repasar todo";
  elegir una lanza el repaso filtrado a sus materias; crear una muestra la línea
  del porqué (agrupar materias relacionadas); borrar una la quita de la lista.
  Confirmar que falla.
- [x] 4.2 Implementar el consumo de `/api/review-mixes` (servicio en el feature de
  repaso) y la UI de listar/crear/borrar + lanzar la cola filtrada
  (`reviews/due?subjects=`). Incluir la línea del porqué al crear. Verificar que
  el test 4.1 pasa a verde.

## 5. Pestaña de videos en la página de la materia

- [x] 5.1 Test ROJO: en `SubjectPage` la vista de videos (hoy deshabilitada)
  queda habilitada y muestra solo los videos de esa materia (`videos?subjectId`);
  materia sin videos se muestra vacía sin error. Confirmar que falla.
- [x] 5.2 Implementar la vista de videos por materia en `SubjectPage.tsx`
  consumiendo `videos?subjectId`, habilitando el acceso hoy deshabilitado.
  Verificar que el test 5.1 pasa a verde.

## 6. Repasar esta materia desde su página

- [x] 6.1 Test ROJO: en `SubjectPage` el botón "Repasar esta materia" (hoy
  deshabilitado) queda habilitado e inicia el repaso filtrado a esa materia
  (`reviews/due?subjects=<id>`); materia sin vencidas deja la cola vacía e informa
  sin error. Confirmar que falla.
- [x] 6.2 Implementar en `SubjectPage.tsx` el botón habilitado que lanza `/repaso`
  filtrado a esa materia. Verificar que el test 6.1 pasa a verde.

## 7. Verificación integral

- [x] 7.1 Verificación ÚNICA al final (API + navegador) sobre base de prueba
  aislada con datos `[TEST]` / emails `*@test.local`: el hub muestra repaso y
  ordena por urgencia; el botón de repaso abre `/mezclas` con "Repasar todo"
  arriba; una mezcla lanza la cola filtrada; la página de materia muestra sus
  videos y permite "Repasar esta materia". Correr además la suite de tests del
  frontend en verde. Limpiar los datos `[TEST]` al cerrar.
