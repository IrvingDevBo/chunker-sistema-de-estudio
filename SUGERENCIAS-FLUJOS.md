# 🔧 Optimización final de flujos y UX — Chunker

> **Objetivo en una frase:** antes de empezar a usar Chunker a diario, dejar cada
> flujo con el mínimo de fricción inútil. Lo frecuente queda a un clic, toda
> salida tiene un destino claro y no queda ningún callejón sin salida.
>
> **Qué es este documento:** un encargo en dos tiempos.
> 1. **Primero, auditar** la app real: levantarla, medir los clics y verificar
>    cada sugerencia contra lo que de verdad existe.
> 2. **Después, decidir con Irving e implementar**, usando las sugerencias de las
>    Partes A–D como punto de partida, no como verdad.
>
> **Origen:** las sugerencias salen de revisar `FLUJOS.md` (specs de
> `openspec/specs/` + `App.tsx`), **sin ver la app en vivo**. Los conteos de
> clics de "hoy" son estimados. Quien ejecuta este encargo sí tiene la app, y
> lo que mida **manda** sobre lo que dice aquí.

> Las sub-fases se implementan AGRUPADAS: todo el código de corrido y UNA SOLA
> verificación integral al final, con un solo checkpoint. Parar solo si algo requiere
> autorización o si algo se rompe.
>
> **Excepción explícita:** la Parte 0 tiene una **parada obligatoria** al final
> de la auditoría (paso 0.4). Las respuestas de Irving a esas preguntas son la
> autorización para implementar.

---

## Parte 0 — Proceso (seguir en este orden)

### 0.1 Levantar un entorno de auditoría (sin tocar lo real)
- **No** usar el Servicio de Windows ni `C:\chunker\chunker.db`. Levantar el
  backend en **puerto alterno** (`--urls http://localhost:5226`) con una **BD
  temporal**, y el frontend apuntando a ese backend.
- Sembrar datos de prueba (prefijo `[TEST]`, emails `*@test.local`) que permitan
  recorrer **todos** los flujos:
  - una materia de **Estudio** y otra de **Trabajo**, con 3 o más temas cada una;
  - temas **en práctica** y temas **aprobados**;
  - tarjetas **vencidas hoy** (10 o más) y tarjetas que vencen otro día;
  - una nota sin tarjetas de hace 2–3 días (para la señal de notas sin tarjeta);
  - al menos una tarjeta **reportada** (marcada en ronda) y otra con 3 "fallé";
  - un **plan de hoy** con 1–3 ítems;
  - una mezcla guardada en `/mezclas`.
- Al terminar, limpiar los datos `[TEST]`. Nunca tocar `test@test.com` ni la
  materia real "Aprender a aprender".

### 0.2 Medir la línea base
Recorrer cada tarea de la **Parte 2** en el navegador (escritorio, y a **375 px**
de ancho las marcadas 📱) y llenar la tabla de medición. Para cada tarea, anotar:

| Métrica | Cómo se cuenta |
|---|---|
| **Clics** | cada clic o toque, sin contar el texto que se escribe |
| **Teclas de control** | Enter, Tab, Esc, atajos (no las letras del contenido) |
| **Pantallas** | cuántas vistas o rutas distintas se atraviesan |
| **Decisiones** | puntos donde hay que elegir entre 2 o más opciones sin que el sistema proponga una |
| **Fricción** | por cada paso: *útil* (es aprendizaje, ver Parte 1) o *inútil* (es mecánica) |
| **Hallazgos** | lo que confunde, se busca o se repite; botones con texto ambiguo; destinos inesperados |

Además, una **revisión heurística breve** por pantalla principal (tablero,
`/estudiar` en cada fase, `/mezclas`, `/repaso-espaciado`, `/practicar`, cierre
de ronda, `/biblioteca`, `/bancos`). Usar las 10 heurísticas de Nielsen y anotar
**solo** las que fallan, con captura o descripción.

### 0.3 Verificar cada sugerencia contra la app
Para cada punto de las Partes A, B, C y D, poner un estado:
- ✅ **Confirmado:** el problema existe tal como se describe.
- 🔄 **Distinto:** existe pero de otra forma (describir cómo).
- ❌ **Ya resuelto / no aplica:** descartar y decir por qué.

