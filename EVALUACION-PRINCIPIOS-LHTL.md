# 🧠 Evaluación de Chunker contra *Learning How to Learn*

> **Propósito:** contrastar cada principio/herramienta del curso *Learning How to Learn* (Barbara Oakley / Terrence Sejnowski) con lo que Chunker ya implementa, para (a) confirmar lo que está bien aplicado y (b) detectar correcciones o funcionalidades faltantes que deberían entrar en próximos PRDs.
>
> **Base evaluada:** ESTADO-DEL-SISTEMA v0.4 (MVP, Fases 0–4) · **Fuente:** transcripción del curso.
>
> **Formato de cada ficha:**
> - **Qué es la herramienta** → definición según el curso.
> - **Cómo se aplica en Chunker** → estado actual + corrección/acción si hace falta.
> - **Estado:** ✅ Aplicado · 🟡 Parcial · ⛔ Pendiente · ➖ Fuera de alcance razonable.

---

## Resumen ejecutivo

Chunker está **sólidamente alineado con el núcleo del curso**. Los tres pilares neurológicos —alternancia foco/difuso, recuerdo activo y repetición espaciada— están implementados de forma real, no decorativa. El chunking es literalmente la estructura de datos de la app. Los puntos flojos no son fallas de diseño, sino **oportunidades de refuerzo**: varias herramientas del curso hoy existen "implícitamente" (el usuario las cumple si es disciplinado) pero el sistema no las *fuerza* ni las hace visibles. Ahí es donde la Fase 5 tiene más valor pedagógico que técnico.

**Veredicto por bloques:**

| Bloque del curso | Cobertura en Chunker |
|---|---|
| Modos foco/difuso | ✅ Fuerte |
| Chunking y memoria | ✅ Fuerte |
| Recuerdo activo / repetición espaciada | ✅ Fuerte |
| Ilusiones de competencia | 🟡 Implícito (diseño lo evita, no lo señala) |
| Intercalado (interleaving) | 🟡 Parcial (solo baraja la cola) |
| Práctica deliberada | ⛔ Pendiente (datos ya se acumulan) |
| Procrastinación / hábitos | 🟡 Parcial (falta modelo cue-rutina-recompensa) |
| Sueño y ejercicio | ⛔ Pendiente (recordatorios simples) |
| Enseñar a otros / elaboración | ⛔ Pendiente |

---

## Tabla de trazabilidad rápida

| # | Herramienta del curso | Estado | Dónde vive hoy (o dónde iría) |
|---|---|---|---|
| 1 | Modo foco vs. difuso | ✅ | Ciclo Pomodoro (fase foco / fase sin pantalla) |
| 2 | Chunking (crear trozos) | ✅ | Jerarquía Materia→Tema→Nota→Tarjeta |
| 3 | Memoria de trabajo (4 huecos) | 🟡 | Bandeja de distracciones (descarga la MT) |
| 4 | Recuerdo activo / retrieval practice | ✅ | `/repaso-espaciado`, fase de notas por voz |
| 5 | Repetición espaciada | ✅ | SM-2, `ReviewSchedule`, `/reviews/due` |
| 6 | Ilusiones de competencia | 🟡 | Diseño basado en recall; falta señalización |
| 7 | Intercalado (interleaving) | 🟡 | Cola de repaso barajada (falta multi-tema real) |
| 8 | Práctica deliberada | ⛔ | Futuro: ponderar chunks fallados (`ReviewLog`) |
| 9 | Einstellung / flexibilidad | ⛔ | Se cubriría con interleaving real |
| 10 | Metáfora y analogía | ✅ | Campo `Note.Metaphor` |
| 11 | Conexiones / palacio de memoria | 🟡 | `NoteLink` (enlaces nota→nota) |
| 12 | Procrastinación / Pomodoro | ✅ | Ciclo Pomodoro completo |
| 13 | Hábitos (cue-rutina-recompensa-creencia) | 🟡 | Rachas = recompensa; falta el resto del modelo |
| 14 | Proceso vs. producto | ✅ | Pomodoro mide tiempo; stats miden proceso |
| 15 | Sueño | ⛔ | Recordatorio "repaso antes de dormir" (candidato) |
| 16 | Ejercicio físico | ➖ | Fuera del núcleo; recordatorio opcional |
| 17 | Enseñar a otros / elaboración | ⛔ | Prompt "explícalo con tus palabras" (candidato) |
| 18 | Lista de tareas la noche anterior | ⛔ | Planner nocturno (candidato) |
| 19 | Hard-start / técnicas de examen | ➖ | App no es de exámenes; `Topic.Difficulty` reutilizable |
| 20 | Ley de la serendipia / empezar pequeño | ✅ | Pomodoro baja la barrera de entrada |

