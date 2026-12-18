# 📥 FORMATO-CARGA-IA.md — Carga de un curso estudiado offline

> Define el formato de la feature *"carga en bloque + backdating"*, ya implementada.
> Pegas o subes este archivo en la página **Importar** (sección *"Cargar un curso
> estudiado offline"*) y el sistema crea la jerarquía completa y programa los repasos.
>
> Alineado con el parser real del sistema: las tarjetas usan `pregunta :: respuesta`
> (misma convención que el round-trip de Obsidian). Lo nuevo es la jerarquía
> completa (materia/tema) y la **fecha de estudio** para el repaso espaciado.
>
> ¿Buscas actualizar o crear tarjetas sueltas desde "Revisar con IA" (formato `---`/`===`
> con `^marcador`)? Eso es otra feature: ver
> [FORMATO-ACTUALIZAR-PREGUNTAS.md](FORMATO-ACTUALIZAR-PREGUNTAS.md).

---

## Para qué sirve

Estudiaste un curso **sin usar Chunker** (de viaje, otra computadora). Quieres volcarlo
después: notas + preguntas de repaso, y que el sistema **programe los repasos como si el
curso hubiera empezado el día que estudiaste**, no el día que subes el archivo.

Le pides a una IA que te ordene lo estudiado **en este formato**, lo guardas como `.md`,
y lo subes (o pegas) en **Importar → "Cargar un curso estudiado offline"**. El sistema
llama a `POST /api/import/course`, crea la jerarquía de una sola vez y te muestra un
resumen: la materia (indicando si es **nueva** o **reutilizada**) y los conteos de temas,
notas y tarjetas creados. Si el archivo no cumple el formato, no se crea nada y te muestra
el **motivo de rechazo**.

---

## Estructura del archivo

Un archivo `.md` por **materia** (o proyecto). Arriba, un bloque `---` con los datos de
la materia. Luego, los **temas** (`## Tema: ...`), y dentro de cada tema, una o más
**notas** (`### Nota: ...`) con su cuerpo y sus tarjetas de repaso.

```markdown
---
materia: Programación en React
tipo: Estudio            # Estudio (notas y repaso) o Trabajo (proyecto)
fecha-estudio: 2026-10-13   # cuándo lo estudiaste (YYYY-MM-DD). Ancla del repaso.
tags: [frontend, javascript]   # opcional
---

## Tema: Hooks

### Nota: Qué es useState
useState te da una variable que React "recuerda" entre renders y una función
para cambiarla. Cambiarla vuelve a dibujar el componente con el valor nuevo.
Lo escribo con mis palabras, como si se lo explicara a alguien.

**Metáfora:** es como un casillero con nombre: metes algo, y cada vez que lo
cambias, la clase entera se entera y se vuelve a acomodar.

#flashcards
¿Qué devuelve useState? :: Un par: el valor actual y una función para actualizarlo.
¿Qué pasa al llamar a la función de actualización? :: React re-renderiza el componente con el valor nuevo.

### Nota: useEffect en una frase
useEffect corre código DESPUÉS del render, para efectos secundarios
(pedir datos, suscribirse, timers). El array de dependencias decide cuándo re-corre.

#flashcards
¿Cuándo corre useEffect? :: Después del render del componente.
¿Para qué sirve el array de dependencias? :: Para decidir cuándo se vuelve a ejecutar el efecto.

## Tema: Estado derivado

### Nota: No guardes lo que puedes calcular
Si un valor se puede derivar de otro estado, calcúlalo al vuelo en el render
en vez de guardarlo en otro useState: menos fuentes de verdad, menos bugs.

#flashcards
¿Por qué evitar estado duplicado? :: Porque tener dos fuentes de verdad se desincroniza y genera bugs.
```

### Reglas del formato

- **`materia`** (obligatorio): nombre de la materia/proyecto. Si no existe, se crea; si
  ya existe, se le agregan los temas/notas.
- **`tipo`** (obligatorio): `Estudio` o `Trabajo`. En `Trabajo` **no se generan repasos**
  (no hay repetición espaciada para ejecutar; solo quedan las notas/bitácora).
- **`fecha-estudio`** (obligatorio para Estudio): `YYYY-MM-DD`. Desde aquí se calcula
  cuándo toca el **primer repaso**. Si estudiaste hace 2 días, el repaso cae casi ya;
  si fue hace una semana, cae pronto. No inventa aciertos: el primer repaso real lo haces tú.
- **`## Tema: <nombre>`**: agrupa notas. Si el tema no existe, se crea bajo la materia.
- **`### Nota: <título>`**: una idea atómica (un "chunk"). El texto que sigue es el cuerpo,
  **en tus palabras** (eso es recuerdo activo/elaboración; copiar y pegar no sirve).
- **`**Metáfora:** ...`** (opcional): una analogía corta. Vive solo en Chunker.
- **`#flashcards`**: debajo, una tarjeta por línea con `pregunta :: respuesta`.
  - Pregunta y respuesta en **una sola línea** cada tarjeta.
  - **No** pongas `^códigos` ni `id:` — esos los genera Chunker. Son contenido NUEVO.

---

## Prompt para pedírselo a la IA

> Copia esto y pégaselo a la IA junto con tus apuntes / lo que estudiaste:

```
Ordena lo que estudié en el formato Markdown de Chunker que te paso abajo.
Reglas:
- Un archivo por materia. Arriba, un bloque --- con: materia, tipo (Estudio o Trabajo),
  fecha-estudio (la fecha real en que estudié, formato YYYY-MM-DD) y tags opcionales.
- Agrupa en "## Tema: <nombre>" y dentro "### Nota: <título>".
- Cada nota: un párrafo breve EN MIS PALABRAS (no copies textual), explicando la idea
  como si me lo enseñaras. Una idea por nota (atómica).
- Metáfora opcional en una línea: **Metáfora:** ...
- Después de cada nota, una sección "#flashcards" con 2 a 4 preguntas de repaso,
  una por línea, con el formato: pregunta :: respuesta
  Las preguntas deben pedir RECORDAR algo concreto (no "¿qué opinas de...?").
- No inventes datos que yo no estudié. No pongas ids ni códigos ^.

Mis apuntes / lo que estudié:
[AQUÍ PEGAS TUS APUNTES]
```

---

## Qué NO entra (de momento)

- **Videos / transcripciones, enlaces entre notas (wikilinks):** se administran en la app,
  no por este archivo.
- **Trabajo con repaso:** un proyecto no genera repasos (no aplica la metodología).
