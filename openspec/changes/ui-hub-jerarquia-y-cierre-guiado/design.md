# Design

## Context

Ver `proposal.md` — Why. Estado actual relevante (verificado en código):

- El CSS está tokenizado y recoloreado a teal (change `tema-claro-oscuro-y-paleta`
  ya aplicado). `.stat-numero` es `--text-lg` **bold**; los botones de acción son
  `--text-base`: hoy los contadores son el texto más grande del hub.
- El hub (`DashboardPage`) usa una grilla: franja superior full-width con
  stats + acciones globales, columna izquierda con "Listo para estudiar" y "Nueva
  materia" (formulario completo), materias al centro, utilidades al pie.
- La tarjeta de materia muestra nombre (link a `/materia/:id`), pomodoros, min,
  "N para repasar hoy", "Empezar" (`/estudiar?subject=`), "Eliminar" e ícono de
  métricas.
- **`SubjectDto` ya expone `LastActivity`** (máximo `StartedAt` de pomodoros por
  materia), con repositorio y tests; el tipo `Subject` del frontend NO lo declara.
  NO expone el último tema.
- Existe el panel pasivo "📝 Notas sin tarjeta" (`studyService.getNotasSinTarjetas`,
  con materia/tema/días). `NoteDetail` ya muestra la nota completa y "Copiar
  markdown"; `CardsEditor` crea tarjetas de a una. Existen `POST /topics/{id}/cards/lote`,
  `POST /notes`, export markdown por nota, e importación en bloque (`FORMATO-CARGA-IA.md`).
- `StudyPage` fase "terminado" ofrece "Otro pomodoro"/"Terminar"/"Planificar", NO
  crear tarjetas. `RoundsPage` cierre ofrece "Copiar para evaluar", NO ir a repaso.

## Goals / Non-Goals

**Goals:**
- Reordenar el hub **editando tamaños/posición y reusando los tokens de color** ya
  existentes, sin una paleta nueva.
- Que el estado de cierre sea **visible pero quieto**, y el detalle **on-demand**.
- Guiar los pasos de cierre **en el momento**, sin obligar.
- Reusar endpoints existentes; tocar backend solo para "último tema por materia".

**Non-Goals:**
- Rediseñar la pantalla `/materia/:id` (el modal NO la reemplaza; conserva accesos).
- Barras de progreso, % de avance o línea de tiempo histórica (fuera, por LHTL).
- Auto-generación de tarjetas por IA (el usuario las cura).
- Cambiar el contrato del puente o persistir campos nuevos.
- Rediseñar "Trabajo"/proyectos (se evaluará después).

## Decisions

- **Jerarquía por tamaño, reusando tokens.** Se invierte el peso: la acción de
  estudio pasa a `--text-lg`/dominante; las stats a `--text-sm`/`--muted`. Se edita
  la grilla y los tamaños, no se crea una paleta. *Alternativa descartada:* nuevas
  clases por componente (no escala, duplica el sistema). *LHTL:* despriorizar
  métricas de producto (ficha 14) también en lo visual, no solo en el dato.

- **Tarjeta calma: estado quieto visible, detalle oculto.** Siempre visibles:
  nombre+color, "Empezar", chip "N sin tarjetas" (solo si hay) y repaso del día.
  Lo informativo se mueve al modal. El chip de cierre **no** se esconde; su detalle
  sí. *Alternativa descartada:* esconder todo (se pierde el empujón) o mostrar todo
  (ruido). *LHTL:* calma + conservar la señal de cierre (recuperación).

- **Modal informativo peek, NO reemplaza la página de materia.** Solo lectura,
  cierra al clic afuera; la página `/materia/:id` sigue siendo la accionable. El
  cuerpo de la tarjeta abre el modal; "Empezar" usa `stopPropagation`; la tarjeta es
  un control **enfocable real** (no un `div` invisible), por accesibilidad.
  *Alternativa descartada:* que el modal reemplace la página (mezcla mirar con
  actuar) o un `div` clickeable sin foco (rompe teclado/lectores).

- **"Continuar" sobre `LastActivity` ya servido; "último tema" nuevo en el agregado.**
  La acción primaria del hub elige la materia de `LastActivity` más reciente. El
  "último tema" se suma al agregado de materia (misma consulta que `LastActivity`:
  tema del pomodoro de `StartedAt` máximo), derivado, **no persistido**. *Alternativa
  descartada:* un endpoint nuevo de sesiones (casi todo el dato ya está servido). 
  *Rastro de información:* reconvertir el CTA genérico en "Continuar" elimina dos
  puertas con la misma etiqueta (Hick/Nielsen #4).

- **Cierre guiado prominente, nunca obligatorio.** Tras el pomodoro, "crear tarjetas
  de esta nota" como acción principal; tras la ronda, la secuencia que termina en
  "calificar en repaso". *Alternativa descartada:* forzar el paso (rompe "nota ahora,
  tarjetas después" y agrega carga justo tras el foco). *LHTL:* asegura la práctica
  de recuperación sin coaccionar; la ronda sin calificar no entra a SM-2, y la señal
  lo hace explícito.

- **Estado de cierre como etapas, no como progreso.** Pipeline por NOTA
  ("estudiada · nota · tarjetas pendientes"); por tema y materia, **conteo** corto
  ("1 sin cerrar"). *Alternativa descartada:* barra/%/timeline histórico (métrica de
  logro → ilusión de competencia). *LHTL:* mostrar qué falta cerrar, no cuánto se
  logró. La regla de implementación es: pipeline solo a nivel nota; agregados como
  conteo.

- **Pegar lote: pegar → revisar → guardar.** El lote (`pregunta :: respuesta`) usa el
  `cards/lote` existente, pero la UI muestra lo que creará y espera confirmación.
  *Alternativa descartada:* auto-importar sin revisión. *LHTL:* decidir qué merece
  recuperarse es la mitad del estudio; el usuario cura.

- **Reuso de endpoints.** Notas sin tarjeta, métricas por tema, `cards/lote`,
  `POST /notes`, export markdown e importación en bloque ya existen; el frontend solo
  los consume/compone. Único backend nuevo: "último tema" en `SubjectAggregate`/
  `SubjectDto`/repositorio.

## Risks / Trade-offs

- **Carga cognitiva al ofrecer crear tarjetas justo tras el foco** → acción
  prominente pero opcional; el estado quieto persiste para retomar luego.
- **"Muro de culpa" con los pendientes** → estado quieto por materia, detalle
  on-demand, sin listas infinitas ni barras; el pipeline vive en la nota, no en el hub.
- **Contraste AA de los pares nuevos** (chips de estado, modal, botón de cierre en
  teal) → verificar WCAG AA en ambos temas en la verificación final; usar
  `--accent-fill` para fondos teal con texto blanco.
- **Clicks anidados (cuerpo de tarjeta vs. botón "Empezar")** → `stopPropagation` en
  el botón y un único control enfocable para la tarjeta.
- **El modal podría duplicar la página de materia** → modal **solo lectura**, sin los
  accesos accionables, con una única puerta "Entrar a la materia".
- **"Último tema" por consulta** puede sumar costo al listar materias → misma consulta
  que `LastActivity` (ya presente), colapsada por `GROUP BY`; impacto marginal.

## Migration Plan

Sin migración de datos ni despliegue especial. El "último tema" es un campo derivado
por consulta (no una columna nueva), igual que `LastActivity`. Reversible: quitar el
campo del agregado y el frontend vuelve a ignorarlo; el resto es presentación. Los
estados locales (modal abierto, alta colapsada) son descartables.
