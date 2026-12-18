# 📌 BACKLOG.md — Chunker

> **Para qué sirve:** lo que FALTA hacer — ideas candidatas y huecos conocidos para próximos
> cambios. Tipo 📸 Snapshot (se edita: se agregan ideas nuevas, se borran en cuanto se implementan
> o se descartan — ver `INVENTARIO-DOCUMENTOS.md`). Lo ya hecho NO vive aquí: su registro está en
> `ESTADO-DEL-SISTEMA.md` y en `openspec/changes/archive/`.
>
> Los ítems **"ya cubierto / no volver a proponer"** y **"dejó fuera a propósito"** NO viven aquí:
> son guardrails para el chat que genera cambios nuevos y se quedan en `ESTADO-DEL-SISTEMA.md` §13.
>
> **Orden:** la sección *Pendiente* está ordenada de más a menos prioritario, con una etiqueta de
> estado por ítem. *Bloqueado*, *Planificador* y *Huecos conocidos* NO entran en la carrera de
> prioridad (salvo donde se indique).

---

## Pendiente, en orden de prioridad

1. **Hallazgos al preparar el portafolio (2026-12-17).**
   - **Bug: "La mía" sale vacía al revelar en una ronda de práctica.** Reproducido 2 veces en el navegador contra la base aislada. La respuesta SÍ se guarda en el servidor (`roundsService.saveAnswer` usa las claves en inglés); falla solo el estado local: `guardar()` en `RoundsPage.tsx` actualiza el ítem con claves en español que sobrevivieron al rename a inglés (`miRespuesta`, `resultado`, `preguntaConProblema`, `metaforaConProblema`, `observacion`) en vez de `myAnswer`, `result`, `questionFlagged`, `metaphorFlagged`, `remark`. TypeScript no lo marca porque el objeto se arma con spread dentro de un `map`. Probable efecto colateral (sin verificar): "La saqué / La fallé" no se resaltan tras marcarlos. Arreglo chico, pero va con test en rojo primero. `[PEQUEÑO]`
   - **Test intermitente: `SubjectPage.temas.bordes.test.tsx`.** Sus 4 tests de renombrar tema fallaron una vez al correr la suite completa del frontend en paralelo con la del backend (máquina cargada); pasan solos y en la suite completa sin carga. Probable espera con tiempo fijo o `waitFor` corto. Si se activa CI en GitHub, puede aparecer ahí. `[NECESITA EXPLORE]`

2. **Hallazgos de la medición de `flujos-diarios-completos`** (cada uno necesita su propio explore → propose).
   - **Errores 4xx mostrados como "No se pudo conectar con el servidor".** Cualquier validación fallida (p. ej. crear una tarjeta con claves mal formadas) se ve como un problema de red. Mostrar el mensaje del servidor. `[NECESITA EXPLORE]`
   - **La estimación precargada del pomodoro de Trabajo se concatena al escribir** (50 + "25" = 5025). Seleccionar el contenido al enfocar el campo. `[PEQUEÑO]`
   - **"Planificar mañana" no sugiere temas.** Proponer los que hoy quedaron flojos (ver el mapa de tarjetas), sin elegirlos por ti. `[NECESITA EXPLORE]`
   - **Cachés del navegador con la web compilada:** `dotnet run --launch-profile test` sirve la web desde `bin/Debug/net10.0/wwwroot` (hay que copiar `wwwroot` tras `build-web.ps1`) y el navegador puede conservar el HTML viejo por URL. Documentar en el procedimiento de verificación o añadir cabeceras de caché. `[PEQUEÑO]`

   - **Pendiente de cierre tras exceder el límite de pausa (uso real, 2026-11-08).** Al reanudar un pomodoro pausado más de `PomodoroLimits.PauseLimitMinutes` (10 min), aparece "Pomodoro sin cerrar" sin explicar el motivo. Decir que la pausa superó el límite y por eso el bloque se cerró. `[PEQUEÑO]`
   - **El pendiente de cierre de Estudio no ofrece el Registro.** `PendingClosurePhase` solo da "Crear la nota" o "Cerrar sin nota" en Estudio (en Trabajo sí cierra con registro). Falta la salida "No fue estudio → registro", como en el cierre normal (`esperandoNota`). Caso real: un vistazo previo a un curso, donde no se quiere crear nota ni tarjetas. Workaround actual: "Cerrar sin nota" y escribir lo de ambos bloques en el registro del siguiente. `[PEQUEÑO]`