Si la medición revela **problemas nuevos** que no están aquí, agregarlos como
puntos nuevos con el mismo formato.

### 0.4 ⛔ PARADA: informe y preguntas a Irving
Entregar un informe corto (un `.md`) con:
1. La tabla de medición de la Parte 2 (estado actual).
2. El estado de cada sugerencia (✅/🔄/❌) y los problemas nuevos.
3. Las preguntas de la **Parte E**, más las que hayan surgido, cada una con
   **una opción recomendada y su porqué** (no un menú).
4. Una propuesta de alcance: qué entra en esta optimización y qué se pospone.

**No implementar nada hasta tener las respuestas.**

### 0.5 Vista previa de lo visual antes de programarlo
Para todo cambio que mueva botones, cambie jerarquía visual o reorganice una
pantalla (tablero, pantalla final, menú "Más", botones de calificar, foco), mostrar
primero una vista previa sobre la app real:

- **Cambios de estilo y disposición** (tamaño, orden, prominencia, agrupación,
  posición de botones dentro de una misma vista): usar la skill
  **`panel-variantes-en-vivo`**. Inyecta variantes de CSS en la pestaña con un
  panel flotante de botones, sin tocar archivos, y F5 las quita. Requiere la app
  corriendo y Claude in Chrome. Respetar su formato tal cual: interruptor
  maestro, una fila por aspecto, la primera opción siempre es "lo actual".
- **Cambios estructurales** (un botón que pasa a **otra vista**, una pantalla
  nueva como la pantalla final común o el tablero "qué hago ahora"): el CSS solo
  no alcanza. Usar el **plan B de la misma skill**, un mockup como artefacto,
  o una inyección temporal de DOM en la pestaña. Preguntar a Irving cuál prefiere.
- Si la skill no está disponible en la sesión, avisar y pasar al plan B.

Lo aprobado en vista previa pasa al flujo normal del proyecto (OpenSpec: specs y
design antes que código).

### 0.6 Implementar
Todo lo aprobado, agrupado según la cadencia del encabezado. Respetar las
convenciones: identificadores en español, la herramienta más simple que cumpla
(sin librerías nuevas sin autorización), paráfrasis propia en todo microtexto.

### 0.7 Verificar y medir otra vez
- Verificación integral **ejecutando** (API + navegador, escritorio y móvil).
- **Repetir la medición de la Parte 2** con los mismos datos y entregar la tabla
  **antes → después**. Si una tarea empeoró, explicarlo o corregirlo.

### 0.8 Documentar
- Reescribir `FLUJOS.md` (es snapshot) con el comportamiento nuevo.
- Actualizar las specs de `openspec/specs/` afectadas (`app-navigation`,
  `pomodoro`, `guided-closure`, `study-phases`, `ai-tutor-review`…).
- Actualizar `ESTADO-DEL-SISTEMA.md` y `CONCEPTOS.md`. Registrar las decisiones
  numeradas, continuando desde la última que exista en `CONCEPTOS.md`.

---

## Parte 1 — Criterios de UX que guían las decisiones

1. **Fricción útil vs. inútil.** En una app de estudio, menos clics no siempre es
   mejor. **No se quita** la fricción que es el aprendizaje mismo: escribir la
   tarjeta a mano, intentar recordar antes de revelar, aprobar un tema a mano,
   elegir qué practicar. **Sí se quita** la mecánica: elegir lo que el sistema ya
   sabe, navegar para volver, buscar dónde está algo, repetir la configuración
   recién usada.
   *Regla: cero clics para lo que el sistema ya sabe; los necesarios para lo que el cerebro debe hacer.*
2. **Presupuesto de clics por frecuencia.** Lo que se hace varias veces al día va
   a **1 clic desde el tablero**. Lo que se repite cientos de veces seguidas
   (calificar) se hace **por teclado**. Lo raro (importar, ajustes) puede quedar
   a 2 clics.
3. **Una acción principal por pantalla** (ley de Hick): un botón destacado, el
   resto secundario. En toda pantalla final, `Enter` activa la principal.
4. **Consistencia:** todas las sesiones terminan en una pantalla final con la
   misma forma y el botón principal en el mismo lugar.
5. **Recordar en vez de preguntar:** el último modo, tamaño de ronda y temas se
   proponen por defecto.
