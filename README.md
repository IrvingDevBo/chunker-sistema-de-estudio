# Chunker

**Aplicación web para estudiar con método:** aplica los principios del curso *Learning How to Learn* (Barbara Oakley y Terrence Sejnowski) — foco y descanso alternados, recuerdo activo, repaso espaciado y *chunking* — y deja como subproducto un "segundo cerebro" en Obsidian.

La construí para mi propio estudio. También es mi laboratorio para trabajar **con agentes de IA de forma disciplinada**: yo planifico, especifico, reviso y decido; los agentes escriben código bajo esas reglas.

> © 2026 Irving Coronel. Todos los derechos reservados.
> Código publicado **solo como muestra de portafolio**: puedes leerlo y revisarlo, pero no copiarlo, redistribuirlo ni usarlo comercialmente sin permiso. Ver [`LICENSE`](LICENSE).

---

## Qué hace

- **Sesiones de estudio Pomodoro / Flowtime** con fases foco → notas → descanso, notas por voz y cierre guiado (qué aprendiste, qué tarjetas salen de ahí).
- **Repaso espaciado** con tarjetas (algoritmo SM-2), rondas de práctica, mezclas de varios temas y detección de "ilusión de competencia".
- **Lazo de tutor con IA:** la app genera prompts para que una IA *valide* tus notas y te pida reformular, sin reescribirlas por ti; luego importa las preguntas corregidas.
- **Modo Trabajo** para proyectos: objetivo y estimación al abrir, bitácora al cerrar, métricas de estimado vs. real.
- **Integraciones:** exportación a Obsidian (ida y vuelta), Google Calendar (OAuth, una vía) y una API de solo lectura para un planificador externo.

| Tablero | Ronda de práctica | Nota en la biblioteca |
|---|---|---|
| ![Tablero con las materias y el resumen del día](docs/capturas/tablero.jpg) | ![Pregunta de una ronda de práctica, respondida de memoria antes de ver la oficial](docs/capturas/ronda-practica.jpg) | ![Nota escrita con palabras propias, con su metáfora](docs/capturas/nota.jpg) |

*Capturas con datos de ejemplo.*

## Cómo está construido

