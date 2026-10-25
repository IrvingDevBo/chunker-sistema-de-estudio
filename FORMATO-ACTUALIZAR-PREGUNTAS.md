# 🔁 FORMATO-ACTUALIZAR-PREGUNTAS.md — Crear y actualizar tarjetas desde la IA

> Define el formato del importador **"Actualizar preguntas"** (spec `card-update-import`).
> Es el texto que pegas después de **"Revisar con IA"**: la IA te devuelve las tarjetas
> en este formato y Chunker las crea o actualiza, con una **vista previa** antes de guardar.
>
> Es distinto de [FORMATO-CARGA-IA.md](FORMATO-CARGA-IA.md) (carga de un curso entero, que
> usa `pregunta :: respuesta`). Aquí se usa el formato de **Bancos** (`---` / `===`) más una
> **primera línea de metadatos** opcional que ancla cada tarjeta a la que ya existe.

---

## Para qué sirve

Revisaste unas tarjetas con la IA (como **tutor**, no como autora). Te devuelve el texto
final con tus preguntas mejoradas, algunas nuevas y, si hizo falta, alguna **partida en dos**.
Lo pegas en **"Actualizar preguntas"** (en la nota, o al cerrar una práctica), ves la vista
previa —*"N se actualizan, M se crean, K sin cambios"*— y confirmas. El guardado es
**todo o nada**: si hay un error, no se guarda ninguna.

---

## Estructura del texto

- Las tarjetas se separan con una línea `===`.
- Dentro de cada tarjeta, una línea `---` separa **pregunta**, **respuesta** y una
  **metáfora opcional** (tercer segmento). Cada segmento puede tener varias líneas y bloques
  de código.
- La **primera línea** de una tarjeta **puede** ser una línea de metadatos:
  - `^<marcador>` — actualiza la tarjeta que tiene ese marcador (los **8 caracteres** del
    identificador de la tarjeta), esté en la nota que esté.
  - `^nueva-de <marcador>` — crea una tarjeta **nueva** en la nota de esa tarjeta (sirve para
    **partir** una tarjeta en dos).
  - Sin línea de metadatos — crea una tarjeta nueva en la **nota de destino** (solo al importar
    desde una nota; desde una práctica, sin marcador, es un error).

> El `<marcador>` lo pone Chunker junto a cada tarjeta al copiar "Revisar con IA". Tú no lo
> inventas: lo copia la IA en su respuesta para que sepamos a qué tarjeta corresponde.

### Ejemplo

<!-- Este bloque está cubierto por un test (CardUpdateFormatoDocTests): si lo cambias, ajusta el test. -->

```
^a1b2c3d4
¿Qué es un índice en una base de datos?
---
Una estructura que acelera las búsquedas a costa de espacio y de escrituras más lentas.
===
^nueva-de a1b2c3d4
¿Y un índice compuesto?
---
Cubre varias columnas en un orden; sirve para las consultas que filtran por ese prefijo.
===
¿Qué es una transacción ACID?
---
Un conjunto de operaciones que es atómico, consistente, aislado y durable.
---
Como mover dinero entre dos cuentas: o pasa todo, o no pasa nada.
```

En ese ejemplo: la primera tarjeta **se actualiza** (marcador `a1b2c3d4`), la segunda **se crea**
en la misma nota que la primera (`^nueva-de`), y la tercera **se crea** con metáfora.

---

## Reglas y errores

- **Marcador desconocido** (`^ffffffff` sin tarjeta) → error que nombra el marcador; **no** se
  crea una tarjeta en su lugar.
- **Marcador repetido** dos veces en el texto → error.
- **Marcador ambiguo** (coincide con más de una tarjeta) → error; nunca se adivina.
- **Tarjeta mal formada** (sin `---`, o con pregunta o respuesta vacía) → error con su número.
- **Sin marcador y sin nota de destino** (desde una práctica o el repaso) → error: esa tarjeta no
  sabe dónde ir.

Con cualquier error, **"Confirmar" se bloquea** y no se guarda nada.