6. **Deshacer antes que confirmar.** Confirmación solo para lo que destruye
   trabajo; *deshacer* (~5 s) para lo frecuente y reversible.
7. **Lo peligroso, difícil de pulsar por accidente** (ley de Fitts al revés):
   Cancelar e Interrumpir van pequeños, lejos del botón principal y con confirmación.
8. **Todo enlace que saca de un flujo sabe volver** (parámetro `volver`).
9. **Visibilidad del estado:** el usuario sabe siempre qué toca, cuánto falta y
   qué pasará al pulsar algo (botones con número: "Repasar 12 · ~6 min").
10. **Móvil y accesibilidad:** objetivos táctiles de 44 px o más, acciones de
    sesión al alcance del pulgar (abajo), señales por forma y no solo color,
    `aria-live="polite"` solo en cambios de fase (no cada segundo).

---

## Parte 2 — Tareas a medir

"Hoy (estimado)" sale de `FLUJOS.md`; la columna **Medido** la llena la
auditoría. "Objetivo" es la propuesta, a confirmar en el paso 0.4.

| # | Tarea | Hoy (estimado) | Medido | Objetivo |
|---|---|---|---|---|
| T1 📱 | Empezar un pomodoro con el primer tema del plan de hoy | 5–7 clics | | **1** |
| T2 | Empezar un pomodoro con un tema que no está en el plan | 5–7 | | 3–4 |
| T3 | Ciclo completo Estudio: foco → crear nota → descanso → pantalla final | — | | sin pasos muertos |
| T4 | Desde la pantalla final, crear 3 tarjetas de esa nota y volver | 1 + 3 × guardar + navegar | | 1 + `Ctrl+Enter` × 3 + "Volver" |
| T5 📱 | Empezar el repaso del día | 2 | | **1** |
| T6 📱 | Revelar y calificar 10 tarjetas | 20 clics | | 20 **teclas**, 0 clics |
| T7 | Ronda de práctica nueva con 2 temas | temas + tamaño + empezar | | 2–3 (temas sugeridos ya marcados) |
| T8 | Repetir la ronda recién cerrada | ronda nueva completa | | **1** ("Otra ronda") |
| T9 | Aprobar un tema que ya domino | desconocido | | 1–2 desde el cierre de ronda |
| T10 | Corregir una tarjeta reportada y volver al panel | ~6 | | 3 ("Guardar y siguiente") |
| T11 | "Revisar con IA" desde el cierre de ronda hasta pegar el resultado | — | | 1 copiar + 1 pegar, sin navegar |
| T12 | Pomodoro de Trabajo (objetivo + estimación) y luego "Otro pomodoro" | — | | sin 409; apertura precargada |
| T13 | Resolver un pendiente de cierre tras cerrar y reabrir el navegador | — | | encontrarlo sin buscarlo |
| T14 | Sesión intercalada de 2 temas, de principio a fin | — | | con pantalla final |
| T15 | Planificar mañana al terminar el día | Más → Planificar | | sugerido desde la pantalla final de la noche |

---

## Parte A — Contradicciones y callejones sin salida (prioridad alta)

### A1. "Calificar en repaso" puede llevar a una cola vacía
- **Problema:** el repaso espaciado solo trae tarjetas **aprobadas** y solo las
  que **vencen hoy**. Lo normal es practicar temas **en práctica**, así que tras
  cerrar la ronda el botón abre `/repaso-espaciado` filtrado y no hay nada. Aun
  con temas aprobados, la cola no son "las tarjetas que acabo de practicar", que
  es lo que el botón promete.
- **Propuesta:** consultar la cola filtrada **antes** de mostrar el botón. Si
  está vacía, no mostrarlo (o deshabilitado con el motivo). Si no, mostrar el
  número: "Calificar en repaso (4 vencen hoy)".
- **Criterio:** con temas solo en práctica, el botón no aparece o dice por qué.
  Con N vencidas, muestra N y la sesión abre exactamente esas N.

### A2. Practicar y enseguida calificar contamina SM-2 ⚖️
- **Problema:** practicar una tarjeta aprobada y calificarla minutos después
  mide memoria de corto plazo. SM-2 alarga el intervalo con un dato falso, que
  es justo la ilusión de competencia que el sistema quiere evitar.
