# 📑 Inventario de documentos — Chunker

> **Para qué sirve:** saber qué documento existe, para qué, **quién lo actualiza y cuándo**. La causa de los problemas que tuvimos (un PRD que proponía reconstruir lo hecho, dos copias del estado en desacuerdo) fue no tener esto claro.
>
> **Actualizado:** 2026-12-17 (solo la fila del README, hoy `GUIA-TECNICA.md`). El resto del inventario se revisó por última vez con el sistema en **v0.12** (Fase 12: bitácora de Estudio y exportación por materia).

---

## 1. Los dos tipos de documento (esta distinción es la clave)

| Tipo | Regla | Cuáles |
|---|---|---|
| **📚 ADITIVOS** — historia del proyecto | **Nunca se borra** contenido. Se AGREGA un bloque "Novedades vX.Y" al cerrar cada fase. | README, CONCEPTOS, ARQUITECTURA, COMANDOS |
| **📸 SNAPSHOT** — foto del presente | **Se REESCRIBEN** para reflejar el estado actual. Si envejecen, hacen daño (generan PRDs que reconstruyen lo hecho). | ESTADO-DEL-SISTEMA, INVENTARIO-DOCUMENTOS (este) |
| **📜 HISTÓRICOS** — encargos y análisis | No se tocan (salvo una nota de estado al inicio). Son el registro de qué se pidió y por qué. | PRD-FASE-5, INSTRUCCIONES-CLAUDE-CODE, EVALUACION-PRINCIPIOS-LHTL |
| **🛠️ OPERATIVOS** — para hacer cosas | Se actualizan cuando cambia el procedimiento. | INSTALACION, METODOLOGIA-PROYECTOS, scripts/README |
| **🤝 COMPARTIDOS** — frontera con otro proyecto | Viven en DOS repos. No se cambian por un lado solo: si cambia el contrato, se actualiza en ambos y se avisa al otro proyecto. | CONTRATO-PUENTE |

> ⚠️ **La lección más cara de la Fase 5:** el `ESTADO-DEL-SISTEMA` se quedó en v0.4 durante toda la fase. Es el documento que alimenta el chat de PRDs — desactualizado, produce PRDs equivocados. **Es el primero que hay que actualizar al cerrar una fase.**

---

## 2. Inventario completo

| Documento | Tipo | Propósito | Estado |
|---|---|---|---|
| `GUIA-TECNICA.md` (antes `README.md`) | 📚 Aditivo | Cómo levantar y probar. Novedades v0.2 → v0.12 | ✅ v0.12 |
| `CONCEPTOS.md` | 📚 Aditivo | Cada patrón/concepto/librería: qué, dónde, por qué. **98 decisiones de alcance** + **18 bugs/trampas instructivas** | ✅ v0.12 |
| `ARQUITECTURA.md` | 📚 Aditivo | Diagramas Mermaid: capas, ER, flujos, despliegue, máquina de estados del ciclo (2 ramas), flujo del puente, ciclo de una marca de ronda, dos salidas del foco | ✅ v0.12 |
| `COMANDOS.md` | 📚 Aditivo | Comandos en orden, **incluidos los que fallaron** y su corrección (16 notas) | ✅ v0.12 |
| `ESTADO-DEL-SISTEMA.md` | 📸 Snapshot | **Contexto para generar PRDs.** Modelo de datos, API, rutas, decisiones, forma de trabajo | ✅ v0.12 |
| `BACKLOG.md` | 📸 Snapshot | Ideas candidatas y huecos conocidos para próximos PRDs (separado de los guardrails "no volver a proponer", que se quedan en ESTADO §13) | ✅ nuevo |
| `CONTRATO-PUENTE.md` | 🤝 Compartido | **Frontera Chunker ⇄ planificador** (Fase 10): quién es dueño de qué, qué viaja en `GET /api/puente`, reglas que el planificador debe respetar. Vive en AMBOS repos: si cambia, cambia en los dos | ✅ nuevo |
| `INSTALACION.md` | 🛠️ Operativo | Instalar en otra PC, traslado de datos, 13 errores reales + **Parte 6: conectar Google Calendar** | ✅ v0.9 |
| `METODOLOGIA-PROYECTOS.md` | 🛠️ Operativo | Cómo arrancar un proyecto NUEVO de otro tema con este método | ✅ nuevo |
| `INVENTARIO-DOCUMENTOS.md` | 📸 Snapshot | Este documento | ✅ nuevo |
| `EVALUACION-PRINCIPIOS-LHTL.md` | 📜 Histórico | Contraste contra las 20 herramientas del curso + sección "estado tras Fase 5" | ✅ actualizado |
| `PRD-FASE-5.md` | 📜 Histórico | Especificación de la Fase 5 | Sin tocar (correcto) |
| PRDs de las Fases 6 a 12 | 📜 Histórico | Encargos de esas fases (viven FUERA del repo: Descargas / outputs de Claude) | Sin tocar |
| `INSTRUCCIONES-CLAUDE-CODE.md` | 📜 Histórico | Encargo de la Fase 5 + **bloque "Estado de ejecución"** al inicio | ✅ con nota de estado |
| `scripts/README.md` | 🛠️ Operativo | Qué hace cada script de despliegue | ✅ correcto |
| ~~`ESTADO-DEL-SISTEMA-V2.md`~~ | — | **BORRADO** (2026-07-14): era v0.4, más viejo que el otro pese al nombre. Dos copias del estado = trampa | 🗑️ eliminado |