| | |
|---|---|
| **Backend** | .NET 10 · ASP.NET Core · Clean Architecture (Domain → Application → Infrastructure → API) · EF Core + SQLite · JWT · FluentValidation |
| **Frontend** | React 19 · TypeScript · Vite · arquitectura por *features* |
| **Tests** | más de 700 tests de backend (xUnit) y casi 900 de frontend (Vitest), escritos **antes** del código en cada cambio de comportamiento |
| **Especificaciones** | 31 *specs* de capacidades y 28 cambios archivados con [OpenSpec](https://github.com/Fission-AI/OpenSpec) |

## Cómo trabajo con agentes de IA

No es *vibecoding*. Cada funcionalidad sigue el mismo flujo, documentado en [`CLAUDE.md`](CLAUDE.md):

1. **Explorar** — discuto la idea con el agente y la evalúo contra los principios de aprendizaje ([`EVALUACION-PRINCIPIOS-LHTL.md`](EVALUACION-PRINCIPIOS-LHTL.md)). Si una feature tensiona un principio, se discute antes de seguir.
2. **Proponer** — el agente redacta propuesta, diseño, *specs* con escenarios y tareas. **Yo las reviso y apruebo.**
3. **Aplicar con TDD** — cada escenario de la spec se vuelve un test en rojo **antes** del código. Uso subagentes con roles separados ([`.claude/agents/`](.claude/agents/)):
   - `coder` implementa (rojo → verde),
   - `tester` hace una pasada independiente buscando casos borde,
   - `tutor` revisa que el resultado siga siendo coherente con el propósito pedagógico.
4. **Revisar y commitear** — el agente se detiene en cada punto de control; reviso el diff y hago yo el commit.
5. **Archivar** — el cambio se archiva y sus specs pasan a ser la fuente de verdad del comportamiento ([`openspec/specs/`](openspec/specs/)).

Otras reglas que el agente respeta: verificar siempre contra una base de datos aislada (nunca la real; hay un *guard* en el arranque que lo impide), código en inglés y UI en español con un [glosario](GLOSARIO.md) de términos, y contratos con otros sistemas ([`CONTRATO-PUENTE.md`](CONTRATO-PUENTE.md)) que no se cambian sin negociar.

El historial de commits refleja ese ritmo: cada `feat:` viene precedido por su `spec:`, y los tests viajan en el mismo commit que el código que verifican.

## Evolución del proyecto

**Julio – octubre 2026 · Construcción por fases (v0.1 → v0.12).** Trabajando con Claude Code por fases y con PRDs, todavía sin specs ni TDD. Primero el MVP: login, ciclo Pomodoro, notas por *chunks*, repaso espaciado SM-2 e ida y vuelta con Obsidian. Después, fase por fase: práctica inteligente, bancos de preguntas, modo Trabajo, y los puentes a Google Calendar y a un planificador externo.

**Octubre 2026 · Cambio de método.** Con la app ya grande, la forma de trabajar se volvió el problema, así que adopté el flujo con specs (OpenSpec), TDD y subagentes con roles separados. Lo primero fue poner una red de tests de caracterización (tests que fijan cómo funciona el código antes de tocarlo) y pasar todo el código a inglés sin romper nada: la base de datos y el JSON de la API se mantuvieron intactos.

**Octubre – noviembre 2026 · Cuatro reestructuraciones del frontend:** sistema de diseño con *tokens*, navegación centrada en las materias, unificación visual de toda la app y simplificación de los flujos diarios. La última se **midió antes y después** (15 tareas reales, en clics y pantallas, más heurísticas de Nielsen). Por ejemplo, empezar el repaso del día pasó de 2 clics y 3 pantallas a 1 clic y 2 pantallas, y ninguna tarea empeoró. [Ver la medición](openspec/changes/archive/2026-11-06-flujos-diarios-completos/medicion.md).

**En paralelo, el backend:** una base de datos de prueba aislada, con un *guard* que impide arrancar contra la real; la urgencia de repaso calculada por tarjeta y no por grupo; la carga de cursos estudiados fuera de la app; y la exportación a un *vault* de Obsidian bajo un contrato negociado con ese otro sistema.

### Decisiones propias

- **Practicar no mueve el calendario del repaso.** Son dos cosas distintas: practicar es para mejorar las tarjetas; el repaso espaciado es para recordar a largo plazo.
- **La IA valida, no reescribe.** La app le pide a la IA que revise tus notas y te pida reformular, porque escribir con tus palabras es justamente lo que te hace aprender.
- **Cada funcionalidad se evalúa contra los principios de aprendizaje antes de construirse.** Si una idea los contradice, no entra sin discutirlo.
- **Local y simple:** un solo usuario y los datos en un archivo SQLite en tu propia computadora. La nube solo entra en integraciones opcionales, como Google Calendar.

## Por dónde mirar

- [`openspec/changes/archive/`](openspec/changes/archive/) — cada cambio con su propuesta, diseño, specs y tareas.
- [`backend/`](backend/) — Clean Architecture; la lógica de dominio (agenda SM-2, detección de ilusión, parsers) vive en `Chunker.Application`.
- [`frontend/src/features/`](frontend/src/features/) — una carpeta por funcionalidad.
- [`ARQUITECTURA.md`](ARQUITECTURA.md) y [`CONCEPTOS.md`](CONCEPTOS.md) — decisiones técnicas y conceptos, explicados.
- [`GUIA-TECNICA.md`](GUIA-TECNICA.md) — guía completa para levantar, probar y la historia del proyecto por fases.

## Cómo correrlo

Requisitos: **.NET 10 SDK** y **Node.js 20+**. La base de datos es SQLite y se crea sola.

```powershell
# Backend (http://localhost:5225, Swagger en /swagger)
dotnet run --project backend/Chunker.Api --launch-profile http

# Frontend (http://localhost:5173), en otra terminal
cd frontend
npm install
npm run dev
```

La clave JWT del repositorio es un valor de ejemplo. Para uso real, defínela fuera del código, por ejemplo con la variable de entorno `Jwt__Key`.

## Inspiración y créditos

Chunker nació después de hacer el curso en línea ***Learning How to Learn*** (Coursera), de **Barbara Oakley** y **Terrence Sejnowski**. Lo que aprendí ahí —el modo enfocado y el difuso, el *chunking*, el recuerdo activo, el repaso espaciado, la ilusión de competencia— es la base de todo el diseño de la app. El mérito de esas ideas es suyo; esta app es mi forma de ponerlas en práctica.

El curso es la base, pero no la única fuente. La app también incorpora:

- **Técnica Pomodoro** (Francesco Cirillo) y **Flowtime**, como dos formas de medir los bloques de foco.
- **Técnica Feynman**: explicar con tus palabras, como si se lo contaras a alguien, para descubrir qué no entendiste.
- **Práctica deliberada** (Anders Ericsson): practicar justo lo que más cuesta, no lo que ya sale.
- **Algoritmo SM-2** (SuperMemo, Piotr Woźniak) para calcular cuándo repasar cada tarjeta.
- **Notas enlazadas en Obsidian**, para que lo estudiado quede como un "segundo cerebro" reutilizable.

Chunker es un proyecto personal e independiente: no está afiliado al curso, a sus autores ni a Coursera, ni cuenta con su respaldo.

## Sobre este repositorio

En desarrollo desde julio de 2026. El historial de git empieza el 12 de octubre de 2026 con una foto de la versión 0.12 (todo lo anterior entra en ese primer commit); desde ahí se registra cada cambio. Publicado en diciembre de 2026 como portafolio, **conservando el historial completo de commits**. Antes de publicarlo se eliminaron del historial una clave de configuración local y el correo personal del autor.

La documentación del proyecto está en español; el código, en inglés.
