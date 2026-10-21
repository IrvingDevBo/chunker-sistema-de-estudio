<!--
CONTRATO COMPARTIDO con el proyecto Second Brain (vault de Obsidian).
Cerrado el 2026-10-21. Es un contrato NEGOCIADO entre dos sistemas: NO se cambia
unilateralmente (mismo criterio que CONTRATO-PUENTE.md). Si una feature de Chunker
lo necesita, se para y se renegocia con el Second Brain, no se edita de un lado.
Este documento es la especificación acordada; Chunker implementa su lado (la
entrada, Parte 1, y la importación del Flujo B, Parte 3) contra esto.
-->

# Chunker ↔ Second Brain — Especificación de integración (v1)

Documento autocontenido. Puede entregarse tal cual a **Chunker** (lado de entrada,
Parte 1) y al **generador externo** (Flujo B, Parte 3). Se entiende sin el hilo de
conversación que lo originó.

Prosa en español; nombres de campos, valores y código en inglés (el vault usa
inglés para la estructura).

---

## Arquitectura de tres roles (sin solapamiento)

- **Chunker** = estudiar (dictado de memoria) y repasar (SM-2). Tiene **modo Estudio
  y modo Trabajo**. Deposita material ya verificado en el Second Brain. Único que repasa.
- **Second Brain (vault en Obsidian)** = biblioteca: archiva, coloca, indexa, teje
  enlaces, cruza dominios, responde queries y **entrega paquetes de conocimiento**.
  Guarda MÁS que lo de Chunker (personal, referencia, etc.). No estudia, no repasa,
  no inventa conocimiento.
- **Generador externo** (proyecto Claude aparte) = redacta rondas de preguntas a
  partir del paquete que le da el vault. No crawlea el vault.

---

## 0. Reglas inviolables (no son formato; son principios)

1. Todo lo que Chunker deposita entra como **material fuente** (`type: source`),
   NUNCA como nota de estudio del vault.
2. **Texto inerte**: jamás `#flashcards`, `::` ni `^marker`. Lo depositado es para
   archivar y cruzar, no para el motor de repaso del vault.
3. Identidad estable: cada artefacto lleva `origin_id: chunker-<guid>` que no cambia
   entre reenvíos. `origin: chunker`.
4. Idioma desconocido → `lang: und`. El vault lo resuelve a `en`/`es`.
5. "Deja el archivo y olvídate": no hay llamadas en vivo. El vault procesa en su pasada.
6. Solo material **verificado** (notas cuyas tarjetas ya fueron aprobadas). Nunca borradores.
7. El vault **no borra** nada. Correcciones = reenvío con el mismo `origin_id`.

---

## 1. Artefactos de entrada (Chunker → vault)

Tres tipos de artefacto, todos `type: source`, diferenciados por `source_kind`.
**Un artefacto = un archivo.** Las tarjetas y la metáfora van embebidas en la nota;
transcripciones y worklogs van en archivos aparte.

De Chunker se reciben las dos caras: **estudio** (`recalled-chunk`, `transcript`) y
**trabajo** (`worklog`).

Todos se depositan en la carpeta de entrada del vault (la ruta se configura en
Chunker). Escritura atómica: escribir a un temporal con extensión **no-`.md`**
(p. ej. `.md.tmp`) y luego `rename` al `.md` final.

Nombre de archivo: título descriptivo saneando los caracteres prohibidos
`/ \ : * ? " < > |`, con sufijo según el tipo:
- recalled-chunk → `<Título> (source).md`
- transcript     → `<Título del video> (transcript).md`
- worklog        → `<Título o fecha> (worklog).md`

### 1.1 Nota atómica — `source_kind: recalled-chunk`

```markdown
---
type: source
origin: chunker
origin_id: chunker-<guid>
source_kind: recalled-chunk
subject: <Materia>           # hint de clasificación
topic: <Tema>                # hint
tags: [react, hooks]         # planos, minúsculas, opcional
course_url: <url>            # opcional (fuente del material)
date: <CreatedAt YYYY-MM-DD>
lang: und
status: undistilled
chunker_links: [chunker-<guid>, chunker-<guid>]   # opcional: SOLO ids, nunca [[ ]]
---
# <Título>

## Content
<cuerpo dictado de memoria, texto plano>

## Metaphor (from Chunker — archive only)
<metáfora a nivel de nota, si existe>

## Q&A (generated in Chunker — archive only, do not review here)
- id: chunker-<card-guid>
  Q: ¿...?
  A: ...
- id: chunker-<card-guid>
  Q: ¿...?
  A: ...
```