- **Propuesta (recomendada):** la cola lanzada desde el cierre de ronda
  **excluye las tarjetas vistas en esa ronda** (o en cualquier ronda de hoy).
  Alternativa: quitar el botón "Calificar en repaso" del cierre de ronda.
- **Criterio:** una tarjeta respondida en la ronda X no aparece en el repaso
  lanzado desde el cierre de X, aunque venza hoy.

### A3. "Otro pomodoro" en modo Trabajo choca con la validación
- **Problema:** `Terminado → Foco` es directo, pero en Trabajo `POST /pomodoros`
  exige `objetivo` y `estimadoMin` (409 si faltan).
- **Propuesta:** en Trabajo, "Otro pomodoro" va a la **apertura** con materia y
  tarea preseleccionadas. En Estudio va a Foco directo **con la misma materia y
  tema**.
- **Criterio:** en un proyecto, "Otro pomodoro" muestra el formulario con la
  tarea preseleccionada y no hay 409. En Estudio, arranca el foco sin pasar por
  el Setup.

### A4. La acción principal de `Terminado` no siempre aplica
- **Problema:** "Crear las tarjetas de esta nota" no existe si se salió por
  📋 "No fue estudio", y en Trabajo nunca hay tarjetas.
- **Propuesta:**

  | Variante | Acción destacada | Secundarias |
  |---|---|---|
  | Estudio con nota | Crear las tarjetas de esta nota | Otro pomodoro · Terminar por hoy |
  | Estudio sin nota (bitácora) | Otro pomodoro | Terminar por hoy |
  | Trabajo | Otro pomodoro (→ apertura, ver A3) | Ver pendientes de la tarea · Terminar por hoy |

- **Criterio:** tras "No fue estudio" o en un proyecto, el botón de crear
  tarjetas no aparece.

---

## Parte B — Huecos y ambigüedades (prioridad media)

### B1. Tres formas de "no terminar" un pomodoro sin relación clara ⚖️
- **Problema:** conviven *cancelado*, *pendiente → incompleto* y "abandonada"
  (`CompletedAt` nulo). El backend "no tiene timer", pero el pendiente se activa
  si la pausa supera ~5–10 min: si se cierra la pestaña durante la pausa, ¿quién
  lo detecta? Tampoco se dice qué sigue tras "crear la nota del bloque" ni cómo
  es el pendiente en Trabajo (ahí hay bitácora, no nota).
- **Propuesta:** una tabla de **estados finales de una sesión** en la spec
  `pomodoro`:

  | Estado final | Cómo se llega | Qué guarda el servidor | ¿Suma en métricas/rachas? |
  |---|---|---|---|
  | Completada | fin de "sin pantalla" | `CompletedAt` | sí |
  | Cancelada | Cancelar | marca de cancelada | no |
  | Pendiente | Interrumpir / pausa larga | marca de pendiente | — (bloquea) |
  | Cerrada desde pendiente | crear nota / bitácora | ¿`CompletedAt`? | ¿sí? |
  | Incompleta | cerrar pendiente sin nota | marca de incompleta | ¿parcial? |

  La pausa larga se detecta **al volver**: el frontend compara el inicio de la
  pausa con la hora actual y reporta el pendiente. En Trabajo, el pendiente se
  cierra con la bitácora.
- **Criterio:** pausar, cerrar la pestaña 15 min y volver hace aparecer el
  pendiente.

### B2. Una sesión válida puede perderse por no terminar el descanso
- **Problema:** el `complete` ocurre solo al final de "sin pantalla". Si se
  cierra la app durante el descanso, el foco y la nota ya se hicieron pero la
  sesión no cuenta.
- **Propuesta:** (1) al reabrir `/estudiar` con un ciclo cuyo descanso ya
  expiró, enviar el `complete` y mostrar `Terminado`; (2) "Saltar descanso" que
  también completa.
- **Criterio:** empezar el descanso, cerrar el navegador y volver tarde deja la
  sesión completada y muestra `Terminado`.

### B3. Dos botones que se llaman "Terminar"
- **Problema:** "Terminar foco" (salida normal del cronómetro) y "Terminar"
  (emergencia → pendiente) se confunden.
