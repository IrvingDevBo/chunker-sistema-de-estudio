# Contrato del puente — Chunker ⇄ Planificador

> **Qué es esto:** no es un PRD. Es la definición de **quién hace qué** y **qué le llega al planificador desde Chunker**. Sirve como referencia para ambos proyectos.
> **Estado:** Chunker implementa su lado en la Fase 10. El planificador es un proyecto aparte, aún sin construir.
> **Fecha:** 2026-08-01

---

## 1. La frontera

Dos sistemas, dos bases de datos, dos repositorios. La regla que resuelve casi todas las dudas:

> **Si el feature sigue teniendo sentido cuando dejas de estudiar por completo, es del planificador.**

"2 CVs al día" no depende de Chunker. "Repasar 14 tarjetas vencidas" no existe sin Chunker.

| | **Chunker** | **Planificador** |
|---|---|---|
| Pregunta que responde | ¿Qué material toco y cómo lo trabajo? | ¿Cómo se reparte mi día? |
| Es dueño de | Materia, Tema, Nota, Card, cola SM-2, sesiones de foco, pendientes, métricas estimado-vs-real | Plan, compromiso, registro diario, bloques flexibles, eventos fijos, tareas puntuales |
| ¿Decide qué se hace mañana? | **No. Sugiere.** | **Sí.** |
| ¿Conoce tus eventos fijos y tu capacidad real? | No | Sí |
| ¿Escribe en el otro sistema? | **Nunca** | **Nunca** |
| Estadísticas | Propias, sobre el proceso de aprendizaje (`/stats`, `/metricas`) | Propias, sobre adherencia y error de estimación |

**Las dos estadísticas no son un duplicado.** Chunker mide *cómo aprendes*; el planificador mide *si cumpliste lo que te comprometiste*. Chunker debe seguir siendo útil aunque el planificador no exista.

---

## 2. El flujo, de principio a fin

```
   NOCHE                                    DÍA SIGUIENTE
   ─────                                    ────────────

   Planificador llama a Chunker
        │  GET /api/puente
        ▼
   ┌────────────────────────┐
   │ evidencia de HOY       │──▶ pre-marca el registro diario
   │ sugerencias para MAÑANA│──▶ entran como CANDIDATOS
   └────────────────────────┘
        │
        ▼
   Irving revisa: acepta, descarta o ignora cada candidato
        │
        ▼
   Elige 1-3 prioridades · las reparte en bloques
        │
        ▼
   Planificador escribe el calendario          ──▶  suena la alarma
                                                     │
                                                     ▼
                                          Irving trabaja EN CHUNKER
                                          (pomodoro / Flowtime)
                                                     │
                                                     ▼
                                          Chunker registra el tiempo real
                                                     │
                                                     └──▶ vuelve al principio
```

**Lo importante:** el ciclo se cierra solo. Irving no transcribe nada. Chunker registra la ejecución porque es donde ocurre; el planificador la lee la noche siguiente y pre-marca el registro. Irving solo **confirma o corrige**.

---

## 3. Qué le llega al planificador

Una sola llamada, dos mitades, ambas opcionales:

```
GET /api/puente?evidenciaDe=YYYY-MM-DD&sugerenciasPara=YYYY-MM-DD
                &incluirEvidencia=true&incluirSugerencias=true
```

Sin parámetros: evidencia de **hoy**, sugerencias para **mañana**, ambas en fecha **local**.
Autenticación: JWT (`POST /auth/login`, cachear el token, reintentar ante 401).

### 3.1 La mitad "evidencia" — qué pasó

- Pomodoros completados y abandonados.
- Minutos reales de foco y de notas (**derivados de timestamps, nunca capturados a mano**).
- Desglose por materia, con su tipo (Estudio / Trabajo). En Trabajo además: bloques logrados y el objetivo declarado.
- Tarjetas repasadas, con el desglose por calificación (otra vez / difícil / bien / fácil).
- Pendientes resueltos y abiertos, rondas de práctica cerradas.

**El planificador usa esto para pre-marcar el `RegistroDiario`, nunca para crearlo.** El registro es del planificador; Chunker solo aporta el dato objetivo. Si Irving dice "no, eso no cuenta como cumplido", gana Irving.

### 3.2 La mitad "sugerencias" — qué convendría hacer

Una lista ordenada de candidatos, cada uno con:

| Campo | Para qué le sirve al planificador |
|---|---|
| `titulo` | Lo que se muestra en la lista |
| `tipo` | `repaso` · `temaDificil` · `pendiente` · `estimadoSinConsumir` |
| `minutosEstimados` | Contrastar contra la capacidad real del día |
| `urgencia` | `vencido` · `aTiempo` · `opcional` — el orden de atención |
| `descartable` | `true` = se puede saltar sin costo; van al final de la lista |
| `tecnica` | Qué principio del método lo respalda |
| `motivo` | **Texto en español, ya redactado, listo para mostrar** |

Más `minutosTotales`: la suma de los no descartables. Es el número que el planificador compara contra las horas disponibles para avisar si el día está sobrecargado.

