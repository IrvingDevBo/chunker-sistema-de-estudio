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

1. **note-pomodoro-origin — marca con/sin pomodoro por nota.** `[LISTO PARA PROPOSE]`
   Solo el ORIGEN de la nota, NO estadísticas de tiempo. Campo nullable `Note.PomodoroSessionId`
   (migración sin backfill); en la fase de notas del pomodoro se llena solo con `estado.sessionId`
   (ya disponible en `NotesPhase.tsx`); badge "Creada en un pomodoro del … (tema)" / "Creada sin
   pomodoro". Notas de librería/import/curso quedan en `null`. Las notas existentes salen todas
   "sin pomodoro" (opción B, sin reconstruir historial). *Fuera a propósito:* minutos/estadísticas
   por nota (tensiona LHTL ficha 14). *LHTL: limpio* (procedencia neutra). Decidido en explore
   2026-10-16, reconfirmado 2026-10-26. Lleva de rider la deuda cosmética de identificadores
   españoles de los archivos que toque (ver ítem 7).

2. **visual-polish-post-unify — pulidos visuales que dejó `unify-design-system`.** `[LISTO PARA PROPOSE]`
   Dos retoques CSS, cero comportamiento de datos (deltas en `visual-theme`/`app-navigation`):
   - **Indicador activo del menú "Más"** (`.app-nav-menu a.activa`, `index.css`): hoy subraya con
     `box-shadow` inset; el spec pide "columna de luz, sin subrayado" → mismo tratamiento que los
     enlaces de nivel 1.
   - **Acciones `ghost danger`** (borrar materia/tema/nota/video/mezcla, apagar recordatorios):
     hoy solo borde + rojo al hover. Decisión 2026-10-26: **texto rojo SIEMPRE + tinte suave**
     (se leen como destructivas de entrada, sin gritar). *LHTL: limpio* (chrome; ayuda a reconocer
     lo destructivo). Lleva de rider la deuda cosmética de identificadores (ver ítem 7).

3. **Rutas `D:\` en docs → F:.** `[EDICIÓN DIRECTA, con el próximo change]`
   `COMANDOS.md` (×1), `INSTALACION.md` (×6), `README.md` (×2) dicen `cd D:\SistemaParaEstudiar`;
   la copia activa es `F:\01 Sistemas\SistemaParaEstudiar`. No es change ni spec; edición directa
   a la ruta F: literal. Hacer de paso con el siguiente cambio.

4. **Exportar `Card.Metaphor` a Obsidian.** `[NECESITA EXPLORE]`
   Sin romper el contrato `Pregunta :: Respuesta ^marker` del plugin Spaced Repetition (pendiente
   desde la Fase 7). Hoy la metáfora vive solo en la app (y la reimportación la conserva).

5. **App bilingüe (i18n) con botón de idioma.** `[NECESITA EXPLORE]`
   Semilla: `GLOSARIO.md` ya tiene la tabla español↔inglés de los términos de dominio renombrados.

6. **Evento de Google Calendar por tema, no por tarjeta.** `[NECESITA EXPLORE — candidato propio]`
   `CalendarSynchronizer` crea un evento POR TARJETA en la ventana de 14 días (47 vencidas = 47
   eventos). Idea: un evento por **tema/materia** con la fecha más próxima de sus tarjetas, como ya
   hacen las sugerencias del puente (`SuggestionService`: "Repasar {N} tarjetas de {tema}"). Coherente
   con el contrato ("un número a triar, nunca una lista de 47 que abrume"). Toca la zona de la Fase 9.

7. **Deuda cosmética: identificadores locales en español.** `[RIDER OPORTUNISTA]`
   No amerita change propio (CLAUDE.md: no renombrar código existente de paso si el cambio no lo
   exige). Viaja DENTRO de otros changes: se renombra solo lo que ese change ya toca. Pendiente el
   resto de módulos (`RoundsPage`, `ReviewPage`, `CardsEditor`, `methodology`, etc.). Avanzado en
   `pulidos-grupo-2-subjects` (SubjectPeekModal/SubjectPage/ImportIntoSubject).

8. **Puente ronda → repaso.** `[EN ESPERA — a propósito]`
   Llevar a `/repaso` precargadas las tarjetas falladas en una práctica. Condicionado a usar un
   tiempo el panel de tarjetas reportadas ("Revisar con IA" + autoreporte a las 3 fallas, ya
   existen) y ver si alcanza. Estado 2026-10-26: **aún no lo usas** → sigue en espera, no proponer
   sin ese dato de uso real.

9. **G7 — Remoto de GitHub.** `[PRIORITARIO pero DIFERIDO: cuando se vacíe lo de arriba]`
   Los commits solo viven en local y el HDD de `D:` venía fallando (el repo ya se trabaja desde
   `F:`). Falta `gh auth login -h github.com`, crear repo privado y empujar.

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
- **Datos no scoped por usuario:** ninguna entidad tiene `UserId` (coherente con "local-first, un
  solo usuario"); tenerlo presente antes de exponer el puerto fuera de la máquina.
- **`ReviewLog` vacío / tiempos reales null:** `velocidadRepaso` sigue en `"respaldo"` hasta acumular
  ~20 repasos nuevos; `ActualFocusSec`/`ActualNotesSec` son NULL en sesiones anteriores a la Fase 7.
- **Candidatos anotados al cerrar fases previas (sin decidir):** vista "diario del día" cruzando
  bitácoras de todos los proyectos/materias (se descartó en Fase 12 para no mezclar Estudio y
  Trabajo); recordatorio del techo diario (~4 h de foco); extender la apertura con objetivo también
  al modo Estudio; empujar los `Pendiente` de trabajo a Google Tasks; registrar en el calendario las
  sesiones ya hechas (bitácora); barrer eventos huérfanos en Google si se borró la tarjeta entre
  sincronizaciones.