- **Propuesta:** renombrar el de emergencia ("Interrumpir"), con estilo
  secundario/peligro, lejos del principal y con confirmación.
- **Criterio:** en la pantalla de foco no hay dos botones con "Terminar".

### B4. "Cierre" significa tres cosas
- **Propuesta:** fijar vocabulario en specs, docs y UI: **cierre de trabajo**
  (fase de Trabajo), **pantalla final** (`Terminado` y equivalentes), **cierre
  de ronda**. Declarar en `app-navigation` si la barra se ve en cada una
  (sugerencia: oculta en cierre de trabajo; visible en pantallas finales).

### B5. Tres mecanismos de reporte sin regla de unión ⚖️
- **Problema:** marcas en ronda, marca "revisar" en repaso y autoreporte por 3
  "fallé". No está claro si "revisar" alimenta el panel de reportadas (las
  marcas viven en `RespuestaRonda`, que es solo de rondas), ni si "Otra vez"
  cuenta como "fallé".
- **Propuesta:** panel de reportadas = **unión de las tres fuentes**, con
  etiqueta de origen (⚠️ ronda, 🔁 repaso, 📉 autoreporte). "Otra vez" cuenta
  como fallo. Todas se cierran al editar la tarjeta.
- **Criterio:** marcar "revisar" en el repaso pone la tarjeta en el panel con su
  etiqueta; editarla la quita.

### B6. Cabos sueltos de "aprobar tema"
- **Propuesta:**
  - Botón "Aprobar tema" en la cabecera del tema en la Biblioteca **y** en el
    cierre de ronda (ver C3).
  - Estado **por tarjeta**; el tema muestra "12 aprobadas · 3 en práctica" y el
    botón aprueba solo las que están en práctica.
  - Reimportar por `^marker` **conserva** el estado; solo las tarjetas sin
    marcador nacen en práctica.
  - Una tarjeta `^nueva-de` nace **en práctica** aunque su madre esté aprobada.
- **Criterio:** reimportar un `.md` no cambia el estado ni la agenda de las
  tarjetas aprobadas; agregar una tarjeta a un tema aprobado muestra
  "1 en práctica".

### B7. "Sugerir preguntas faltantes" roza la regla de "el sistema no genera" ⚖️
- **Propuesta:** dejar escrito el guardarraíl: Claude **propone** de a una; el
  usuario **acepta, reescribe o descarta** cada una. En "Actualizar preguntas",
  las tarjetas nuevas pegadas aparecen como propuestas a confirmar una por una.
- **Criterio:** pegar 5 preguntas nuevas crea 5 propuestas con
  aceptar/editar/descartar, no 5 tarjetas.

### B8. Rutas renombradas que caen en silencio al tablero
- **Problema:** `/repaso` → `/repaso-espaciado` y `/rondas` → `/practicar`; como
  `*` redirige a `/`, los enlaces viejos (mecánicas de `/metodologia`, `#flujos`,
  toasts de recordatorio, eventos de Google Calendar, `motivo` del puente) caen
  en el tablero sin error.
- **Propuesta:** redirecciones explícitas `/repaso → /mezclas` y
  `/rondas → /practicar`, y una búsqueda de las rutas viejas en el código.
- **Criterio:** `/repaso` lleva a `/mezclas`; no quedan enlaces vivos a las
  rutas viejas.

---

## Parte C — Navegación: "si pulso esto, debería ir aquí"

