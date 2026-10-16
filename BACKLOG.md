# 📌 BACKLOG.md — Chunker

> **Para qué sirve:** ideas candidatas y huecos conocidos para próximos PRDs. Tipo 📸 Snapshot (se edita: se agregan ideas nuevas, se borran las que se implementan o se descartan — ver `INVENTARIO-DOCUMENTOS.md`).
>
> Los ítems **"ya cubierto / no volver a proponer"** y **"dejó fuera a propósito"** NO viven aquí: son guardrails para el chat que genera PRDs nuevos y se quedan en `ESTADO-DEL-SISTEMA.md` §13, junto al resto del contexto de esa fase.
>
> **Orden de prioridad (ordenado 2026-10-15):** los Candidatos se agrupan en tiers. Primero lo que **desbloquea o protege** al resto; luego las **features de alto valor ya desbloqueadas**; luego **pulido** de producto/UX; al final lo **bloqueado o de largo plazo**. Dentro de cada tier el orden es orientativo. Los *Huecos conocidos* son notas pasivas de deuda/limitaciones, no entran en la carrera de prioridad (salvo donde se indique).

---

## Candidatos

### Prioridad 1 — Features de alto valor (ya desbloqueadas)

- **La RONDA como unidad de repaso (replanteo del repaso espaciado)** — *NUEVO, explore 2026-10-16 con Irving. ALGO FUERTE: es la columna vertebral del método; requiere su propio explore dedicado + propose. NO proponer sin ese explore. Explore RETOMADO 2026-10-16: avanzó hasta la 1.ª decisión (α/β); abajo quedan "Instrucciones para retomar en sesión aparte" con un prompt listo para pegar.* Es un replanteo de fondo de cómo funciona el repaso, no un arreglo chico; se **come** el viejo candidato "Puente ronda → repaso". **Decisión del usuario (confirmada):** el repaso deja de ser **por tarjeta** (SM-2 clásico de hoy) y pasa a ser **por RONDA/SET** — la ronda deja de ser práctica suelta y PASA A SER el repaso.
  - **Modelo acordado.** Materia → tarjetas (cada una = una pregunta, con su ID) → armo una RONDA con N tarjetas → respondo (ej. 6 bien, 4 mal) → exporto para que un LLM me explique y **mejore** las preguntas (NUNCA las borra; 10 entran, 10 o más salen; eventualmente alguna se podría borrar) → reimporto y se **actualizan por ID solo las que cambiaron** → el sistema me recuerda **"repasá ESTA ronda" (la última ronda de la materia)** → repito hasta que la ronda quede toda **en verde**. Objetivo final: **toda la materia en verde** (todo sabido). Chunker NO califica (lo hace el LLM externo; integración IA propia = futuro).
  - **Hallazgo clave: el "versionado por ID" YA EXISTE** por el round-trip de Obsidian (`ImportService` + `NoteMarkdownExporter`/`MarkdownParser`): el export lleva `id:` de la nota y cada tarjeta como `pregunta :: respuesta ^marcador`; al reimportar se reconoce la tarjeta por su `^marcador` y se **actualiza la que cambió / agrega la nueva / deja igual la intacta** (contadores CardsAdded/CardsUpdated; "gana el .md"). Lo que FALTA: conectar ese mecanismo al lazo del LLM — hoy "Copiar para evaluar" (ronda) e "Importar tarjetas" (lote) **NO llevan los marcadores**, así que el lote duplica en vez de versionar.
  - **Gratis por diseño:** como hay **una sola tarjeta por ID** (no copias), al mejorar una tarjeta tanto la ronda como `/repaso` usan la versión nueva automáticamente ("el repaso usa el último set" ya es cierto). Y "después de 2 semanas recordame aunque sean las correctas" es justo lo que hace el espaciado por tarjeta hoy.
  - **Confirmado también:** las tarjetas que NO entran en una ronda quedan disponibles para armar OTRAS rondas / mezclar; al final el usuario decide si repasa solo las tarjetas de la ronda o la materia entera.
  - **Preguntas abiertas para el explore dedicado:** (1) **espaciado de la ronda** — ¿cada cuánto vuelve una ronda: tiempo fijo (ej. 2 semanas) o según cuántas fallaste (más fallos = antes)?; (2) **cuándo una ronda queda "en verde"** y deja de recordar (¿todas acertadas X veces seguidas?); (3) **qué pasa con el `/repaso` por tarjeta actual** — ¿se reemplaza o queda como "repasar toda la materia"?; (4) **qué tarjetas trae "rehacer la ronda"** — ¿exactamente las de la última vez o se refresca con las tarjetas nuevas de esos temas?; (5) cómo llevar los IDs/marcadores al export de la ronda e import del lote.
  - **Tensión LHTL (ficha 5/7):** el espaciado clásico es **por tarjeta** (cada pieza en su punto óptimo de olvido); el modelo por ronda es más simple de seguir pero reparte más grueso. Es decisión del usuario, asumida a propósito; revisar en el explore que no se pierda el espaciado real.
  - **Lo que ya existe en código (hallado 2026-10-16):** rondas = entidad `Round` (`RoundService`/`RoundsController`/`RoundRepository`; frontend `features/rounds/` con `types.ts`/`RoundsPage.tsx`), HOY práctica suelta con resultado binario `Saque/Falle` que **no toca el calendario**; `RoundItem.marker` ya lleva los 8 hex del `cardId`. Espaciado = **SM-2 por tarjeta** en `Sm2Scheduler.cs` (`ReviewPage.tsx` para `/repaso`). Versionado por ID = round-trip de Obsidian (`ImportService`/`NoteMarkdownExporter`/`MarkdownParser`).
  - **1.ª DECISIÓN que destraba el resto (aún SIN confirmar) — α vs β:** (α) la ronda es la **unidad de interacción** y SM-2 sigue **por tarjeta** debajo; "en verde" = todas sus tarjetas al día/acertadas → **NO rompe ficha 5**. (β) la **ronda** es la unidad **programada**, un solo `NextReview` para todo el set → más simple pero **rompe ficha 5** (la dominada y la fallada vuelven juntas). *Recomendación de la sesión: α.* 2.ª alerta LHTL: "repetir hasta que quede en verde" debe ser **espaciado**, no en la misma sesión (si no, es cramming — fichas 5/6).

  **Instrucciones para retomar el explore en una sesión aparte (pegar como arranque):**

  ```
  /opsx:explore La RONDA como unidad de repaso (Grupo 1, Prioridad 1 del BACKLOG.md)

  Esto es el EXPLORE DEDICADO de una feature grande. NO implementar (modo explore).
  Regla de metodología del proyecto: evaluar contra Learning How to Learn
  (EVALUACION-PRINCIPIOS-LHTL.md) ANTES de proponer; si tensiona un principio,
  plantearlo con opciones. Idioma: charla y artefactos en español, código en inglés.

  QUÉ ES (decisión del usuario confirmada): el repaso deja de vivirse como tarjetas
  sueltas y gira en torno a la RONDA/SET. Flujo: Materia -> tarjetas (cada una = una
  pregunta con ID) -> armo una RONDA de N tarjetas -> respondo (ej. 6 bien/4 mal) ->
  exporto para que un LLM me explique y MEJORE las preguntas (nunca las borra;
  versiona) -> reimporto y se actualizan POR ID solo las que cambiaron -> el sistema
  me recuerda "repasá ESTA ronda" -> repito hasta que la ronda quede toda EN VERDE.
  Objetivo: toda la materia en verde. Chunker NO califica (lo hace el LLM externo).
  Leer el ítem completo en BACKLOG.md (Prioridad 1).

  LO QUE YA EXISTE EN CÓDIGO (no se parte de cero):
  - Rondas: entidad Round + RoundService.cs/RoundsController.cs/RoundRepository.cs;
    frontend features/rounds/ (types.ts, RoundsPage.tsx). Hoy práctica suelta:
    resultado binario Saque/Falle, NO toca el calendario. RoundItem ya tiene `marker`
    (8 hex del cardId).
  - Espaciado: SM-2 POR TARJETA en Sm2Scheduler.cs (Interval/EaseFactor/Repetitions/
    NextReview; 4 notas otraVez/dificil/bien/facil). ReviewPage.tsx para /repaso.
  - Versionado por ID: YA EXISTE vía round-trip de Obsidian (ImportService.cs,
    NoteMarkdownExporter.cs, MarkdownParser.cs): reconoce la tarjeta por su ^marcador
    y actualiza/agrega/deja igual. FALTA: que "Copiar para evaluar" (ronda) e
    "Importar tarjetas" (lote) lleven los marcadores para cerrar el lazo con el LLM.

  TENSIÓN LHTL A RESOLVER (fichas 5 y 6):
  - Ficha 5: el espaciado programa CADA TARJETA justo antes de olvidarla (dificultad
    deseable por pieza). Espaciar "por ronda" reparte más grueso.
  - Ficha 6 + 5: "repetir hasta que quede en verde" en la MISMA sesión es cramming,
    que el curso desaconseja: la ronda debe volver ESPACIADA.

  PRIMERA DECISIÓN (destraba el resto) — aún SIN resolver:
    α) La ronda es la UNIDAD DE INTERACCIÓN y SM-2 sigue POR TARJETA debajo.
       "En verde" = todas sus tarjetas al día/acertadas. NO rompe ficha 5.
    β) La RONDA es la unidad PROGRAMADA (un solo NextReview para todo el set).
       Más simple, pero rompe ficha 5 (dominada y fallada vuelven juntas).
    Recomendación de la sesión anterior: α. Confirmar con el usuario antes de seguir.

  LAS OTRAS 4 PREGUNTAS ABIERTAS (dependen de α/β):
    1. Espaciado de la ronda: ¿tiempo fijo (ej. 2 semanas) o según cuántas fallaste?
    2. ¿Cuándo una ronda queda "en verde" y deja de recordar? (¿X aciertos seguidos?)
    3. ¿Qué pasa con el /repaso por tarjeta actual: se reemplaza o queda como
       "repasar toda la materia"?
    4. "Rehacer la ronda": ¿trae exactamente las de la última vez o se refresca con
       las tarjetas nuevas de esos temas?
    5. Cómo llevar los IDs/marcadores al export de la ronda e import del lote.

  CONTEXTO DE FLUJO: después del explore va /opsx:propose. Rigen las reglas de
  CLAUDE.md (SDD+TDD, modos de ejecución, cadencia de commits). Absorbe el viejo
  candidato "Puente ronda -> repaso" (no tratarlo aparte).

  Empezá retomando la decisión α vs β con el usuario; de ahí seguí con las otras 4.
  ```

