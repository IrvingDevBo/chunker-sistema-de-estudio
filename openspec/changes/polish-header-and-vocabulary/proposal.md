# Proposal

## Why

Al usar la app, Irving notó que el header y el fondo se funden con las tarjetas, sobre todo en modo claro. La causa es concreta: la barra usa el mismo `--surface` que las tarjetas, y la escalera de luz del modo claro apenas sube unos 4 puntos de luminosidad por nivel. Además, la barra desaparece al hacer scroll, no colapsa en pantallas angostas, y hay huecos de espaciado en el tablero. El vocabulario de la interfaz también confunde: una misma palabra nombra cosas distintas ("vencido", "pendiente") y una misma cosa tiene dos nombres ("Pendientes" / "cabos sueltos"). Se resuelve todo junto, con los pulidos de UI/UX del BACKLOG que tocan estas mismas pantallas, porque comparten tokens, la barra y los textos. Paleta y header se validaron antes con una vista previa en vivo sobre la app real.

## What Changes

**Capas de color y header**
- Escalera de luz más amplia en ambos temas. En modo claro, las tarjetas quedan claras con un tinte leve (~6 %) y el fondo sigue teñido.
- Header "pizarra" (`#1e3634`) igual en ambos temas, con texto y controles claros, subrayado activo en teal claro y sombra. No usa el acento: el teal brillante sigue reservado a la acción principal.

**Barra de navegación**
- La barra queda fija arriba al hacer scroll (sticky).
- Bajo 768 px se colapsa en un menú hamburguesa.
- El menú "Más" y la hamburguesa se cierran con Escape y con clic fuera.
- La barra se oculta mientras hay una sesión en curso de Repaso espaciado, Práctica o Intercalar, igual que en el pomodoro.
- Si el estudio recibe una fase desconocida, la barra vuelve a verse en vez de quedar oculta sin salida.

**Espaciados y contraste puntual**
- Se quitan los huecos sobrantes en "Otros", en "Nueva materia" y en el hero ("¿Cómo se usa esto?").
- Las opciones del menú "Más" llevan aire entre sí.
- El hover de la cabecera de nota en la Biblioteca recupera el contraste, y el del nombre de la materia en su tarjeta pierde la mancha oscura (misma causa).
- El botón "Videos" del hero queda centrado en vertical.

**Jerarquía de controles** (sumado durante el apply, tras una vista previa en vivo en ambos temas)
- Tres niveles de botón: primario (teal sólido con relieve), secundario (tinte teal diluido con relieve y hover visible en ambos temas) y terciario (solo borde).
- La tarjeta de materia se eleva al pasar el puntero, sin perder el color de su materia.
- Materias/Proyectos pasan a ser pestañas tipo carpeta unidas a la tarjeta, con el patrón accesible de pestañas (teclado y lector de pantalla).

**Vocabulario (solo texto visible)**
- "Bitácora" pasa a **"Registro"**: "Guardar en el registro", "Registro (opcional)", "Registro de sesiones", "Exportar registro".
- "cabos sueltos" pasa a **"Pendientes"**, el único nombre de esa lista.
- La urgencia `vencido` se muestra como **"Repaso atrasado"**, y "vencidas" en el repaso pasa a **"para repasar hoy"**.
- Rutas (`/bitacora`), datos guardados (`Journal`), el JSON del puente (`vencido`) y los literales de exportación **no cambian**.

**Pulidos de UX**
- Renombrar y borrar temas desde la página de la materia. Borrar pide confirmación y dice qué se pierde. El backend ya tiene los endpoints.
- Biblioteca: microtexto "Intenta recordarla primero" junto a "Mostrar respuesta", y botón para volver a ocultarla.
- Pantalla "¿Qué repasamos?": se avisa que conviene evitar repetir en piloto automático.
- Práctica: cuando la ronda tendrá menos preguntas de las pedidas, el botón dice cuántas tendrá realmente. No se deshabilita, porque esa ronda es válida.
- Atajos del repaso: una tecla mantenida no repite la acción (no califica dos veces).

**Fuera de alcance:** selector de tema, i18n, y pausar una materia, que queda anotado en el BACKLOG como candidato propio.

## Capabilities

### New Capabilities

(ninguna)

### Modified Capabilities

- `visual-theme`: la escalera de luz pide tinte leve en las tarjetas de modo claro. Se agrega un header de marca neutro ("pizarra"), igual en ambos temas, con contraste AA y sin usar el acento. El acento sólido queda solo para la acción principal y los secundarios pueden llevar un tinte diluido. Se agregan tres niveles de botón con respuesta al puntero, y la tarjeta de materia que se eleva.
- `app-navigation`: barra fija al hacer scroll, menú colapsado en pantallas angostas, cierre de menús con Escape/clic fuera, barra oculta durante las sesiones de repaso, práctica e intercalado, y salida segura ante una fase desconocida.
- `ui-language`: un nombre por concepto en la interfaz (Registro, Pendientes, Repaso atrasado, "para repasar hoy").
- `note-library`: microtexto de recuperación y opción de volver a ocultar una respuesta revelada.
- `review-session`: una tecla mantenida no repite la acción del atajo.
- `study-phases`: el botón para empezar una ronda indica el número real de preguntas cuando es menor que el pedido.
- `subject-study-ui`: renombrar y borrar temas desde la página de la materia, aviso contra el repaso en piloto automático al elegir qué repasar, y Materias/Proyectos como pestañas accesibles.

## Impact

- **Frontend:**
  - Tokens y estilos en `index.css`.
  - `AppNavigation` y `NavigationVisibilityContext`: hamburguesa, cierre de menús, ocultamiento.
  - `StudyPage`, `ReviewPage`, `RoundsPage` e `InterleavePage`: ocultar la barra en sesión.
  - `DashboardPage` (espaciados), `LibraryPage` y `CardsEditor` (registro, microtextos, Ocultar), `CierrePhase`, `EsperandoNotaPhase`, `PendingClosurePhase`, `ActionItemTask`, `BridgePage`, `ReviewLaunchPage` y `SubjectPage` (renombrar/borrar temas).
  - `useReviewShortcuts` (tecla mantenida).
  - Componente nuevo `shared/components/Tabs.tsx`, usado en `DashboardPage`.
  - Tests que buscan los textos viejos.
- **Backend:** sin cambios. `PUT` y `DELETE /topics/{id}` ya existen.
- **Puente:** sin impacto. Solo cambia la etiqueta visible de la urgencia; `CONTRATO-PUENTE.md` no se toca.
- **Docs:** `DISENO.md` (jerarquía de controles), `GLOSARIO.md` (nombre en UI de Bitácora y Pendiente) y `BACKLOG.md` (se quitan los ítems absorbidos).