---

# Fichas detalladas

## 1. Modo foco ↔ modo difuso

**Qué es la herramienta.** El cerebro alterna entre dos modos: el **foco** (concentración intensa sobre un problema, patrones neuronales muy juntos) y el **difuso** (relajado, big-picture, conexiones amplias). No se puede estar en ambos a la vez, como las dos caras de una moneda. El aprendizaje profundo requiere *alternar*: estudiar concentrado, luego soltar el problema para que el difuso "seque el mortero" y consolide.

**Cómo se aplica en Chunker.** ✅ **Aplicado.** El ciclo Pomodoro tiene tres fases (`FocusPhaseMin`, `NotesPhaseMin`, `OffScreenPhaseMin`). La **fase "sin pantalla"** es exactamente el disparador del modo difuso: obliga a apartar la vista del material. Esto es más fiel al curso que un Pomodoro genérico, que solo tiene "trabajo/descanso".

**Corrección / refuerzo recomendado.**
- Hacer *explícito* el propósito de la fase sin pantalla en la UI: un microtexto tipo "camina, mira por la ventana, no revises notas — deja trabajar al modo difuso". Hoy el usuario cumple la mecánica sin saber por qué.
- Opcional: sugerir actividades difusas concretas (caminar, siesta corta) que el curso menciona repetidamente como detonantes del difuso.

---

## 2. Chunking (crear trozos)

**Qué es la herramienta.** Un *chunk* es una red de neuronas que disparan juntas, de modo que una idea compleja ocupe **un solo hueco** de la memoria de trabajo. Se construye con práctica enfocada + repetición, uniendo información dispersa **a través del significado**. Los chunks pequeños se combinan en mayores; ese es el camino a la maestría.

**Cómo se aplica en Chunker.** ✅ **Aplicado — es el corazón de la app.** La jerarquía **Materia → Tema → Nota → Tarjetas** es una máquina de chunking: cada `Note` es un chunk atómico con `Title`, `Body` y `Metaphor`; los temas agrupan chunks relacionados. El nombre del producto no es casual.

**Corrección / refuerzo recomendado.**
- El curso insiste en que el chunk debe **unirse por significado**, no ser una lista suelta. Se podría añadir en la nota un campo/prompt "idea principal en una frase" para forzar la síntesis (hoy `Body` es libre y puede degenerar en apuntes tipo copia-pega, que el curso desaconseja).

---

## 3. Memoria de trabajo (≈4 huecos)

**Qué es la herramienta.** La memoria de trabajo es una pizarra pequeña e ineficiente: solo sostiene **~4 elementos** y se borra rápido. Todo lo que la ocupa innecesariamente resta capacidad para pensar. El curso recomienda **descargarla por escrito** (p. ej. anotar tareas pendientes para que no "acechen en los bordes de los 4 huecos").

**Cómo se aplica en Chunker.** 🟡 **Parcial.** La **bandeja de distracciones** (`Distraction` durante un Pomodoro) es exactamente esto: cuando surge un pensamiento intrusivo, lo escribes y lo sacas de la memoria de trabajo para seguir enfocado. Muy bien resuelto para el contexto de la sesión.