- **Carga en bloque de un curso estudiado offline + backdating del repaso** — *HECHO (explore 2026-10-15; implementado y archivado 2026-10-16 como `carga-en-bloque-de-curso`; spec `course-bulk-import`).* Subir en UN archivo (generado por IA) una jerarquía completa Materia → Tema → Notas → Tarjetas que **no existe todavía** en la app, y **sembrar el calendario SM-2 desde una fecha de estudio** (no desde la subida), para el caso "estudié de viaje sin el sistema y lo cargo al volver". Formato acordado en `FORMATO-CARGA-IA.md`. *Por qué es nuevo:* la importación actual (`/import/markdown`) es **round-trip** — exige que la nota ya exista (la reconoce por GUID) y no crea jerarquía; y toda tarjeta nueva entra "hoy" (`Sm2Scheduler.CreateInitial` = `DateTime.UtcNow`), sin forma de retrodatar. *Matiz LHTL:* el backdating siembra la fecha del **primer repaso** (fecha-estudio + primer intervalo), NO fabrica historial de aciertos ni vuelca todo como vencido (anti-ilusión: el primer recuerdo sigue siendo real). *Dependencias:* menos que la Fase 13 — no necesita "datos por materia"; solo la base de prueba aislada (P1) para verificar. *Sinergia:* comparte el concepto "fecha de inicio del curso" con la Fase 13; si se hace antes, el timeline de la Fase 13 muestra de una las fechas retrodatadas. *Orden dentro de P2:* por tener menos prerrequisitos, puede ir ANTES que la Fase 13 (decisión del usuario). Verificada por API y navegador contra la base de prueba aislada; 291/291 tests verdes.