---

## 3. Qué se generó vs. qué se actualizó en la Fase 5

**Creados desde cero:**
- `INSTALACION.md`, `METODOLOGIA-PROYECTOS.md`, `INVENTARIO-DOCUMENTOS.md`
- `backend/Chunker.Api/appsettings.Production.json` (ruta absoluta del SQLite para el servicio)

**Actualizados:**
- README / CONCEPTOS / ARQUITECTURA / COMANDOS → bloques v0.5.1, v0.5.2, v0.5.3, v0.5.4, v0.5.6
- `ESTADO-DEL-SISTEMA.md` → reescrito v0.4 → **v0.5**
- `EVALUACION-PRINCIPIOS-LHTL.md` → sección "Estado tras la Fase 5" (trazabilidad de las 20 fichas actualizada)
- `INSTRUCCIONES-CLAUDE-CODE.md` → bloque "Estado de ejecución"

**Eliminado:** `ESTADO-DEL-SISTEMA-V2.md` (duplicado obsoleto).

---

## 4. 🔄 Qué debe actualizar el OTRO proyecto (el chat que genera PRDs)

Tu proyecto generador de PRDs trabaja con una copia de estos documentos. **Está desincronizado.** Para que produzca PRDs correctos:

### Reemplazar (obligatorio)
| Archivo en el proyecto de PRDs | Acción |
|---|---|
| `ESTADO-DEL-SISTEMA.md` (cualquier copia anterior) | **Sustituir por la v0.12 de este repo.** Es lo más importante: sin esto, propondrá reconstruir lo ya hecho. |
| `EVALUACION-PRINCIPIOS-LHTL.md` | Sustituir por la versión con la sección "Estado tras la Fase 5" (si no, marcará como ⛔ pendientes cosas ya hechas) |

### Borrar si existe
- Cualquier copia de `ESTADO-DEL-SISTEMA-V2.md` → duplicado obsoleto.

### Añadir
- `METODOLOGIA-PROYECTOS.md` → contiene la **forma de trabajo corregida** que debe aplicarse a los PRDs nuevos (agrupar sub-fases, una sola verificación).

### Lo que ese proyecto debe saber al escribir el próximo PRD
- **Lo único pendiente sigue siendo la 5.5** (FSRS + grafo), bloqueada por D-29/D-30 y falta de datos.
- **Ya no proponer:** bitácora de Estudio, exportar bitácora o todas las notas por materia (Fase 12); aviso de notas sin tarjeta, marcar problemas en la ronda, panel de tarjetas reportadas, edición de tarjetas, prompt de evaluación copiable, documentación de flujos (todo Fase 11); puente al planificador (Fase 10); práctica deliberada, hard-start, interleaving, anti-ilusión, planner nocturno, recordatorios, microtextos pedagógicos, Feynman, modo siempre encendido, bancos de preguntas, rondas de práctica, Turbo, señal de dominio, modo cronómetro/Flowtime, metáfora en tarjetas, render de código, modo trabajo/proyectos, objetivo y estimación por bloque, bitácora, pendientes por tarea, métricas estimado-vs-real. **Todo eso ya existe.**
- **El candidato natural de la próxima fase** es el **puente ronda → repaso** (llevar a `/repaso` precargadas las tarjetas que fallaste en la ronda): se discutió en la Fase 11 y se pospuso a propósito.
- **Huecos reales candidatos** (ver §13 del ESTADO): no hay UI para borrar/renombrar temas; `Note.Difficulty` se captura pero nadie la usa; `ImportLog.Conflicts` siempre 0; búsqueda en transcripciones; heatmap; sync automática del vault; re-importar la evaluación de Claude de una ronda.
- **⏳ Pendiente de la Fase 12:** renombrar la palabra "bitácora" por una más cotidiana (cambio transversal: UI, campo, fase `cierre`, rutas y docs; candidato a una fase de pulido).
- **⏳ Decisión pendiente:** cómo exportar `Card.Metaphor` a Obsidian sin romper el contrato `Pregunta :: Respuesta ^marker`.
- **Candidatos anotados en la Fase 8:** ~~exportar bitácoras a markdown~~ (hecho en la 12.3); vista "diario del día" (descartada a propósito en la Fase 12 para no mezclar Estudio y Trabajo, sigue siendo candidata); techo diario de foco; objetivo también en modo Estudio.
- **Regla nueva de formato de PRD:** si el PRD tiene varias sub-fases, indicar explícitamente que se implementan **agrupadas con una sola verificación al final**, no una por una.

---

## 5. Ritual al cerrar una fase (para no repetir los errores)

1. **Primero** actualiza `ESTADO-DEL-SISTEMA.md` (snapshot). ← el que se olvidó
2. Agrega "Novedades vX.Y" a README / CONCEPTOS / ARQUITECTURA / COMANDOS.
3. Registra las decisiones nuevas en el apéndice de CONCEPTOS y los bugs en COMANDOS.
4. Actualiza este inventario si nació o murió algún documento.
5. Sincroniza la copia del proyecto de PRDs (§4).
6. Limpia los datos de prueba.