**Corrección / refuerzo recomendado.**
- Falta la contraparte de *planificación*: la "lista de tareas de la noche anterior" (ver ficha 18) que el curso vincula directamente a liberar memoria de trabajo. La bandeja resuelve el "durante"; falta el "antes".

---

## 4. Recuerdo activo / práctica de recuperación (retrieval practice)

**Qué es la herramienta.** *La* técnica más potente del curso. En lugar de releer o subrayar, **recuperar la idea desde tu propia mente** fortalece los enlaces neuronales y —clave— mejora la *comprensión*, no solo la memoria. Recordar es una forma de mini-test.

**Cómo se aplica en Chunker.** ✅ **Aplicado en dos lugares.**
1. La sesión `/repaso-espaciado` es recall puro: pregunta → (esfuerzo de recuerdo) → revelar → autoevaluar. Es la mecánica exacta que describe el curso con las flashcards de rho.
2. La **fase de notas por voz** del Pomodoro corresponde al "tras 25 min de foco, recupera lo aprendido de tu propia mente" que menciona la introducción a la procrastinación.

**Corrección / refuerzo recomendado.**
- Asegurar (por copy/UX) que la fase de notas por voz sea **recuperación**, no transcripción pasiva del material a la vista. El curso advierte que releer/copiar da ilusión de competencia. Un microtexto: "sin mirar los apuntes, di en voz alta lo que recuerdas".

---

## 5. Repetición espaciada

**Qué es la herramienta.** Espaciar los repasos a lo largo de **varios días** en vez de amontonarlos ("cramming"). El mortero necesita tiempo para secar entre ladrillos. Un algoritmo de repetición espaciada programa cada tarjeta justo antes de que la olvides ("dificultad deseable"), y tu calificación alimenta al algoritmo.

**Cómo se aplica en Chunker.** ✅ **Aplicado plenamente.** SM-2 sobre `ReviewSchedule` (`Interval`, `EaseFactor`, `Repetitions`, `NextReview`); la cola `/reviews/due` entrega solo lo que toca hoy; `POST /cards/{id}/review` con calificación (`otraVez`/`dificil`/`bien`/`facil`) es exactamente el rating que el curso describe. Además `ReviewLog` guarda el historial → base para FSRS.

**Corrección / refuerzo recomendado.**
- Ninguna a nivel de principio: está correcto. La migración SM-2 → **FSRS** (v2) es una *mejora de precisión*, no una corrección de alineación. El curso no exige un algoritmo concreto, solo que exista y programe por olvido.

---

## 6. Ilusiones de competencia

**Qué es la herramienta.** Engañarte creyendo que dominas algo cuando no. Causas típicas: **releer**, **subrayar/resaltar** (mover la mano ≠ aprender), y "mirar la solución y decir 'ah, claro'". Antídotos: auto-testearte, cometer errores (revelan la ilusión) y **no practicar solo lo fácil**.

**Cómo se aplica en Chunker.** 🟡 **Implícito.** El diseño *estructuralmente* evita la ilusión: al basarse en recall + autoevaluación, el usuario no puede "resaltar y sentirse productivo". Pero el sistema **no lo señala ni lo mide**: no distingue si estás cayendo en la ilusión (p. ej. calificándote siempre "fácil" sin fallar nunca).

**Corrección / refuerzo recomendado.**
- Señal suave: si una tarjeta lleva N repasos seguidos en "fácil" sin fallos, la app podría sugerir subir la dificultad de la pregunta o reformularla (evitar practicar solo lo fácil).
- Conecta directamente con la **práctica deliberada** (ficha 8): el mejor antídoto es priorizar lo fallado.

---

## 7. Intercalado (interleaving)