- **Puente ronda → repaso** (Fase 11): llevar a `/repaso` precargadas las tarjetas falladas en una ronda. Se discutió y se pospuso a propósito — primero conviene ver si el panel de reportadas ya genera suficiente tracción. *Revisado 2026-10-16: sigue EN ESPERA a propósito.* No se decide todavía porque falta el dato que destraba la decisión: usar un tiempo el panel de tarjetas reportadas (Fase 11) y ver si ya alcanza. Si alcanza, el puente sobra; si no, se retoma. No proponer sin ese uso real de por medio.

### Prioridad 2 — Grupo de modificaciones (revisar juntas)

> **Instrucciones del grupo:** son pulidos de producto/UX de tamaño chico-mediano.
> Se revisan **como grupo en una pasada** (un explore corto que confirme alcance de
> cada uno), pero **cada ítem sale como su propio change** — no se fusionan en uno
> solo, porque mezclan naturalezas distintas (CSS sin spec vs. backend+migración con
> spec). Orden sugerido: primero los que **ya tienen la decisión tomada** (se van casi
> directo a propose): *Marca con/sin pomodoro por nota* y lo que quede de *Sistema de
> color*. Después los que **necesitan explore propio**: *Selector de tema*, *Renombrar
> bitácora*, *Exportar Card.Metaphor*, *i18n*, *Lote atómico*. Para arrancar el explore
> del grupo en sesión aparte, pegar: `/opsx:explore Grupo de modificaciones (Prioridad 2
> del BACKLOG.md): revisar cada ítem como su propio change, empezando por los que ya
> tienen decisión tomada.`