3. **Exportar `Card.Metaphor` a Obsidian.** `[NECESITA EXPLORE]`
   Sin romper el contrato `Pregunta :: Respuesta ^marker` del plugin Spaced Repetition (pendiente
   desde la Fase 7). Hoy la metáfora vive solo en la app (y la reimportación la conserva).

4. **App bilingüe (i18n) con botón de idioma.** `[NECESITA EXPLORE]`
   Semilla: `GLOSARIO.md` ya tiene la tabla español↔inglés de los términos de dominio renombrados.

5. **Evento de Google Calendar por tema, no por tarjeta.** `[NECESITA EXPLORE — candidato propio]`
   `CalendarSynchronizer` crea un evento POR TARJETA en la ventana de 14 días (47 vencidas = 47
   eventos). Idea: un evento por **tema/materia** con la fecha más próxima de sus tarjetas, como ya
   hacen las sugerencias del puente (`SuggestionService`: "Repasar {N} tarjetas de {tema}"). Coherente
   con el contrato ("un número a triar, nunca una lista de 47 que abrume"). Toca la zona de la Fase 9.

6. **Deuda cosmética: identificadores locales en español.** `[RIDER OPORTUNISTA]`
   No amerita change propio (CLAUDE.md: no renombrar código existente de paso si el cambio no lo
   exige). Viaja DENTRO de otros changes: se renombra solo lo que ese change ya toca. Pendiente el
   resto de módulos (`RoundsPage`, `ReviewPage`, `CardsEditor`, `methodology`, etc.). Avanzado en
   `pulidos-grupo-2-subjects` (SubjectPeekModal/SubjectPage/ImportIntoSubject).

7. **Puente ronda → repaso.** `[EN ESPERA — a propósito]`
   Llevar a `/repaso` precargadas las tarjetas falladas en una práctica. Condicionado a usar un
   tiempo el panel de tarjetas reportadas ("Revisar con IA" + autoreporte a las 3 fallas, ya
   existen) y ver si alcanza. Estado 2026-10-26: **aún no lo usas** → sigue en espera, no proponer
   sin ese dato de uso real.

8. **G7 — Remoto de GitHub.** `[PRIORITARIO pero DIFERIDO: cuando se vacíe lo de arriba]`
   Los commits solo viven en local y el HDD de `D:` venía fallando (el repo ya se trabaja desde
   `F:`). Falta `gh auth login -h github.com`, crear repo privado y empujar.

9. **Datos aislados por usuario (multi-tenant por fila).** `[NECESITA EXPLORE — DIFERIDO: antes de exponer a internet]`
   Hoy hay login + JWT real y `[Authorize]` en todos los controllers, pero NINGUNA entidad del
   dominio tiene `UserId`: todos los usuarios comparten el mismo pozo de datos (ej. `GetAllAsync`
   devuelve TODAS las materias, sin filtrar por dueño). Mientras seas el único que escribe no hay
   problema. El **punto de no retorno** es cuando una SEGUNDA persona cree datos en el pozo común:
   ahí ya no se sabe qué fila es de quién y separar deja de ser limpio. Explore 2026-10-29 dejó
   tres niveles, de más barato a más completo:
   (1) **seguro mínimo** = cerrar el registro para que nadie más escriba en tu pozo;
   (2) **poner el seam** = `UserId` en las entidades + filtro global de EF Core (`global query
   filter` por usuario actual) + atar lo existente a tu usuario (backfill trivial mientras seas el
   único); evita el dolor futuro sin construir flujos sociales;
   (3) **multi-usuario completo** = lo de (2) + invitaciones, registro abierto, quizá compartir.
   Recomendación del explore: el #2. Cuanto más crezca el código, más consultas "tráeme todo"
   habrá que retrofittear, así que el seam conviene ponerlo antes de seguir sumando features.

---

## Bloqueado / largo plazo

- **FSRS + vista de grafo** (Fase 5.5): entrenar FSRS con `ReviewLog` real + vista de grafo de
  `NoteLink`. Bloqueada hasta autorizar librerías (D-29/D-30) y acumular semanas de `ReviewLog`.