**Qué es la herramienta.** Practicar **distintos conceptos/enfoques/técnicas mezclados en una misma sesión**. Los chunks dan solidez pero no *flexibilidad*; el interleaving enseña a elegir *qué* técnica usar, no solo *cómo* ejecutarla. Es lo que construye transferencia y combate el Einstellung.

**Cómo se aplica en Chunker.** 🟡 **Parcial.** Hoy `/reviews/due` entrega una **cola barajada** — eso ya mezcla tarjetas de distintos temas, que es un interleaving de bajo nivel. Pero el curso apunta a algo más deliberado: sesiones que *combinan varios temas a propósito* para forzar la elección de estrategia.

**Corrección / refuerzo recomendado.** (candidato Fase 5, ya listado en tu doc)
- Modo de estudio que **sugiera una sesión de 2–3 temas relacionados** y alterne entre ellos, en vez de solo barajar la cola de repaso.
- Distinguir en la UI "repaso" (espaciado) de "intercalado" (mezcla dirigida de temas): son dos herramientas distintas del curso.

---

## 8. Práctica deliberada

**Qué es la herramienta.** Dedicar esfuerzo extra **deliberadamente a lo que te resulta más difícil**, en lugar de repasar lo cómodo. Es el complemento del recuerdo activo: no todo merece el mismo tiempo.

**Cómo se aplica en Chunker.** ⛔ **Pendiente.** Hoy todas las tarjetas due se tratan igual. **La buena noticia:** `ReviewLog` ya está acumulando el historial de fallos, que es exactamente la materia prima para esto (tu doc ya lo identifica).

**Corrección / refuerzo recomendado.** (candidato Fase 5)
- Modo "práctica deliberada": ponderar/priorizar los chunks con más `otraVez`/`dificil` en `ReviewLog`, ofreciendo una sesión centrada en lo que más se falla.
- Reutilizar `Topic.Difficulty` y `Note.Difficulty` (campos que **ya existen**) para el "hard start".

---

## 9. Einstellung (fijación) y flexibilidad

**Qué es la herramienta.** Cuando una idea que ya dominas **bloquea** una mejor solución. La flexibilidad —saber cambiar de enfoque— es tan importante como el chunk en sí.

**Cómo se aplica en Chunker.** ⛔ **No abordado directamente.** Es el principio más difícil de "forzar" con software y el más abstracto.

**Corrección / refuerzo recomendado.**
- Se cubre indirectamente al implementar **interleaving real** (ficha 7): mezclar temas obliga a no quedarse fijado en un solo patrón. No requiere una feature propia; es un beneficio del intercalado.

---

## 10. Metáfora y analogía

**Qué es la herramienta.** Convertir lo que aprendes en algo **memorable y visual** (el kilogramo "acechando" en una maleta de un metro). Las metáforas crean ganchos que aceleran el recuerdo y ayudan a transferir chunks entre áreas.

**Cómo se aplica en Chunker.** ✅ **Aplicado.** `Note.Metaphor` es un campo de primera clase en el modelo y viaja en el frontmatter exportado (`**Metáfora:** ...`). El sistema *invita* a crear una metáfora por chunk — muy fiel al curso.

**Corrección / refuerzo recomendado.**
- Hacer el campo más visible/prominente en el editor de nota para que no se perciba como opcional. Podría mostrarse un recordatorio: "una buena metáfora se recuerda mejor que una definición".

---

## 11. Conexiones significativas / palacio de la memoria

**Qué es la herramienta.** Tenemos memoria **visual y espacial** excepcional. Agrupar ideas y anclarlas a ubicaciones o a otras ideas (el palacio de la memoria) fortalece el recuerdo. Conectar chunks entre sí construye la red de conocimiento.

**Cómo se aplica en Chunker.** 🟡 **Parcial.** `NoteLink` (enlaces dirigidos nota→nota) + los wikilinks `## Conecta con` en la exportación tejen la red de chunks — esto es el Zettelkasten como "segundo cerebro". Cubre la parte de *conexiones significativas*.