| # | Desde | Acción | Hoy (según FLUJOS) | Propuesto |
|---|---|---|---|---|
| C1 | Tablero / plan del día / detalle de materia / hard-start | Pulsar un tema o tarea | No descrito | `/estudiar?subject=&topic=` con el Setup **ya rellenado** (o la apertura, si es Trabajo) |
| C2 | Cierre de ronda | (nuevo) Otra ronda | No existe | `/practicar` con los **mismos temas y tamaño** |
| C3 | Cierre de ronda | (nuevo) Aprobar tema | No existe | Si un tema cumple la señal de dominio, ofrecer "Aprobar [tema]" ahí mismo |
| C4 | Cierre de ronda | Salir sin calificar | No definido | `/practicar`, no el tablero |
| C5 | Pantalla final del pomodoro | Crear tarjetas | Abre la nota | Abre la nota con `?volver=`; al guardar, "Volver" regresa a la pantalla final |
| C6 | Panel de reportadas | Corregir una tarjeta | `/biblioteca?note=&card=` | Igual con `?volver=`, y "Guardar y siguiente" pasa a la próxima reportada |
| C7 | Fin de una sesión de repaso | (cola terminada) | No descrito | Pantalla final: resumen + "Revisar con IA" (las "Otra vez" y las marcadas) + "Volver a Repasar" |
| C8 | `/mezclas` | Repasar todo, con la cola vacía | No descrito | "Nada vence hoy · próximo repaso: [fecha]" + enlace a `/practicar` |
| C9 | Fin de `/intercalar` | (sesión terminada) | No descrito | Pantalla final como la del cierre de ronda |
| C10 | Tablero, con un pendiente de cierre | — | "Bloquea empezar otro" | Acción principal del tablero "Cerrar bloque pendiente"; `/estudiar` muestra el pendiente **en lugar del Setup** |
| C11 | Toast / banner de recordatorio | Pulsar | No descrito | `RepasoNocturno` → `/mezclas`; `SesionDiaria` → `/estudiar` con el primer ítem del plan (C1) |
| C12 | Pantalla final del pomodoro | Terminar por hoy | Tablero | Tablero; si es de noche y no hay plan de mañana, mostrar "Planificar mañana" |
| C13 | Sesión con barra oculta | "Atrás" del navegador | No descrito | Igual que el "Salir" de esa sesión (en pomodoro: pausa, no cancelación) |

**Criterio general para C5, C6 y C11:** un único parámetro `volver`,
reutilizable y validado como **ruta interna** (nunca una URL externa).

---

## Parte D — Propuestas de UX (estructura y patrones)

### D1. Tablero "¿qué hago ahora?"
Una **sola acción principal** arriba, elegida por prioridad:
1. Bloque pendiente → "Cerrar bloque pendiente".
2. Repasos vencidos → "Repasar 12 · ~6 min" (directo a la sesión).
3. Plan de hoy → "▶ Estudiar [tema]".
4. Ninguno → "Empezar a estudiar".

Debajo, **máximo 3 avisos** (notas sin tarjeta, reportadas, planificar mañana).
Las materias, más abajo. *Vista previa obligatoria (0.5).*