- **Sistema de color pensado para estudiar (roles, no decoración).** Hoy la paleta es un morado por defecto: el acento se usa en ~38 lugares, el color de la materia es solo un punto de 14px, y materias, proyectos y estados comparten lenguaje visual. Pendiente: (1) definir roles de color (acción principal = morado solo en "Empezar"; identidad de la materia = filete o tinte suave; proyecto = tono propio, p. ej. teal; estados con significado fijo: ámbar pendiente, rojo vencido/destructivo, verde hecho, azul información); (2) evaluar 2–3 paletas candidatas con mockups antes de elegir (p. ej. una "calma" de azules y verdes apagados sobre fondo grisáceo cálido, una "enfoque" monocromática con un único acento cálido para empezar, y una de contraste alto); (3) decidir si el usuario puede elegir paleta (preset) o si la app trae una sola. Restricciones: el modo "sin pantalla" (descanso visual) se mantiene oscuro a propósito (LHTL, ficha 1: modo foco ↔ modo difuso); todo par de texto debe pasar WCAG AA; y el color elegido por el usuario para una materia no puede romper el contraste (usar tinte transparente). Requiere explore + propose (decisión de producto y de diseño). **DECISIÓN tomada en explore 2026-10-16 (con mockup interactivo):** la app trae **UNA sola paleta** (no selector — eso es el candidato de abajo). Acento elegido: **Teal base `#0d9488`**, con **fondo teñido FUERTE** hacia el acento y **profundidad OSCURO**. El fondo se **deriva del acento** (escalera de luz: página = lo más oscuro y menos teñido; pantalla un paso más clara; caja interna otro paso — para que las cajitas no se fundan). Roles confirmados: identidad de materia = **filete lateral + tinte suave** con la paleta **Okabe-Ito** (segura para daltonismo), que **reemplaza el selector de color libre** del alta de materia; estados con significado fijo pero con **dos cambios**: *información* pasa de celeste `#0ea5e9` a **azul puro `#3b82f6`** (para no confundirse con el teal/cian del acento), y *proyecto* deja de ser teal → **arcilla `#b06a4f`** (para no competir con la acción y separar Trabajo de Estudio). *hecho* `#22c55e`, *vencido* `#ef4444`, *pendiente* `#f59e0b` se quedan. **Idea abierta a validar en propose:** "color según el momento" — planificar/revisar con fondo *levantado* (más claro, alerta) y escribir notas con fondo *hundido* (más oscuro, calmo), acompañando foco↔difuso; es la parte más cara (varios sets de fondo) y puede quedar fuera del alcance inicial.
- **Selector de tema / paleta de colores (cambiar colores desde la app)** — *NUEVO (explore 2026-10-16, pedido explícito de Irving como feature FUTURA).* Hoy la app traerá una sola paleta (ver ítem de arriba); este candidato es dejar que el usuario **cambie el acento, cuánto tiñe el fondo y qué tan oscuro es**, en vivo. Insumo ya diseñado y validado con mockup — **guardar estas paletas tal cual:**
  - **Familias de acento, rampa Profundo → Vivo** (cada una armoniza el fondo por `color-mix` con el propio acento):
    - Violeta: `#5b21b6` (profundo) · `#7c3aed` (base) · `#8b5cf6` (medio) · `#a78bfa` (vivo)
    - Azul: `#1e3a8a` · `#2563eb` · `#3b82f6` · `#60a5fa` *(ojo: el azul choca con el estado info `#3b82f6` — si se ofrece, mover info)*
    - Cian/Petróleo: `#0b4a5c` · `#0e7490` (petróleo) · `#0891b2` (medio) · `#22d3ee` (vivo)
    - Teal: `#0f766e` · `#0d9488` (base, el ELEGIDO) · `#14b8a6` · `#2dd4bf` *(cualquier teal se arrima al verde-hecho; si se ofrece, mover hecho a un verde más fuerte/amarillento, p. ej. `#4ade80`)*
  - **Tinte del fondo** (cuánto color del acento lleva el oscuro): Sutil · Medio · Fuerte.
  - **Profundidad del fondo** (qué tan oscuro arranca): Oscuro · Medio.
  - **Modo claro** (emulado en el mockup): a validar si se incluye.
  - Restricción: todo par texto/fondo debe pasar WCAG AA en cualquier combinación ofrecida; por eso un selector libre de hex NO (se ofrecen presets curados). Pendiente de explore + propose propio.