**De dónde salen los minutos de un repaso.** Chunker nunca cronometró una tarjeta individual, pero cada calificación deja una fila con su hora en `ReviewLog`: la diferencia entre dos consecutivas *es* lo que costó esa tarjeta. Chunker calcula la **mediana** de tu historial reciente (descartando los huecos en que te levantaste) y la multiplica por las tarjetas vencidas. El número mejora solo con cada repaso.

La respuesta lo declara para que nada quede en fe ciega:

```jsonc
"velocidadRepaso": { "segundosPorTarjeta": 27, "muestras": 143, "origen": "derivado" }
```

Si `origen` es `"respaldo"`, aún no hay historial suficiente y se está usando un valor genérico de 30 s. El planificador puede mostrar esa distinción o ignorarla, pero la tiene disponible.

**`motivo` es la pieza clave.** Sin él, el planificador recibe una lista muda y hay que decidir a ciegas. Con él, se decide en tres segundos: *"14 tarjetas llevan 6 días vencidas; cada día de atraso baja la probabilidad de recuerdo"* frente a *"este tema ya tiene 3 repasos con más del 90% de aciertos: puedes saltarlo sin costo"*.

El planificador **no interpreta** `motivo`. Lo muestra tal cual. Eso permite que Chunker cambie su algoritmo por dentro (por ejemplo, el día que la Fase 5.5 sustituya SM-2 por FSRS) sin romper nada del otro lado.

**Aclaración (change `separar-practica-y-repaso-espaciado`):** la cola de vencidos considera **solo tarjetas aprobadas** — las que están "en práctica" (todavía en adquisición) no cuentan como repaso ni generan sugerencia. Esto **no cambia ningún campo ni la semántica del contrato**: `tipo: repaso` y `urgencia: vencido` siguen queriendo decir lo mismo. Es exactamente el tipo de cambio interno de algoritmo que el párrafo anterior ya anticipa — lo único que cambia es *qué tarjetas califican como vencidas*, por dentro de Chunker. Efecto esperado: los números que ve el planificador bajan al desplegar esto, por diseño.

---

## 4. Reglas que el planificador debe respetar

1. **Nunca escribe en Chunker.** Ni marca sugerencias como aceptadas, ni resuelve pendientes, ni califica tarjetas. Si necesitara hacerlo, se rediscute la frontera; no se improvisa un endpoint.
2. **Una sugerencia ignorada no genera deuda.** Si Chunker sugiere algo y no se hace, mañana Chunker lo volverá a sugerir con más urgencia. Eso es suficiente; el planificador no acumula backlog de sugerencias.
3. **Los repasos vencidos son la excepción legítima a "un incumplimiento es un dato, no una deuda".** La memoria se degrada de verdad: eso no es culpa moral, es biología. Pero se muestran como **un número a triar** ("47 vencidas → repasa las 20 más difíciles hoy"), nunca como una lista de 47 ítems pendientes que abrume.
4. **"Reiniciar desde hoy" no toca Chunker.** Limpia compromisos y tareas del planificador. La cola SM-2 y los pendientes de Chunker sobreviven intactos — borrarlos sería destruir el estado real de tu memoria.
5. **Si Chunker no responde, el planificador sigue funcionando.** Sin sugerencias y con el registro diario en modo manual. Mismo principio que el módulo de IA: si funciona sin él, el diseño es correcto.
6. **Bloques amplios, nunca micro-agenda.** Las sugerencias de Chunker se listan *dentro* de un bloque; no se les asigna hora individual.

---

## 5. Google Calendar: la transición

Hoy **Chunker ya escribe** en su propio calendario de Google (Fase 9: una sola vía, calendario dedicado, eventos de día completo y tentativos, envío idempotente). Ese código está construido y funcionando.

- **Etapa 1 — ahora, mientras se construye el planificador:** Chunker sigue enviando. No se toca nada.
- **Etapa 2 — cuando el planificador funcione:** el planificador pasa a ser el **único escritor** del calendario, con bloques con hora. En Chunker se apaga el envío nocturno **con el toggle que ya existe en `/ajustes`** — cero código.
- **Marcha atrás:** si el planificador falla o se abandona, se vuelve a encender el toggle y los repasos siguen apareciendo en el calendario. La transición es reversible con un clic.

Nunca los dos a la vez escribiendo el mismo día: son dos capas distintas (día completo tentativo vs. bloque con hora) y verlas duplicadas es la forma más rápida de dejar de mirar el calendario.

---

## 6. Lo que ya está resuelto y no hay que reconstruir

El planificador **no necesita** implementar nada de esto, porque Chunker ya lo hace:

- Repaso espaciado SM-2 con su cola de vencidos.
- Práctica deliberada, empezar por lo difícil (hard-start), intercalado, señal de ilusión de competencia.
- Pomodoro clásico y cronómetro Flowtime, con descanso proporcional.
- Registro de tiempo real derivado de timestamps.
- Modo Trabajo: objetivo y estimación por bloque, bitácora de cierre, pendientes persistentes.
- Métricas estimado-vs-real por tarea y proyecto.
- Bancos de preguntas, rondas de práctica, exportación a Obsidian.

Y lo que **sí** queda redundante cuando el planificador exista: el planner nocturno de Chunker (`/planificar`, 1–3 ítems para mañana). Se retirará del menú entonces; los datos históricos se conservan. Dos rituales nocturnos compitiendo es la forma segura de no hacer ninguno.
