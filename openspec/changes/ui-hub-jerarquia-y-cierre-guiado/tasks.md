# Tasks

> Convención: cada slice de comportamiento va en ROJO (test que falla) antes del
> código. Las tareas de CSS puro no llevan test unitario y se verifican en el pase
> integral de navegador del grupo 10 (verificación ÚNICA al final). Idioma: código
> en inglés, UI/comentarios/tests en español. Reusar el sistema de color existente
> (acento teal racionado, `--accent-fill`, estados, colores calmos para lo informativo).

## 1. Jerarquía del tablero (tamaños)

- [ ] 1.1 (CSS) Invertir la jerarquía en `frontend/src/index.css`: la acción de
  estudio pasa a dominante (tamaño mayor y posición primaria); las estadísticas
  (racha, pomodoros, totales) bajan a tipografía chica y `--muted`. Verificación:
  en el pase de navegador (10.2) la acción pesa más que las cifras.
- [ ] 1.2 (CSS/estructura) Reordenar la grilla del hub (`DashboardPage`) para que la
  acción de estudio ocupe el lugar de lectura primario y stats/utilidades queden
  subordinadas. Verificación: navegador (10.2).
- [ ] 1.3 (ROJO→VERDE) Test + implementación: el formulario "Nueva materia" queda
  colapsado tras un botón "+ Nueva materia" y se expande al activarlo. Verificar que
  el test pasa (`npm test`).

## 2. Tarjeta de materia calma

- [ ] 2.1 (ROJO) Test: la tarjeta de materia muestra el chip "N sin tarjetas" SOLO si
  la materia tiene notas sin tarjetas; ausente si no las tiene. Debe fallar antes.
- [ ] 2.2 Implementar la tarjeta calma: contenido siempre visible = nombre + filete/
  tinte de color, acción "Empezar", chip quieto de cierre (2.1) y "N para repasar hoy"
  si hay. Verificar que 2.1 pasa.
- [ ] 2.3 (ROJO→VERDE) Test + implementación: "Eliminar" ya NO está en la tarjeta del
  hub y SÍ está en la página de la materia (`SubjectPage`). Verificar que el test pasa.

## 3. Backend: último tema por materia

- [ ] 3.1 (ROJO) Test del agregado/repositorio: la materia expone el último tema (el
  del pomodoro de `StartedAt` máximo); nulo si no hay pomodoros; coherente con
  `LastActivity` (mismo pomodoro). Debe fallar antes.
- [ ] 3.2 Implementar: agregar el último tema (id + nombre) a `SubjectAggregate` →
  `SubjectDto` y a la consulta del repositorio, con el mismo patrón que `LastActivity`
  (derivado por consulta, NO columna nueva). Verificar que 3.1 pasa (`dotnet test`).
- [ ] 3.3 Exponer en el frontend: agregar `lastActivity` y el último tema al tipo
  `Subject` (sin render todavía). Verificar `npm run build` / tipos.

## 4. Modal informativo de materia (peek)

- [ ] 4.1 (ROJO) Test del modal: abre con los datos de la materia; resalta lo de
  retomar (próximo repaso/vencidos, notas sin tarjeta, última vez + último tema);
  muestra el desglose por tema como conteo y el contexto calmo; NO incluye los accesos
  accionables; tiene una única puerta "Entrar a la materia". Debe fallar antes.
- [ ] 4.2 Implementar el componente modal (solo lectura) consumiendo endpoints
  existentes (`nextReview`/`reviewsDue`, notas sin tarjeta filtradas por materia,
  métricas por tema, pomodoros/bloques/videos, `lastActivity` + último tema). Verificar
  que 4.1 pasa.
- [ ] 4.3 (ROJO→VERDE) Test + implementación del wiring: el cuerpo de la tarjeta abre
  el modal; el botón "Empezar" usa `stopPropagation` (no abre el modal); la tarjeta es
  un control enfocable real (accesibilidad). Test: clic en el cuerpo abre, clic en
  "Empezar" no abre.
- [ ] 4.4 (CSS) Estilos del modal con las reglas de color (teal para "Entrar a la
  materia", colores de estado para pendientes, gris calmo para lo informativo; cierra
  al clic afuera). Verificación: navegador (10.2).