**Corrección / refuerzo recomendado.**
- El aspecto **espacial/visual** puro (palacio de memoria) no está y quizá no valga la pena forzarlo. Pero una **vista de grafo** de las notas enlazadas (aprovechando `NoteLink`) tocaría el sistema visual/espacial que el curso valora, y es un subproducto natural de datos que ya tienes.

---

## 12. Procrastinación y la técnica Pomodoro

**Qué es la herramienta.** Procrastinamos porque la tarea activa áreas de dolor; al empezar, ese malestar desaparece. El **Pomodoro** (25 min de foco sin interrupciones + breve descanso) baja la barrera de entrada y no gasta fuerza de voluntad. Tras los 25 min: recuperar lo aprendido + descanso de vigilia relajada.

**Cómo se aplica en Chunker.** ✅ **Aplicado — feature central.** El ciclo 25/5/3 con fases foco/notas/sin-pantalla es el Pomodoro del curso, incluso mejorado con la fase de recall explícita. El timer basado en timestamps (sobrevive a F5) es un buen detalle de robustez.

**Corrección / refuerzo recomendado.**
- Ninguna esencial. Refuerzo opcional: al iniciar, invitar a **apagar notificaciones** (el curso lo repite mucho: Devlin desactiva todas las alertas). Un recordatorio one-shot bastaría.

---

## 13. Hábitos: señal → rutina → recompensa → creencia

**Qué es la herramienta.** Todo hábito tiene 4 partes: **señal** (cue), **rutina** (modo zombi), **recompensa** y **creencia**. Para vencer la procrastinación no cambias todo el hábito, solo tu **reacción a la señal**, y añades una **recompensa** para el nuevo hábito bueno. La creencia ("esto funciona", reforzada por una comunidad) lo sostiene.

**Cómo se aplica en Chunker.** 🟡 **Parcial.** Las **rachas/estadísticas** (`/stats`) funcionan como **recompensa** (el "no rompas la cadena"). Pero de los 4 componentes, solo ese está modelado. No hay soporte para *señales* (recordatorios/horarios), ni framing de *rutina*, ni de *creencia*.

**Corrección / refuerzo recomendado.**
- **Señal:** recordatorio a una hora fija ("es tu hora de estudiar") — convierte el tiempo en cue, justo como recomienda el curso.
- **Recompensa:** ampliar más allá de la racha (mensajes de logro al completar sesiones difíciles).
- Es un candidato natural de Fase 5 con alto retorno pedagógico y bajo costo técnico.

---

## 14. Proceso vs. producto

**Qué es la herramienta.** Enfócate en el **proceso** (el flujo de tiempo: "voy a trabajar 20 min") en vez del **producto** (el resultado: "terminar el informe"). El producto dispara el dolor que causa procrastinación; el proceso deja que el zombi de hábito avance sin juzgarte.

**Cómo se aplica en Chunker.** ✅ **Aplicado (implícito y correcto).** El Pomodoro mide **tiempo enfocado**, no "tareas terminadas". Las stats reportan pomodoros hoy/semana y racha — **métricas de proceso**, no de producto. Esto está bien alineado y probablemente no fue accidental.

**Corrección / refuerzo recomendado.**
- Mantener el dashboard centrado en proceso. Evitar añadir métricas de "producto" tipo "% de materia completada" como indicador principal, porque reintroduciría el dolor que el curso quiere evitar. (Nota de diseño, no acción.)

---

## 15. Sueño

**Qué es la herramienta.** El sueño lava toxinas y —clave— **consolida el aprendizaje**: reproduce patrones, fortalece lo importante y resuelve problemas difíciles. Repasar **justo antes de dormir** aumenta la probabilidad de soñar/consolidar el material. Dormir poco antes de un examen anula toda la preparación.

**Cómo se aplica en Chunker.** ⛔ **Pendiente.** No hay nada relacionado con sueño. Tu propio doc ya lista el candidato "recordatorio: repaso antes de dormir".