- **Conexión Chunker ↔ Obsidian (Second Brain)** — estudio de diseño (explore 2026-10-17). Irving
  aún no usa Obsidian; el formato final del round-trip no está cerrado. **Absorbe las 2 fugas del
  round-trip de notas** (confinadas a `MarkdownParser`/`NoteMarkdownExporter`): (1) las líneas `---`
  que hoy se comen al reimportar; (2) los tags que cambian de mayúscula a minúscula. No tocar hasta
  diseñar la conexión completa.
- **Componentes propios para popups nativos** (`select`, calendario, reloj) — *sugerencia futura.*
  Hoy se conservan los nativos. Estilarlos pide componentes propios: es un change grande con su
  propio explore, NO un pulido, y **ojo con accesibilidad** (los nativos ya la dan gratis). Se hace
  solo si algún día Irving lo quiere.
- **Chunker en el celular + sincronización** (explore `flujos-diarios-completos`, 2026-11-06).
  Irving quiere usarlo en el celular, instalado (no solo por navegador), y sincronizar con la
  computadora lo que estudió. Hoy la app es local (Servicio de Windows + SQLite). Análisis
  pendiente: cómo instalarla en el celular, dónde vive la base y cómo se reconcilian los cambios.
  Incluye **D10** de SUGERENCIAS-FLUJOS (acciones de sesión abajo, objetivos de 44 px, medir T1/T5/T6
  a 375 px). Lo que más rendiría primero es el repaso, por ser corto.
- **Del PRD original, aún fuera:** búsqueda en transcripciones (SQLite FTS5) · heatmap de actividad ·
  "materias que evito" · sincronización automática del vault (Local REST API de Obsidian) ·
  palacio de memoria.

---

## Para el planificador (otro proyecto, aún no existe)

- **Puente y materias en pausa:** durante la pausa, ninguna sugerencia de esa materia; durante el
  regreso, solo las del plan del día. No cambia el JSON del contrato: resolver con una *Aclaración*
  en `CONTRATO-PUENTE.md` o negociar.
- **B2 — Fecha en la sugerencia** ("Repaso atrasado desde el {fecha}"): requiere un campo nuevo en
  el JSON del contrato; negociar. (La UI ya dice "Repaso atrasado"/"para repasar hoy".)
- **Aviso B4 (ya implementado, solo informar):** el criterio de "vencida" se mide ahora **por
  tarjeta** (cada una con su intervalo), no por el intervalo mayor del tema. El `CONTRATO-PUENTE.md`
  no cambió (ya anticipaba que es algoritmo interno), pero el planificador debe saber que una tarjeta
  de intervalo chico atrasada ya NO queda tapada por otra de intervalo grande del mismo tema.

---

## Huecos conocidos (deuda pasiva viva — no en la carrera de prioridad)

- **Tarjetas con medianoche UTC** importadas antes del cambio se ven un día antes (cosmético, sin
  migración). *Explore 2026-10-24: se decidió NO corregir.*
- **`Note.Difficulty`** se captura pero **no se usa** en ninguna selección (a diferencia de
  `Topic.Difficulty`). *Lección del bug #11: al reutilizar un campo, verificar que algo lo escriba y
  algo lo lea.*
- **Vocabulario interno "bitácora":** la UI ya dice "Registro" (hecho); comentarios, campo `Journal`,
  ruta `/bitacora`, clases y el literal del export se quedan como están (congelados, previsto por
  GLOSARIO). Un lector nuevo puede confundirse; renombrar sería una pasada cosmética aparte.
- **`ImportLog.Conflicts` siempre 0** (detección de conflictos bilaterales = futuro).
- **`ReviewLog` vacío / tiempos reales null:** `velocidadRepaso` sigue en `"respaldo"` hasta acumular
  ~20 repasos nuevos; `ActualFocusSec`/`ActualNotesSec` son NULL en sesiones anteriores a la Fase 7.
- **Candidatos anotados al cerrar fases previas (sin decidir):** vista "diario del día" cruzando
  bitácoras de todos los proyectos/materias (se descartó en Fase 12 para no mezclar Estudio y
  Trabajo); recordatorio del techo diario (~4 h de foco); extender la apertura con objetivo también
  al modo Estudio; empujar los `Pendiente` de trabajo a Google Tasks; registrar en el calendario las
  sesiones ya hechas (bitácora); barrer eventos huérfanos en Google si se borró la tarjeta entre
  sincronizaciones.