## 5. Puerta canónica "Continuar"

- [ ] 5.1 (ROJO) Test de la lógica "materia a continuar": devuelve la de `lastActivity`
  más reciente; si ninguna tiene actividad, devuelve el estado "empezar / elegir
  materia". Debe fallar antes.
- [ ] 5.2 Implementar la acción primaria del hub: "▶ Continuar: [última materia]" o el
  fallback "Empezá a estudiar — elegí una materia"; diferenciar las etiquetas de las
  otras puertas (tarjeta y `SubjectPage`) para que no haya dos iguales con distinto
  comportamiento. Verificar que 5.1 pasa.

## 6. Cierre guiado de estudio

- [ ] 6.1 (ROJO) Test: la pantalla "pomodoro completado" (estudio) muestra la acción
  principal "✍️ Crear las tarjetas de esta nota" y conserva "otro pomodoro" y
  "terminar". Debe fallar antes.
- [ ] 6.2 Implementar en `StudyPage`: la acción principal (teal) lleva a la nota recién
  escrita de la sesión; sin forzar (las otras opciones siguen). Verificar que 6.1 pasa.

## 7. Cierre guiado de ronda

- [ ] 7.1 (ROJO) Test: la pantalla de cierre de ronda muestra la secuencia de pasos con
  "Calificá en repaso" como paso final destacado, que lleva a repaso acotado a los temas
  de la ronda. Debe fallar antes.
- [ ] 7.2 Implementar en `RoundsPage` la secuencia de cierre (conserva "copiar para
  evaluar"); el paso a repaso no obliga. Verificar que 7.1 pasa.

## 8. Vista nota-protagonista + pipeline + conteos

- [ ] 8.1 (ROJO) Test: la vista de autoría muestra el texto completo de la nota como
  protagonista, la creación de tarjetas como acción principal, las tarjetas existentes
  como lista calma, y "copiar markdown" subordinado. Debe fallar antes.
- [ ] 8.2 Implementar la vista enfocada nota-protagonista (desde el cierre de estudio o
  desde Biblioteca). Verificar que 8.1 pasa.
- [ ] 8.3 (ROJO) Test del estado de cierre: pipeline por NOTA en etapas
  (estudiada · nota · tarjetas), "pendiente" si la nota no tiene tarjetas; y conteo por
  tema ("N notas · M sin cerrar"); NUNCA barra de progreso ni %. Debe fallar antes.
- [ ] 8.4 Implementar el pipeline por nota (en la vista protagonista) y el conteo por
  tema (arriba de cada tema en el modal / `SubjectPage`). Verificar que 8.3 pasa.

## 9. Construir: pegar lote + nueva nota

- [ ] 9.1 (ROJO) Test del parser/preview del lote: cada línea `pregunta :: respuesta` se
  interpreta; se muestra un preview antes de guardar; una línea sin `::` se señala
  inválida y no se crea. Debe fallar antes.
- [ ] 9.2 Implementar "pegar lote de tarjetas" en una nota (flujo pegar → revisar →
  guardar, usando `POST /topics/{id}/cards/lote`). Verificar que 9.1 pasa.
- [ ] 9.3 (ROJO→VERDE) Test + implementación de "+ Nueva nota" directo en una materia/
  tema (`POST /notes`), que queda lista para crear sus tarjetas. Verificar que el test pasa.

## 10. Verificación integral y accesibilidad (ÚNICA al final)

- [ ] 10.1 Verificar contraste WCAG AA de los pares nuevos en AMBOS temas: chips de
  estado ("sin tarjetas"), texto/fondo del modal, botón de cierre en teal
  (`--accent-fill`). Oscurecer si algún par no pasa.
- [ ] 10.2 Verificación integral en navegador (escritorio y móvil) contra la base
  aislada (`launch-profile test`, `:5226`): hub (jerarquía, tarjeta calma, modal peek
  abrir/cerrar, "Continuar", "+ Nueva materia"); cierre guiado de estudio y de ronda;
  vista nota-protagonista (pipeline por nota, pegar lote con revisión, "+ nueva nota");
  conteos por tema. Datos `[TEST]`/`@test.local` limpiados al cerrar.