**Corrección / refuerzo recomendado.** (candidato Fase 5, muy barato)
- Recordatorio opcional configurable "haz un repaso rápido antes de dormir" a una hora fijada por el usuario. Aprovecha directamente el consejo del curso y la cola `/reviews/due` que ya existe.

---

## 16. Ejercicio físico

**Qué es la herramienta.** "El mejor regalo para tu cerebro." El ejercicio favorece la neurogénesis en el hipocampo (nuevas neuronas para aprender). Es un tip de estilo de vida, no una técnica de estudio.

**Cómo se aplica en Chunker.** ➖ **Fuera del núcleo.** Razonablemente fuera de alcance para una app de estudio.

**Corrección / refuerzo recomendado.**
- A lo sumo, un mensaje ocasional en la fase "sin pantalla": "un paseo corto cuenta como modo difuso *y* ejercicio". Bajo costo, coherente con el curso, sin construir features de fitness.

---

## 17. Enseñar a otros / elaboración

**Qué es la herramienta.** "No has aprendido algo de verdad hasta que puedes **enseñarlo**." Explicar con tus propias palabras consolida y profundiza los chunks (elaboración).

**Cómo se aplica en Chunker.** 🟡 **Parcial** (change study-core-ai-tutor-loop-and-pause, A2). Además del prompt Feynman de la fase de notas, ahora existe el **lazo de tutor** ("Revisar con IA", spec `ai-tutor-review`): Chunker arma un prompt que pone a la IA externa como **tutor, no como autora**. La IA valida cada tarjeta contra el Recurso de la nota, explica qué falta y **pide al usuario que la reformule** hasta que quede bien, sin reescribir la respuesta por su cuenta. Las palabras siguen siendo del usuario (elaboración real, no copiar una respuesta ajena). El resultado vuelve por el importador "Actualizar preguntas". El prompt de nota, además, sugiere las **preguntas que faltan** de una en una, con "¿estás de acuerdo?", lo que empuja a elaborar más allá de lo ya escrito.

**Corrección / refuerzo recomendado.**
- Ya cubierto en parte por el lazo de tutor. Pendiente de pulir: una mecánica de "explícalo libremente" (sin Q/A) dentro de la app, no solo contra la IA externa. El recall de flashcards sigue siendo "responder", y enseñar es reformular libremente.

---

## 18. Lista de tareas de la noche anterior (planner journal)

**Qué es la herramienta.** Escribir la lista de tareas del día **la noche anterior** deja que el subconsciente (zombis/difuso) trabaje en ellas mientras duermes, y **libera memoria de trabajo** (las tareas dejan de acechar los 4 huecos).

**Cómo se aplica en Chunker.** ⛔ **Pendiente.** No hay planificación diaria/semanal. Es el complemento "antes" de la bandeja de distracciones (ficha 3), que solo cubre el "durante".

**Corrección / refuerzo recomendado.** (candidato Fase 5)
- Planner nocturno simple: al terminar la última sesión del día, invitar a listar 1–3 temas/materias para mañana. Cruza dos principios (memoria de trabajo + sueño/subconsciente) con una sola feature ligera.

---

## 19. Técnicas de examen (hard-start-jump-to-easy)

**Qué es la herramienta.** Empezar el examen por lo **difícil**, y en cuanto te atascas, saltar a lo fácil — así el modo difuso trabaja el problema duro en segundo plano. Más checklist previo y manejo de la ansiedad (reinterpretar el estrés como excitación, respiración).

**Cómo se aplica en Chunker.** ➖ **Fuera del núcleo actual.** Chunker es una app de *estudio continuo*, no un simulador de exámenes.

**Corrección / refuerzo recomendado.**
- El "hard-start" **sí** tiene una traducción útil fuera del examen: **empezar la sesión por el tema/nota más difícil** (`Topic.Difficulty` / `Note.Difficulty`, campos que ya existen). Eso ya está en tus candidatos de Fase 5 y es la forma correcta de honrar este principio sin construir un módulo de exámenes.