Notas:
- El vault **NO destila** este artefacto (es recuerdo ya cuajado). Lo archiva y cruza.
- Las `Q&A` son datos inertes; alimentan el `existing_qa` del Flujo B. Nunca se
  convierten a flashcards nativas.
- Omite secciones que no apliquen (sin metáfora / sin tarjetas → sin esa sección).
  Nada de secciones vacías.
- **Recortado:** NO se envían `difficulty` ni `updated` (metadato de motor; git ya
  registra cambios en el vault).

### 1.2 Transcripción de video — `source_kind: transcript`

Materia prima cruda, distinta del chunk. Archivo propio.

```markdown
---
type: source
origin: chunker
origin_id: chunker-<guid>
source_kind: transcript
subject: <Materia>
topic: <Tema>                # opcional
video_title: <título>
video_url: <url>             # opcional
video_platform: <plataforma> # opcional
video_location: <ruta/disco externo>   # opcional: dónde está el archivo físico
date: <YYYY-MM-DD>
lang: und
status: undistilled
---
# <Título del video>

## Transcript
<texto de la transcripción>
```

Notas:
- A la transcripción el vault **SÍ** puede aplicarle destilación/resaltado (es cruda).
- El video físico nunca entra al vault; solo su `video_location` como referencia.
- Si un chunk salió de este video, relaciónalos vía `chunker_links` (el vault teje el enlace).

### 1.3 Bitácora de trabajo — `source_kind: worklog`  (modo Trabajo de Chunker)

```markdown
---
type: source
origin: chunker
origin_id: chunker-<guid>
source_kind: worklog
subject: <Materia/Proyecto>
topic: <Tema/Tarea>          # opcional
goal: <objetivo del bloque>  # opcional
achieved: true | false       # opcional (done/not-done, no es métrica agregada)
date: <YYYY-MM-DD>
lang: und
status: undistilled
---
# <Título o fecha del bloque>

## Worklog
<qué hice / qué encontré>
```

Nota: se archiva en el subject de trabajo correspondiente, como contexto de cruce
(propuesta de trabajo ↔ curso ↔ lo hecho).

### 1.4 Idempotencia y política de colisión de `origin_id`

Mismo `origin_id` entre reenvíos. Reenviar solo si el contenido cambió. Al llegar un
`origin_id` que ya existe:
- Si la nota sigue en la carpeta de entrada y `status: undistilled` → se actualiza en
  el sitio (incluye el set de tarjetas: una tarjeta borrada desaparece porque ya no
  viene en el set; una editada se reemplaza).
- Si la nota ya se procesó/movió → NO se sobrescribe: el vault crea `<Título> (source v2).md`
  con `supersedes: <origin_id previo>`, enlazada a la anterior, y la marca para revisión.

`supersedes` lo emite **el vault**, nunca Chunker. Chunker solo reenvía con el mismo id.

**Identidad por `origin_id` y renombrado del propio depósito.** El vault identifica las
notas externas SOLO por `origin_id` (frontmatter), nunca por el nombre de archivo (no
mantiene índice ni caché por nombre). Por eso Chunker puede **renombrar o quitar su
propio depósito** mientras siga en la carpeta de entrada y `status: undistilled` (p. ej.
cuando cambia el título de la nota y con él el nombre de archivo), para mantener **un
archivo por `origin_id`** — es best-effort y tolera que el vault ya lo haya procesado.
Frontera: una vez que el vault procesa o mueve la nota, es del vault y Chunker no la toca;
si cambió después, Chunker reenvía con el MISMO `origin_id` y aplica la regla de arriba
(`(source v2)` + `supersedes`).

### 1.5 Nota de referencia — `source_kind: reference`

Material de referencia/configuración que **no pasó por recuerdo activo** y no tiene
tarjetas (p. ej. una configuración, un dato que no se memoriza). A diferencia de
`recalled-chunk`, NO es un recuerdo cuajado: el vault **SÍ** puede destilarlo/resaltarlo
(mismo trato que `transcript`; el único que no se destila sigue siendo `recalled-chunk`).

```markdown
---
type: source
origin: chunker
origin_id: chunker-<guid>
source_kind: reference
subject: <Materia/Proyecto>
topic: <Tema>                # opcional
tags: [docker, config]       # opcional
course_url: <url>            # opcional
date: <YYYY-MM-DD>
lang: und
status: undistilled
---
# <Título>

## Content
<cuerpo, texto plano>

## References
<enlaces o fuentes, opcional>
```

Notas:
- SIN `## Q&A` (no hay tarjetas) y SIN metáfora.
- Nombre de archivo: `<Título> (reference).md`.
- Routing en el vault: igual que los demás, por `subject` + `source_kind`.