### D2. Modelo mental "Repasar vs. Practicar"
Una frase que la UI repite donde haga falta: **"Repasar = lo que el sistema
decide (agenda). Practicar = lo que tú decides."** En consecuencia:
- **Intercalar y Turbo pasan a ser modos dentro de `/practicar`** (selector "Por
  tema / Intercalado / Turbo"), no ítems de "Más". ⚖️ Cambia `app-navigation`.
- Mantener redirecciones desde `/intercalar`.

### D3. Menú "Más" agrupado
Tres bloques con encabezado: *Contenido* (Bancos, Importar, Videos),
*Análisis* (Métricas, Puente) y *Sistema* (Planificar, Metodología, Ajustes).
Las **reportadas** dejan de vivir solo en Bancos: su señal está en el tablero
(D1) y se corrigen en la Biblioteca (C6).

### D4. Pantalla final común
Pomodoro, ronda, repaso e intercalar terminan con la misma anatomía: resumen
de 1–2 líneas arriba, botón principal grande en la misma posición, "otra vez" y
"salir" debajo. `Enter` activa la principal. *Vista previa obligatoria (0.5).*

### D5. Atajos de teclado

| Sesión | Atajos |
|---|---|
| Repaso y ronda | `Espacio` revela · `1–4` califica · `R` marca "revisar" · `Esc` sale |
| Pomodoro | `P` pausa · `N` crea nota cuando el foco termina |
| Edición de tarjetas | `Ctrl+Enter` guarda y abre otra |

Mostrar la tecla como pista discreta en el botón (p. ej. "Bien **3**"). Los
atajos no se activan mientras el foco está en un campo de texto (salvo
`Ctrl+Enter` y `Esc`).

### D6. Deshacer la última calificación
Tras calificar en el repaso, un aviso "Deshacer" de ~5 s revierte la
calificación y la agenda. ⚖️ Toca `ReviewLog`/`ReviewSchedule`: decidir si se
borra la fila o se marca como revertida.

### D7. Recordar la última configuración
Último modo de pomodoro (temporizador/cronómetro), último tamaño de ronda y
temas recientes, propuestos por defecto. Guardado local por navegador basta
(sin esquema).

### D8. Modo concentración
- El título de la pestaña muestra el tiempo: "12:34 · Foco · Chunker".
- "Interrumpir" y "Cancelar" pequeños, lejos del principal y con confirmación (B3).
- "Atrás" del navegador = pausa (C13).

### D9. "Revisar con IA" sin navegar
Un solo botón "Copiar para Claude" con confirmación "Copiado ✓", y el área de
"Actualizar preguntas" **en la misma pantalla** desde donde se copió, lista para
pegar.

### D10. Móvil
Botones de calificar y acciones de sesión **abajo** (zona del pulgar), de 44 px
o más. Verificar T1, T5 y T6 a 375 px.

---

## Parte E — Preguntas para Irving (llevar al paso 0.4, con recomendación)

1. **A2:** ¿excluir del repaso las tarjetas de la ronda, o quitar el botón
   "Calificar en repaso"? Si se excluyen, ¿solo las de esa ronda o las de hoy?
2. **B1:** ¿cómo se modelan los estados finales de la sesión (enum nuevo en
   `PomodoroSession`)? ¿Una sesión "incompleta" suma en métricas?
3. **B5:** ¿dónde se guarda la marca "revisar" del repaso? ¿"Otra vez" cuenta
   para el autoreporte?
4. **B7:** ¿las preguntas sugeridas por IA se confirman una por una?
5. **D2:** ¿Intercalar y Turbo pasan a ser modos de Practicar? ¿Turbo sigue
   existiendo hoy?
6. **D1:** ¿el orden de prioridad del tablero es el correcto para tu día?
7. **D6:** ¿quieres "deshacer calificación"? ¿Cuántos segundos?
8. **Vista previa (0.5):** para los cambios estructurales, ¿mockup como
   artefacto o inyección temporal en la pestaña?
9. **Móvil:** ¿vas a usar Chunker en el celular? Si no, D10 baja de prioridad.
10. Cualquier pregunta nueva que salga de la auditoría.

---

## Parte F — Orden sugerido, decisiones y documentación

**Orden** (ajustar tras la auditoría):
1. A1–A4: uso diario y baratas.
2. B2, B3, B8, C1, C2, C4, D7: robustez y fricción diaria, sin esquema.
3. D1, D4, D2, D3: estructura (con vista previa).
4. B1, B5, B6, C3, D6: tocan modelo; especificarlas juntas (estados de sesión,
   de reporte y de tarjeta).
5. C5–C13, D5, D8–D10, B4, B7: pulido y consistencia.

**Consultar a Irving antes de elegir:** librerías nuevas, cualquier cambio de
esquema (B1, B5, D6), cualquier cosa que toque el Servicio de Windows o la base
real `C:\chunker\chunker.db` (se actualiza sola al reiniciar con `deploy.ps1`; no
se migra a mano), y cambios a `CONTRATO-PUENTE.md` (si alguna ruta o enlace del
`motivo` cambia, es decisión a negociar con el planificador).

**Qué NO entra:** FSRS / grafo (Fase 5.5); generar tarjetas automáticamente;
rediseño visual de marca (colores, tipografía), salvo lo que pida la jerarquía
de D1/D4.

**Al cerrar:** registrar las decisiones numeradas continuando desde la última;
actualizar `FLUJOS.md`, las specs de OpenSpec afectadas, `ESTADO-DEL-SISTEMA.md`
y `CONCEPTOS.md`; entregar la tabla de medición **antes → después** de la Parte 2.

---

## Estado de cada punto (change `flujos-diarios-completos`)

Leyenda: ✅ implementado · 🔄 parcial · ❌ descartado · ➡️ pasa a `BACKLOG.md`.

| Punto | Estado | Nota |
|---|---|---|
| B1 Estados finales de una sesión | ✅ | El registro muestra las incompletas con "interrumpido"; el pendiente se detecta al volver y su resolución limpia el estado guardado (hallazgo N1). |
| B2 Sesión válida perdida por no terminar el descanso | ✅ | El tablero completa solo el ciclo con el descanso vencido y avisa. "Saltar descanso" sigue descartado. |
| B4 Vocabulario "cierre" | ✅ | "Pantalla final" para pomodoro, ronda y repaso; "cierre" queda solo para el de Trabajo. |
| B5 Panel de reportadas | ✅ | Suma la marca "revisar" y los "Otra vez" del repaso; cada fila lleva sus orígenes. |
| B6 Cierre de ronda | ✅ | Ya cumplido en código; solo se midió. |
| B7 Prompt de evaluación | ✅ | Protocolo de tutor: la IA explica y verifica, las respuestas las escribes tú. |
| C1 Setup prellenado | ✅ | "Estudiar" en cada tema de la materia y desde el plan (el foco no arranca solo). |
| C2 Otra ronda con los mismos temas y tamaño | ✅ | Otra ronda · N sin ver, sin repetir en la cadena. |
| C3 Aprobar tema desde la pantalla final | ❌ | Descartado: choca con LHTL ficha 6. |
| C5 Volver desde crear tarjetas | ✅ | `returnTo` validado; el enlace ya no limpia el ciclo guardado. |
| C6 Reportadas en cadena | ✅ | "Guardar y siguiente" con `reported=1`. |
| C7/C8 Pantalla final común y repaso vacío | ✅ | `FinalScreen`; el repaso vacío dice cuándo vence lo próximo. La ronda NO ofrece "calificar en repaso" (decisión 6 de `separar-practica-y-repaso-espaciado`). |
| C11 Recordatorios con destino | ✅ | Sesión diaria → primer tema del plan; repaso nocturno → `/mezclas`. |
| C12 Planificar mañana | ✅ | Aviso del tablero desde las 20:00 sin plan para mañana. |
| C13 "Atrás" del navegador | ✅ | Pausa el foco (entrada centinela). |
| D1 Acción principal del tablero | ✅ | Por prioridad, con tope de 20 en el repaso. |
| D2 Retirar Intercalar | ✅ | `/intercalar` redirige a `/practicar`. |
| D3 Menú "Más" agrupado | ✅ | Contenido / Seguimiento / Sistema. |
| D4/D8/D9 Pantalla final, pestaña, guía tras copiar | ✅ | `FinalScreen`, `useTabIndicator`, `CopyForAiGuide`. |
| D5 Atajos de teclado nuevos | ❌ | Descartado (los del repaso que ya existen no se tocan). |
| D6 Deshacer la última calificación | ✅ | 5 s, sin esquema: el cliente devuelve la agenda previa. |
| D7 Recordar última configuración | 🔄 | Tamaño de ronda sí; los temas no, a propósito. |
| D10 Móvil | ➡️ | `BACKLOG.md`. |
| Mapa de tarjetas | ✅ | 7 niveles con marca y color, vista por tema y "No me acuerdo". |

---

## Estado de cada punto (auditoría del change `quitar-fricciones-diarias`)

Leyenda: ✅ resuelto · 🔄 parcial · ❌ pendiente.

| Punto | Estado | Nota |
|---|---|---|
| A1–A4 | ✅ | Ya estaban resueltos antes del change (verificado contra el código). |
| B3 Dos botones "Terminar" | ✅ | La salida de emergencia ahora es "Interrumpir". |
| B8 Rutas renombradas | ✅ | `/repaso` y `/rondas` redirigen conservando la query. |
| C1 Pulsar un tema → Setup prellenado | 🔄 | Hecho por URL `?topic=` y por el plan de hoy. Faltan detalle de materia y hard-start. |
| C2 Otra ronda desde el cierre | 🔄 | "Practicar de nuevo" visible en el cierre. No arma una ronda nueva con los mismos temas. |
| C3 Aprobar tema desde el cierre | ❌ | Descartado: choca con LHTL ficha 6. |
| C4 Salir del cierre sin calificar | ✅ | Ya resuelto antes del change. |
| D7 Recordar última configuración | 🔄 | Modo de pomodoro (ya estaba) y tamaño de ronda. Los temas no se recuerdan a propósito. |
| "Saltar descanso" | ❌ | Descartado: rompe el modo difuso (LHTL ficha 1). |
| B1, B2, B4–B7, C5–C13, D1–D6, D8–D10 | ❌ | Fuera de este change (changes 2–4 del orden sugerido). |