- **Renombrar "bitácora"** (Fase 12) por una palabra más cotidiana. Transversal (UI, campo `Journal`, fase `cierre`, rutas `/subjects/{id}/bitacora`, docs) — no se hace suelto.
- **App bilingüe (i18n) con botón de idioma** — semilla: `GLOSARIO.md` ya tiene la tabla español↔inglés de los términos de dominio renombrados.
- **Exportar `Card.Metaphor` a Obsidian** sin romper el contrato `Pregunta :: Respuesta ^marker` del plugin Spaced Repetition (decisión pendiente desde la Fase 7). Hoy la metáfora vive solo en la app (y la reimportación la conserva).
- **Deuda cosmética: identificadores locales en español** — hacer oportunistamente (no amerita una fase dedicada). *Avanzada parcialmente 2026-10-16 (`pulidos-grupo-2-subjects`): renombrados los de `SubjectPeekModal`, `SubjectPage` e `ImportIntoSubject`. Sigue pendiente el resto de módulos, a hacer de paso cuando se toquen.*
- **Pulidos chicos tras `ui-hub-jerarquia-y-cierre-guiado`** — *HECHO en su mayoría (change `pulidos-grupo-2-subjects`, aplicado y archivado 2026-10-16). Queda pendiente solo el "lote atómico", que se trata como candidato aparte dentro de este grupo.*
  - **Espaciado:** *HECHO (`pulidos-grupo-2-subjects`).* chips "N sin cerrar" pegados al nombre del tema (`SubjectPeekModal`) y botones "Importar notas y tarjetas" / "Eliminar" apretados en `SubjectPage`.
  - **Verificación del cierre guiado:** *HECHA en navegador (`pulidos-grupo-2-subjects`).* El cierre guiado de estudio ("✍️ Crear las tarjetas de esta nota" al terminar un pomodoro) quedó confirmado contra la base aislada.
  - **Lote atómico (opcional, PENDIENTE):** "Importar tarjetas" en una nota guarda tarjeta por tarjeta (`POST /notas/{id}/cards` en bucle), no atómico — una falla a mitad dejaría el lote incompleto. Riesgo bajo en localhost. Si se quiere atómico, endpoint nuevo que agregue varias tarjetas a una nota EXISTENTE en una transacción (el `cards/lote` actual siempre crea una nota "Banco de preguntas…" nueva). Conviene sumarlo si ya se toca el backend por otro motivo (p. ej. el versionado por ID de la Prioridad 1).
  - **RESUELTO (2026-10-16, change `fix-tinte-fondo-modo-claro`, archivado en `openspec/changes/archive/2026-10-16-fix-tinte-fondo-modo-claro/`; commit `1a05779`) — modo claro: las cajas internas pierden el tinte (casi blancas).** En `index.css`, modo claro deriva `--surface = color-mix(--bg 40%, white)` y `--surface-2 = color-mix(--bg 12%, white)`: `--surface-2` queda ~88% blanco, así que la caja interna (tarjetas, caja de repaso) se ve casi blanca y pierde el tinte teal que sí tiene el artefacto/mockup. En modo OSCURO no pasa (ahí `--surface`/`--surface-2` se mezclan hacia `--text` y conservan el tinte). Se coló en el change `tema-claro-oscuro-y-paleta`. Fix: subir la proporción de `--bg` en `--surface`/`--surface-2` del modo claro para conservar el tinte (el fondo teñido FUERTE que pedía la decisión de color), cuidando que todo par texto/fondo siga pasando WCAG AA. Detectado 2026-10-16 comparando artefacto vs sistema real.
  - **Resuelto / ya existe:** "nombre editable de la nota al importar un banco" — `cards/lote` ya acepta `NoteTitle` y `BanksPage` ya tiene el campo; vacío usa "Banco de preguntas — fecha". Sin acción.

