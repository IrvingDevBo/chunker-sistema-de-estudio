# 📌 BACKLOG.md — Chunker

> **Para qué sirve:** ideas candidatas y huecos conocidos para próximos PRDs. Tipo 📸 Snapshot (se edita: se agregan ideas nuevas, se borran las que se implementan o se descartan — ver `INVENTARIO-DOCUMENTOS.md`).
>
> Los ítems **"ya cubierto / no volver a proponer"** y **"dejó fuera a propósito"** NO viven aquí: son guardrails para el chat que genera PRDs nuevos y se quedan en `ESTADO-DEL-SISTEMA.md` §13, junto al resto del contexto de esa fase.
>
> **Orden de prioridad (ordenado 2026-10-15):** los Candidatos se agrupan en tiers. Primero lo que **desbloquea o protege** al resto; luego las **features de alto valor ya desbloqueadas**; luego **pulido** de producto/UX; al final lo **bloqueado o de largo plazo**. Dentro de cada tier el orden es orientativo. Los *Huecos conocidos* son notas pasivas de deuda/limitaciones, no entran en la carrera de prioridad (salvo donde se indique).

---

## Candidatos

### Prioridad 1 — Features de alto valor (ya desbloqueadas)

- **Carga en bloque de un curso estudiado offline + backdating del repaso** — *HECHO (explore 2026-10-15; implementado y archivado 2026-10-16 como `carga-en-bloque-de-curso`; spec `course-bulk-import`).* Subir en UN archivo (generado por IA) una jerarquía completa Materia → Tema → Notas → Tarjetas que **no existe todavía** en la app, y **sembrar el calendario SM-2 desde una fecha de estudio** (no desde la subida), para el caso "estudié de viaje sin el sistema y lo cargo al volver". Formato acordado en `FORMATO-CARGA-IA.md`. *Por qué es nuevo:* la importación actual (`/import/markdown`) es **round-trip** — exige que la nota ya exista (la reconoce por GUID) y no crea jerarquía; y toda tarjeta nueva entra "hoy" (`Sm2Scheduler.CreateInitial` = `DateTime.UtcNow`), sin forma de retrodatar. *Matiz LHTL:* el backdating siembra la fecha del **primer repaso** (fecha-estudio + primer intervalo), NO fabrica historial de aciertos ni vuelca todo como vencido (anti-ilusión: el primer recuerdo sigue siendo real). *Dependencias:* menos que la Fase 13 — no necesita "datos por materia"; solo la base de prueba aislada (P1) para verificar. *Sinergia:* comparte el concepto "fecha de inicio del curso" con la Fase 13; si se hace antes, el timeline de la Fase 13 muestra de una las fechas retrodatadas. *Orden dentro de P2:* por tener menos prerrequisitos, puede ir ANTES que la Fase 13 (decisión del usuario). Verificada por API y navegador contra la base de prueba aislada; 291/291 tests verdes.

- **Puente ronda → repaso** (Fase 11): llevar a `/repaso` precargadas las tarjetas falladas en una ronda. Se discutió y se pospuso a propósito — primero conviene ver si el panel de reportadas ya genera suficiente tracción. *Revisado 2026-10-16: sigue EN ESPERA a propósito.* No se decide todavía porque falta el dato que destraba la decisión: usar un tiempo el panel de tarjetas reportadas (Fase 11) y ver si ya alcanza. Si alcanza, el puente sobra; si no, se retoma. No proponer sin ese uso real de por medio.

### Prioridad 2 — Pulido de producto / UX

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
- **Deuda cosmética: identificadores locales en español** — hacer oportunistamente (no amerita una fase dedicada).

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