---

## 20. Ley de la serendipia / empezar pequeño

**Qué es la herramienta.** "La suerte favorece a quien lo intenta." Elige **una cosa pequeña** para aprender, luego otra. No hace falta abarcarlo todo de golpe; la constancia bit-a-bit gana.

**Cómo se aplica en Chunker.** ✅ **Aplicado (implícito).** Toda la filosofía del Pomodoro + chunking encarna esto: la unidad de trabajo es pequeña (25 min, una nota, unas tarjetas), lo que baja la barrera de entrada. La racha refuerza la constancia.

**Corrección / refuerzo recomendado.**
- Ninguna. Cuidar solo que la UI no empuje a "completar materias enteras" (ver ficha 14) para no romper el espíritu de "una cosa pequeña a la vez".

---

# Recomendaciones priorizadas para próximos PRDs

Ordenadas por **retorno pedagógico / costo técnico** (aprovechando datos y campos que ya existen):

**Alta prioridad — bajo costo, alto valor:**
1. **Recordatorio "repaso antes de dormir"** (ficha 15) — usa `/reviews/due` existente.
2. **Señales/recordatorios de hábito por hora fija** (ficha 13) — convierte el tiempo en cue.
3. **Microtextos pedagógicos** en fase difusa, notas por voz y metáfora (fichas 1, 4, 10) — cero backend, corrige el "cumplo la mecánica sin saber por qué".
4. **Prompt Feynman "explícalo con tus palabras"** (ficha 17) — se apoya en la fase de notas por voz.

**Media prioridad — datos ya se acumulan:**
5. **Práctica deliberada** ponderando `ReviewLog` (ficha 8) + **hard-start** con `*.Difficulty` (ficha 19).
6. **Interleaving real** de 2–3 temas dirigido (ficha 7), no solo baraja de cola.
7. **Planner nocturno** (ficha 18) — cruza memoria de trabajo + subconsciente.

**Baja prioridad — mejoras de calidad:**
8. **FSRS** sobre `ReviewLog` (ficha 5) — precisión, no alineación.
9. **Vista de grafo** de `NoteLink` (ficha 11) — toca el sistema visual/espacial.
10. **Señal anti-ilusión** (racha de "fácil" sin fallos → sugerir subir dificultad) (ficha 6).

**Nota de coherencia:** varias de estas ya están en tu sección 13 de candidatos. Este documento las **re-prioriza por fidelidad al curso**, no solo por viabilidad técnica: lo más barato (recordatorios + microcopys) es también lo que más cierra la brecha entre "mecánica implementada" y "principio comprendido por el usuario".

---

# 🔄 Actualización — estado tras la Fase 5 (2026-07-14)

> Todo lo de arriba es la evaluación **original** (contra la v0.4) y se conserva como registro histórico. Esta sección actualiza el estado tras implementar la Fase 5 (5.1, 5.2, 5.3, 5.4 y 5.6). **Las 10 recomendaciones priorizadas se implementaron salvo las dos de la 5.5.**

## Trazabilidad actualizada