- **Marca con/sin pomodoro por nota (solo el origen, NO estadísticas de tiempo)** — candidato a change aparte. *Decisiones tomadas en explore 2026-10-16:* la nota guarda **de qué pomodoro nació** (campo nuevo nullable en `Note`, ej. `PomodoroSessionId`; vacío = creada a mano o importada), se **llena solo** al escribir la nota en la fase de notas del pomodoro, y se muestra "Creada en un pomodoro del … (tema)" / "Creada sin pomodoro". **Explícitamente FUERA:** minutos/estadísticas por nota (eso tensiona ficha 14 y, para "dónde reforzar", ya sirven las señales de dominio/fallo que existen — `study/dominio`, resultados de ronda; los minutos ya están por tema en métricas). **Notas existentes:** se muestran TODAS como "Creada sin pomodoro" (decisión del usuario, opción B) — asumido que las viejas que sí nacieron en pomodoro quedarán mal etiquetadas, de aquí en adelante es correcto; reconstruir el historial sería un paso aparte. Requiere migración (campo nullable, sin backfill).
- **Puente ronda -> repaso** — *ABSORBIDO por "La RONDA como unidad de repaso" (Prioridad 1).* El matiz detectado el 2026-10-16 (el "Calificá en repaso" del cierre de ronda acota por TEMAS vía `/repaso?topics=`, no por tarjetas falladas, y el repaso solo trae lo vencido — una tarjeta fallada no vencida podría no aparecer para calificar) se resuelve dentro de ese replanteo. No tratarlo por separado.

### Prioridad 3 — Bloqueado o largo plazo

