# Design

## Context

El `DashboardPage` actual renderiza, además del muro de botones, tres paneles
que NO son botones y son fáciles de dejar huérfanos: "Plan de hoy",
"Notas sin tarjeta" (cierre de ciclo, Fase 11.1) y las estadísticas globales.
Ver `proposal.md` para el motivo. Este documento fija el mapa de navegación y
los guardrails de metodología que el apply debe respetar.

## Mapa de información

```
HUB (ruta /)
  [ Materias · N | Proyectos · M ]        selector segmentado, recuerda la pestaña
  grilla de tarjetas (2–3 col / 1 en móvil)
    tarjeta: nombre · color · pomodoros · estimado-vs-real · [▶ iniciar] · [eliminar]
    + Nueva materia / + Nuevo proyecto
  Bloque global compacto
    racha · pomodoros hoy · repasos hoy
    [Repasar hoy (todo)] [Intercalar] [Planificar mañana]
    Plan de hoy (si hay) · Notas sin tarjeta (si hay)
  Otros (discreto)
    [Metodología] [Ajustes] [Puente] [Importar]

MATERIA (ruta nueva, p.ej. /materia/:id)
  [ Empezar a estudiar ]                   materia YA seleccionada
  estadísticas informativas: pomodoros · estimado-vs-real
  [Repasar] [Rondas] [Bancos] [Biblioteca] [Métricas] [Videos]   de esta materia

PROYECTO (ruta nueva, p.ej. /proyecto/:id)
  [ Empezar bloque ]                       objetivo + estimado (flujo de trabajo existente)
  [Bitácora] [Pendientes] [Métricas] [Biblioteca]
```

## Decisiones

- **Selector segmentado, no combo box.** El combo esconde la otra lista y
  reintroduce un paso; el segmentado con contador deja ver que existen materias
  Y proyectos sin perder ninguno al fondo.
- **Tarjetas en grilla, no filas.** Con 20 materias una grilla se escanea de un
  golpe; una lista vertical se vuelve interminable.
- **Materia y proyecto comparten modelo** (`Subject` con `Study`/`Work`); cambia
  el flujo, no la entidad. La pantalla de detalle se adapta al tipo.
- **Repaso con dos entradas, no una.** "Repasar hoy (todo)" en el hub (mezcla
  materias) + "Repasar esta materia" en el detalle. El por-materia necesita
  backend (pendiente); hasta entonces el botón de la materia puede llevar al
  repaso global o quedar deshabilitado con su motivo (decidir en apply).
- **Datos por tarjeta: solo los existentes.** Pomodoros y estimado-vs-real. Los
  repasos pendientes y el próximo reposo por materia quedan para el change de
  backend; la tarjeta no los muestra todavía (no inventar un dato vacío).
- **`design.md` se crea** (y no se saltó como en `add-design-tokens`) porque es
  un cambio transversal: introduce un patrón de navegación nuevo y toca muchas
  pantallas.

## Guardrails de metodología (LHTL) — el apply NO los puede romper

- **Repaso global se queda** (intercalado, ficha 7): la cola mezcla materias a
  propósito; perder esa mezcla rompería el principio.
- **"Notas sin tarjeta" sigue visible** (cierre elaboración→recuperación, Fase
  11.1): es "la fuga más silenciosa del sistema"; va en el bloque global.
- **Enlace a Planificar desde el cierre del pomodoro sobrevive** (ritual
  nocturno, ficha 18).
- **Intercalar queda en el hub**, no dentro de una materia (cruza materias por
  definición).
- **Racha global, no por materia** (hábitos, ficha 13).
- **Sin métricas de producto** en la tarjeta (proceso vs. producto, ficha 14):
  pomodoros y minutos sí; "% de materia completada" o "temas terminados" no.
- **No tocar `CONTRATO-PUENTE.md`**: el Puente solo se mueve de lugar (a "Otros");
  su contrato no cambia.

## Riesgos

- **Un panel huérfano.** Mitigado con checks explícitos en `tasks.md` de que
  "Plan de hoy", "Notas sin tarjeta" y stats tienen nuevo hogar.
- **Un paso de más antes de estudiar.** Mitigado con orden por recencia
  (pendiente de backend) y el botón de inicio directo en la tarjeta.
- **Enlaces internos rotos** al mover rutas. Mitigado revisando los enlaces de
  Metodología y del cierre del pomodoro.

## Open Questions

- Rutas exactas de las nuevas pantallas (`/materia/:id` vs `/subjects/:id`) — se
  fija en apply, siguiendo la convención de rutas existente.
- Botón "Repasar esta materia" hasta que exista el filtro: ¿lleva al global o se
  deshabilita con motivo? — decidir en apply.