| # | Herramienta del curso | Antes | Ahora | Dónde vive |
|---|---|---|---|---|
| 1 | Modo foco vs. difuso | ✅ | ✅ **+microtexto** | Fase sin pantalla explica el modo difuso (5.1b) |
| 2 | Chunking | ✅ | ✅ | Materia→Tema→Nota→Tarjeta |
| 3 | Memoria de trabajo (4 huecos) | 🟡 | ✅ | Bandeja de distracciones (durante) + **planner nocturno de 1–3 ítems** (antes) — 5.3 |
| 4 | Recuerdo activo | ✅ | ✅ **+microtexto** | `/repaso-espaciado`, notas por voz con el porqué explícito (5.1b) |
| 5 | Repetición espaciada | ✅ | ✅ | SM-2 (FSRS = 5.5, pendiente) |
| 6 | Ilusiones de competencia | 🟡 | ✅ | **Señal anti-ilusión**: 3× "fácil" sin fallo → sugerencia (5.4d) |
| 7 | Intercalado (interleaving) | 🟡 | ✅ | **`/intercalar`**: 2–3 temas alternados round-robin (5.4c) |
| 8 | Práctica deliberada | ⛔ | ✅ | **Toggle en `/repaso-espaciado`**: orden por tasa de fallo desde `ReviewLog` (5.4a) |
| 9 | Einstellung / flexibilidad | ⛔ | ✅ (indirecto) | Cubierto por el interleaving real, como se previó |
| 10 | Metáfora y analogía | ✅ | ✅ **+microtexto** | Campo `Metaphor` + `<WhyBox>` explicando su valor (5.1b) |
| 11 | Conexiones / palacio de memoria | 🟡 | 🟡 | `NoteLink` sigue; la **vista de grafo es 5.5** (bloqueada) |
| 12 | Procrastinación / Pomodoro | ✅ | ✅ | Ciclo completo |
| 13 | Hábitos (cue-rutina-recompensa) | 🟡 | ✅ | **Señal**: recordatorios por hora (5.2a/b) · **Recompensa ampliada**: mensajes de logro (5.2c) · Rutina: el ciclo |
| 14 | Proceso vs. producto | ✅ | ✅ | Se mantuvo; no se añadieron métricas de "producto" |
| 15 | Sueño | ⛔ | ✅ | **Recordatorio de repaso nocturno** (5.2) + planner que aprovecha el sueño (5.3) |
| 16 | Ejercicio físico | ➖ | ➖ | Solo mención en el microtexto del descanso |
| 17 | Enseñar a otros / elaboración | ⛔ | ✅ | **Prompt Feynman** en la fase de notas (5.1c, sin persistir por D-27) |
| 18 | Lista de la noche anterior | ⛔ | ✅ | **Planner nocturno `/planificar`** (5.3) |
| 19 | Hard-start | ➖ | ✅ | **Panel "⛰️ Empezar por lo difícil"** con `Topic.Difficulty` (5.4b) |
| 20 | Ley de la serendipia | ✅ | ✅ | Sin cambios |

## Veredicto por bloques (actualizado)

| Bloque del curso | Antes | Ahora |
|---|---|---|
| Modos foco/difuso | ✅ Fuerte | ✅ Fuerte **y explicado** |
| Chunking y memoria | ✅ Fuerte | ✅ Fuerte |
| Recuerdo activo / repetición espaciada | ✅ Fuerte | ✅ Fuerte (FSRS mejoraría precisión) |
| Ilusiones de competencia | 🟡 Implícito | ✅ **Señalado** |
| Intercalado | 🟡 Parcial | ✅ **Dirigido** |
| Práctica deliberada | ⛔ Pendiente | ✅ **Implementada** |
| Procrastinación / hábitos | 🟡 Parcial | ✅ **Modelo completo** (señal+rutina+recompensa) |
| Sueño y ejercicio | ⛔ Pendiente | ✅ Sueño cubierto · ➖ ejercicio fuera |
| Enseñar a otros / elaboración | ⛔ Pendiente | ✅ **Prompt Feynman** |

## Lo que sigue pendiente

1. **FSRS** (ficha 5, *mejora de precisión* — no de fidelidad) y **vista de grafo** (ficha 11): ambas son la **Fase 5.5**, bloqueada hasta autorizar librerías (D-29/D-30) y acumular semanas de `ReviewLog`.
2. **Ejercicio** (ficha 16): fuera de alcance a propósito.
3. **Nota de honestidad:** varias features nuevas (deliberada, anti-ilusión) están implementadas pero **solo cobran vida con datos de uso real**: sin tarjetas ni historial de repaso, no tienen qué priorizar ni qué detectar.