---

## 2. Cómo se guarda e indexa (lado vault — informativo)

- **Chunker deposita plano**, un archivo por artefacto. No crea carpetas, hubs ni enlaces.
- **El vault construye la capa de índice**: carpeta por materia (`subject`), nota
  índice del subject, **hub por tema/curso** (mapa de `[[links]]`) y los `[[wikilinks]]`.
- Recuperación de bajo costo: escanear frontmatter → leer el hub (pequeño) → abrir solo
  las notas citadas. Nunca se lee todo el vault.

---

## 3. Flujo B — recuperar conocimiento y generar preguntas

Dos cosas **independientes y desacopladas**. La generación NO depende de si el
material vino de Chunker: funciona sobre cualquier conocimiento del vault (de Chunker
o escrito directo por Irving).

### 3.1 Operación A — Recuperar conocimiento (uso general)

Se pide "recupera mi información sobre X" / "arma el paquete de X". El vault reúne
**solo las notas de ese tema** (puede cruzar estudio + trabajo + lo demás) y emite un
**paquete de conocimiento neutro**: un `.md` acotado en `99 Exports/`. Sirve para
consultar, cruzar o estudiar. No lleva nada de Chunker embebido.

Archivo: `99 Exports/knowledge-<tema>-<fecha>.md`

Ejemplo (indentado para no anidar bloques de código; en el archivo real no va indentado):

    ---
    package: knowledge-package
    subject: React
    topic: Hooks
    generated_at: 2026-10-21
    ---
    # Knowledge package — React / Hooks

    ## What this is
    Recuperación acotada del conocimiento del vault sobre este tema.

    ## Knowledge (crossed notes)
    ### [[useEffect cleanup]]  (origin_id si lo tiene)
    <cuerpo ## Content de la nota>

    ### [[useState basics]]
    <cuerpo de la nota>

    ## Synthesis (optional, cited)
    <síntesis del vault con citas [[links]], si aporta contexto>

### 3.2 Operación B — Generar preguntas para Chunker (comando explícito)

NO es automático ni se ofrece dentro del paquete. Es un **comando que Irving escribe
cuando quiere**, documentado en el README del vault. Funciona sobre cualquier tema,
tenga o no origen Chunker.

- Disparador (ejemplo, va en el README): **«genera preguntas para Chunker sobre X»**
  (o «…a partir del paquete de X»).
- Comportamiento:
  1. El vault recupera el conocimiento del tema (reusa la Operación A).
  2. Genera preguntas **ancladas solo a lo que dicen las notas** (no inventa),
     prioriza las transversales.
  3. Si el tema **tiene** tarjetas de Chunker archivadas, **deduplica** contra ellas.
  4. Entrega la **ronda** en el formato de salida (3.3), como `.json` en `99 Exports/`.
- El **formato de salida vive registrado en el README** (y en 3.3), una sola vez; no
  se incrusta condicionalmente en cada paquete.

Nota: generar esta ronda es un **export** opt-in; no es escribir una nota `study` ni
flashcards nativas del vault. Queda fuera del `#flashcards` del vault.

### 3.3 La ronda que Chunker importa (formato de salida)

Un `.json` en `99 Exports/round-<tema>-<fecha>.json`:

    {
      "round_id": "gen-round-<fecha>-<tema>",
      "subject": "React",
      "topic": "Hooks",
      "generated_at": "YYYY-MM-DD",
      "origin": "second-brain",
      "items": [
        {
          "id": "gen-<guid>",
          "question": "…",
          "expected_answer": "…",
          "subject": "React",
          "topic": "Hooks",
          "source_refs": ["<origin_id o título de nota>", "…"]
        }
      ]
    }

### 3.4 Dedup y marcas de origen (anti-bucle)

- Lo generado para Chunker lleva `origin: second-brain` e `id: gen-<guid>`.
- Lo que produce Chunker lleva `origin: chunker`.
- Ninguno reingesta lo del otro. Chunker repasa las externas separadas de sus tarjetas.
- La dedup contra lo tuyo se habilita porque, cuando el tema tiene tarjetas de Chunker
  archivadas en el vault, el vault las usa como referencia al generar.

---

## 4. Qué NO se envía (se mantiene fuera)

Estado del repaso (SM-2), historial de repasos y de rondas, recordatorios,
distracciones, planes diarios, hashes internos, ids internos que no sean
`chunker-<guid>`, y los campos recortados `difficulty` y `updated`. Es motor y
metadato, no conocimiento.