- **Fase 5.5 — FSRS + vista de grafo**: entrenar FSRS con `ReviewLog` real y agregar vista de grafo de `NoteLink`. Bloqueada hasta autorizar librerías (D-29/D-30) y acumular semanas de `ReviewLog`.
- **Búsqueda en transcripciones** (SQLite FTS5) — del PRD original, aún fuera.
- **Heatmap de actividad** — del PRD original, aún fuera.
- **"Materias que evito"** — del PRD original, aún fuera.
- **Sincronización automática del vault** (plugin Local REST API de Obsidian) — del PRD original, aún fuera.
- **Palacio de memoria** — del PRD original, aún fuera.

## Huecos conocidos

- No hay UI para **borrar/renombrar temas** (solo crear y fijar dificultad). *(Hueco funcional real; candidato a pulido cuando toque.)*
- **Re-importar la evaluación de Claude** de una ronda (parsear su feedback de vuelta) — quedó fuera de la Fase 6 a propósito.
- **Candidatos anotados al cerrar la Fase 9:** empujar los `Pendiente` de trabajo a Google Tasks; registrar en el calendario las sesiones YA hechas (bitácora); barrer eventos huérfanos en Google si se borró la tarjeta entre sincronizaciones (el evento lleva el `cardId` en sus propiedades extendidas justo para eso).
- **Candidatos anotados al cerrar la Fase 8 (revisitados en la Fase 12):** vista "diario del día" cruzando bitácoras de todos los proyectos/materias (se descartó a propósito en la Fase 12 para no mezclar Estudio y Trabajo — sigue siendo candidato); recordatorio del techo diario (~4 h de foco sumando estudio + trabajo); extender la apertura con objetivo también al modo Estudio.
- `Note.Difficulty` se captura pero **no se usa** en ninguna selección (a diferencia de `Topic.Difficulty`). *Lección del bug #11: al reutilizar un campo, verificar que algo lo escriba y algo lo lea.*
- **Tema dominado con vencidas sale "opcional" (urgencia de materia).** `ReviewUrgencyCalculator` devuelve `opcional` para un tema dominado antes de mirar atraso (`ReviewUrgencyCalculator.cs:66-67`). Con el colapso que considera todos los temas (spec `subject-study-overview`), una materia con todos sus temas dominados sale `opcional` aunque tenga tarjetas vencidas, y el hub la puede ver como saltable. Decisión tomada: no cambiar el código (el criterio está en el contrato del Puente). Opción futura: mostrar "N vencidas" junto a `opcional` en el hub; cambiar el calculador requiere negociar `CONTRATO-PUENTE.md`.
- **Costo del colapso por materia en el hub:** `CargarDatosPorMateriaAsync` trae todas las tarjetas (no solo las vencidas) en cada `GetAll`/`GetById`, así que escala con el total de tarjetas. Aceptable para una base personal; si el hub se nota lento, medir y optimizar con una consulta que traiga solo los temas con tarjetas.
- **Limitación del criterio de urgencia por grupo:** un grupo (tema) usa el umbral del intervalo MAYOR, así que una tarjeta de intervalo chico atrasada puede quedar tapada por otra de intervalo grande (spec `subject-study-overview`, escenario "Tarjeta de intervalo chico atrasada…"). Documentada como limitación conocida; no se corrige sin negociar `CONTRATO-PUENTE.md`.
- `ImportLog.Conflicts` siempre 0 (detección de conflictos bilaterales = futuro).
- Los datos no están scoped por usuario (si alguna vez fuera multi-usuario, es un cambio de modelo). Confirmado al verificar la Fase 10: ninguna entidad tiene `UserId`, así que cualquier cuenta autenticada ve los mismos datos. Es coherente con "local-first, un solo usuario", pero conviene tenerlo presente antes de exponer el puerto fuera de la máquina.
- **Candidatos anotados al cerrar la Fase 10:** `ReviewLog` está VACÍO (0 filas) porque la Fase 5.4 llegó después de los repasos existentes → `velocidadRepaso` seguirá en `"respaldo"` hasta acumular 20 repasos nuevos; `ActualFocusSec`/`ActualNotesSec` son NULL en las sesiones anteriores a la Fase 7 (se usa el respaldo a los minutos planeados, igual que en `/metricas`).
