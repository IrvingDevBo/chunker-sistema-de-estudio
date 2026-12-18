# 🧠 Chunker — Sistema de estudio *Learning How to Learn*

Aplicación web personal para estudiar cualquier materia aplicando la metodología del curso *Learning How to Learn* (Barbara Oakley y Terrence Sejnowski): ciclos Pomodoro de 3 fases, recuerdo activo, chunking, repaso espaciado y exportación a Obsidian.

**Estado actual: MVP COMPLETO (Fases 0–4)** ✅ 🎉

| Fase | Contenido | Estado |
|---|---|---|
| **0** | Solución .NET Clean Architecture + SQLite + Swagger + **JWT completo** + scaffold React con rutas protegidas + CRUD de materias | ✅ Hecha |
| **1** | Ciclo Pomodoro (25/5/3) + captura de notas por voz | ✅ Hecha |
| **2** | Chunking completo (temas, notas, enlaces, tags) + exportación Obsidian | ✅ Hecha |
| **3** | Repaso espaciado con tarjetas (SM-2) | ✅ Hecha |
| **4** | Round-trip Obsidian + videos + rachas/estadísticas | ✅ Hecha |
| 5 | v2: interleaving, FSRS, heatmap, búsqueda en transcripciones, sync automática | Fuera del MVP |

---

## Requisitos previos

- **SDK de .NET 10** (el PRD pedía .NET 8; esta máquina solo tenía el SDK 10, que es LTS — decisión autorizada, ver CONCEPTOS.md § decisiones de alcance).
- **Node.js 20+** y npm.
- Nada más: la base de datos es SQLite (un archivo local) y no requiere instalación.

## Estructura de carpetas

```
F:\01 Sistemas\SistemaParaEstudiar\
├── Chunker.slnx                  ← solución .NET (formato nuevo del SDK 10)
├── dotnet-tools.json             ← herramientas locales (dotnet-ef)
├── backend\
│   ├── Chunker.Domain\           ← entidades puras (User, Subject, Topic, Note). Sin dependencias.
│   ├── Chunker.Application\      ← casos de uso: servicios, DTOs, validadores, interfaces (contratos)
│   ├── Chunker.Infrastructure\   ← EF Core + SQLite, repositorios, hash PBKDF2, generador JWT
│   └── Chunker.Api\              ← controllers, middleware, Swagger, Program.cs (composition root)
├── frontend\
│   └── src\
│       ├── shared\api\           ← axios central con interceptores JWT
│       └── features\             ← arquitectura por features
│           ├── auth\             ← contexto de sesión, login/registro, rutas protegidas
│           └── subjects\         ← CRUD de materias (dashboard Fase 0)
├── README.md · CONCEPTOS.md · ARQUITECTURA.md · COMANDOS.md
```

La regla de dependencias del backend apunta **siempre hacia adentro**: `Api → Infrastructure → Application → Domain`. Detalle y diagramas en [ARQUITECTURA.md](ARQUITECTURA.md).

## Cómo levantar el sistema

### 1. Backend (puerto 5225)

```powershell
cd "F:\01 Sistemas\SistemaParaEstudiar"
dotnet run --project backend\Chunker.Api --launch-profile http
```

Al arrancar, **las migraciones de EF Core se aplican solas**: la primera vez se crea `backend\Chunker.Api\chunker.db` con todo el esquema. No hay ningún paso manual de base de datos.

- API: `http://localhost:5225`
- Swagger: `http://localhost:5225/swagger`

### 2. Frontend (puerto 5173)

```powershell
cd "F:\01 Sistemas\SistemaParaEstudiar\frontend"
npm install        # solo la primera vez
npm run dev
```

Abrir `http://localhost:5173`. Sin sesión, cualquier ruta redirige a `/login`.

## Cómo probar el sistema

### Por el navegador (flujo real)

1. Ir a `http://localhost:5173` → redirige a **/login**.
2. "Crea tu cuenta" → registrarse (nombre, email, contraseña de 8+ caracteres). El registro ya te deja logueado.
3. En el dashboard: crear materias (nombre, descripción opcional, color), listarlas y eliminarlas.
4. "Cerrar sesión" y volver a entrar con las mismas credenciales.

### Por Swagger (probar la API a mano, incluido el JWT)

1. Abrir `http://localhost:5225/swagger`.
2. `POST /api/auth/register` → body de ejemplo (datos inventados, solo para probar):
   ```json
   { "email": "ejemplo@local.test", "password": "contrasena-de-ejemplo", "name": "Usuario de ejemplo" }
   ```
3. Copiar el `token` de la respuesta.
4. Botón **Authorize** (candado, arriba a la derecha) → pegar el token (sin el prefijo `Bearer`) → Authorize.
5. Ahora los endpoints de `/api/subjects` responden; sin el paso 4 devuelven **401**.

Respuestas de error uniformes: `{ "mensaje": "...", "errores": { campo: [mensajes] } }` — 400 validación, 401 credenciales/token, 404 no existe, 409 conflicto (email duplicado).

## Documentación

- **[INSTALACION.md](INSTALACION.md)** — 🛠️ instalar Chunker en otra PC desde cero (desarrollo y modo "siempre encendido"), trasladar tus datos, y los errores reales con su solución.
- **[CONCEPTOS.md](CONCEPTOS.md)** — cada patrón, concepto y librería usada: qué es, dónde está y por qué.
- **[ARQUITECTURA.md](ARQUITECTURA.md)** — diagramas Mermaid del backend, frontend y flujos clave.
- **[COMANDOS.md](COMANDOS.md)** — todos los comandos usados para construir el proyecto, en orden, incluidos los que fallaron y su corrección.

> **Regla de esta documentación:** es aditiva. Al agregar features se añade una sección "Novedades vX.Y" sin borrar lo anterior.

---

## Novedades v0.2 — Fase 1: Ciclo Pomodoro + notas por voz

### Qué se agregó y por qué

La Fase 1 implementa el corazón de la metodología (PRD §5.2–5.3): el ciclo de estudio de 3 fases que fuerza la alternancia **foco ↔ difuso** y el **recuerdo activo**.

- **Página `/estudiar`** (botón "🍅 Empezar a estudiar" en el tablero): eliges materia + tema (puedes crear el tema ahí mismo), configuras duraciones (por defecto 25/5/3) y arrancas.
- **Fase FOCO 🎯**: timer gigante y UI mínima. Incluye la **bandeja de distracciones**: anota pensamientos intrusos sin salir del foco (descarga de working memory).
- **Fase NOTAS ✍️**: escribes o **dictas por voz** (Web Speech API, en español) lo que recuerdas *de memoria*. Título obligatorio; metáfora y dificultad opcionales. Si el tiempo se cumple, se avisa pero **nunca se descarta tu texto**.
- **Fase SIN PANTALLA 🌙**: la pantalla entera se oscurece con una cuenta regresiva enorme (modo difuso). Al terminar, el ciclo se registra como completado y puedes encadenar otro pomodoro (se muestra 🍅×N y las notas guardadas).
- **Timer robusto**: basado en timestamps — sobrevive a F5 y a pestañas en segundo plano.
- **Señales**: doble beep sintetizado (Web Audio) al cambiar de fase, desactivable.
- **Backend nuevo**: endpoints de temas (`/api/subjects/{id}/topics`, `/api/topics/{id}`), notas (`/api/notes`, `/api/topics/{id}/notes`) y pomodoros (`/api/pomodoros`, `/{id}/complete`, `/{id}/distractions`). Migración `Fase1Pomodoro`.

### Cómo probar la Fase 1

1. Levanta backend y frontend como siempre (las migraciones se aplican solas).
2. En el tablero crea una materia → "🍅 Empezar a estudiar".
3. Elige materia, crea un tema, ajusta duraciones (para probar rápido: 1/1/1 min) y empieza.
4. Durante el foco, anota una distracción. Al agotarse pasa solo a NOTAS (con beep).
5. Dicta con 🎙 (Chrome/Edge; requiere permiso de micrófono) o escribe, y guarda.
6. Deja correr los 3 min sin pantalla → "🎉 Pomodoro completado" → encadena otro o termina.

**Nota sobre el dictado:** funciona en Chrome/Edge; Firefox no soporta la Web Speech API (queda la escritura manual). El audio lo procesa el proveedor del navegador (advertencia visible en la UI, PRD §10).

---

## Novedades v0.3 — Fase 2: Chunking completo + exportación a Obsidian

### Qué se agregó y por qué

La Fase 2 completa el pilar del **chunking** (PRD §5.1) y abre el puente al *second brain* (PRD §5.6):

- **Página `/biblioteca`** (botón "📚 Biblioteca" en el tablero): navega Materia → Tema → Notas. Cada nota se expande para trabajarla.
- **Tags libres por nota**: chips con normalización (minúsculas; "React" y "react" son el mismo tag). Se agregan con Enter y se quitan con ×.
- **Enlaces entre notas**: selecciona tema → nota y "Enlazar". Reflejan cómo encajan los chunks; al exportar se vuelven **wikilinks** `[[...]]`. Reglas: sin auto-enlaces ni duplicados (409).
- **Editar/eliminar notas** desde la Biblioteca (título, cuerpo, metáfora).
- **📋 Copiar markdown**: por nota o todas las del tema. Genera el formato del PRD §9: frontmatter YAML (`id`, `titulo`, `materia`, `tema`, `tags`, `fecha`, `tecnica`), cuerpo, metáfora y sección "Conecta con" con wikilinks. El `id` (GUID) es el ancla del round-trip de la Fase 4. *(El bloque `#flashcards` aparecerá en la Fase 3, cuando existan tarjetas.)*
- **Backend nuevo**: `PUT /api/notes/{id}/tags`, `POST/DELETE /api/notes/{id}/links`, `GET /api/notes/{id}/markdown`, `GET /api/topics/{id}/markdown`. Migración `Fase2Chunking` (tablas `Tags`, `NoteTags`, `NoteLinks`).

### Cómo probar la Fase 2

1. En el tablero → "📚 Biblioteca" → elige materia y tema.
2. Expande una nota: agrega tags (escribe y Enter), enlázala con otra nota, edítala.
3. "📋 Copiar markdown" → pega en una nota nueva de Obsidian: frontmatter, tags y `[[wikilinks]]` deben verse como propiedades y enlaces reales.
4. "Copiar las N notas" copia todas las del tema, separadas por `<!-- ==== archivo: ... ==== -->` para trocearlas al pegar.

---

## Novedades v0.4 — Fases 3 y 4: Repaso espaciado + Round-trip + Seguimiento (MVP completo)

### Fase 3 — Repaso espaciado con tarjetas (PRD §5.4)

- **Tarjetas por nota**: en la Biblioteca, cada nota tiene su sección 🃏 — conviertes lo esencial en pregunta/respuesta. Puedes agregar más tarjetas en cualquier momento sin perder el historial de las existentes.
- **Algoritmo SM-2** (el de SuperMemo/Anki): cada tarjeta guarda intervalo, ease factor, repeticiones y próximo repaso. Toda tarjeta nueva entra a la cola de HOY.
- **Página 🔁 /repaso-espaciado**: pregunta sola → recuerdas de memoria → "Mostrar respuesta" → te autoevalúas con **Otra vez / Difícil / Bien / Fácil**. "Otra vez" re-encola la tarjeta en la misma sesión. Cola **mezclada entre materias** (semilla del interleaving).
- **Export actualizado**: el `.md` ahora incluye el bloque `#flashcards` (`pregunta :: respuesta ^marker`), compatible con el plugin *Spaced Repetition* de Obsidian.

### Fase 4 — Round-trip + videos + seguimiento (PRD §5.9, §5.5, §5.7)

- **📥 /importar**: pega un `.md` editado en Obsidian o sube varios. La nota se reconoce por el `id` del frontmatter y cada tarjeta por su `^marker`: **el progreso de repaso se conserva**; tarjetas sin marker se crean nuevas. Política MVP: si el contenido difiere, **gana el .md** (con confirmación). Todo queda en `ImportLog`.
- **🎬 /videos**: URL + título + plataforma + transcripción pegada a mano; se asocian a notas desde la Biblioteca y aparecen en el `.md` exportado.
- **Seguimiento en el tablero**: racha 🔥 ("don't break the chain"), pomodoros de hoy/semana, por materia, notas/tarjetas totales y repasos pendientes (con badge en el botón Repasar).

### Cómo probar el ciclo completo del sistema

1. 🍅 Estudia un pomodoro y guarda una nota de memoria.
2. 📚 En la Biblioteca: crea 1–2 tarjetas de esa nota → 🔁 Repásalas (nacen "para hoy").
3. 📋 Copia el markdown → pégalo en Obsidian → edita el cuerpo y agrega una línea `pregunta :: respuesta` bajo `#flashcards`.
4. 📥 Impórtalo de vuelta: la nota se actualiza, la tarjeta editada conserva su progreso y la nueva entra a la cola.
5. El tablero refleja racha, pomodoros y repasos.

---

## Novedades v0.5.1 — Refuerzo pedagógico visible (Fase 5.1)

Primera sub-fase de la Fase 5. **No agrega capacidades nuevas: hace visible el *por qué* de las mecánicas** que ya existían, cerrando la brecha "cumplo el paso sin saber para qué" que detectó la evaluación contra *Learning How to Learn*.

- **Componente `<WhyBox>`** (`src/shared/components/WhyBox.tsx`): un "?" desplegable que explica el fundamento neurocientífico de cada mecánica. Reutilizable; hoy se usa en la fase de notas y en el campo metáfora.
- **Tres microtextos pedagógicos:**
  - Fase de **notas por voz** → recuerdo activo ("sin mirar el material, di en voz alta lo que recuerdas…").
  - Fase **sin pantalla** → modo difuso ("camina, no revises apuntes…"), texto estático a propósito (no interactivo, para no invitar a mirar la pantalla).
  - Campo **metáfora** en la Biblioteca → por qué una analogía se recuerda mejor que una definición.
- **Prompt Feynman** en la fase de notas ("explícalo como si se lo enseñaras a alguien que no sabe nada"). Variante mínima (decisión D-27): solo consigna en pantalla, sin campo nuevo ni migración.

### Cambio de infraestructura (adelanto de la Fase 5.6): API en ruta relativa

La URL del backend en axios dejó de estar hardcodeada (`http://localhost:5225/api`) y ahora es **relativa** (`/api`). En desarrollo, un **proxy de Vite** reenvía `/api` → `:5225` (y de paso desaparece el CORS); en el futuro modo unificado (5.6) `/api` será el mismo origen. **El modo desarrollo se levanta igual que siempre** (backend `:5225` + `npm run dev` en `:5173`); el cambio es transparente.

---

## Novedades v0.5.3 — Planner nocturno (Fase 5.3)

Escribir la noche anterior lo que estudiarás mañana cumple dos principios del curso a la vez: **libera la memoria de trabajo** (las tareas dejan de "acechar los 4 huecos") y deja **trabajar al subconsciente durante el sueño**. Es el complemento "antes" de la bandeja de distracciones (que cubre el "durante").

- **Nueva ruta `/planificar`** (botón "🌙 Planificar mañana" en el tablero y enlace al cerrar el estudio): eliges **1–3 temas** para mañana. Cada ítem es texto libre con ancla opcional a una materia/tema real.
- **Límite de 1–3 aplicado en la UI** (no solo en el backend): el botón "+ tema" se deshabilita al llegar a 3, con el texto "Máximo 3 temas".
- **El tablero muestra "🌙 Tu plan para hoy"**: los ítems anclados a un tema son **accesos directos** que abren ese tema en la Biblioteca (`/biblioteca?subject=…&topic=…`).
- **Backend nuevo**: entidades `DailyPlan` (1 por día, índice único) y `PlanItem`; endpoints `GET /plans/today`, `GET /plans?fecha=`, `POST/PUT/DELETE /plans`. Migración `Fase53Planner`.
- **Robustez de datos**: si borras la materia/tema al que apunta un ítem, el ítem **conserva su texto** y solo pierde el ancla (SetNull) — reorganizar el conocimiento no destruye planificación.

### Cómo probarlo

1. En el tablero → "🌙 Planificar mañana" → escribe 1–3 temas (ancla alguno a una materia/tema) → guardar.
2. Cuando llegue mañana (o siembra un plan de "hoy"), el tablero muestra "Tu plan para hoy"; clic en un ítem anclado → aterriza en ese tema en la Biblioteca.

---

## Novedades v0.5.2 — Señales de hábito y recordatorios (Fase 5.2)

El curso enseña que un hábito tiene 4 partes: **señal → rutina → recompensa → creencia**. Chunker ya tenía la recompensa (rachas); faltaba la **señal**. Una hora fija es una señal excelente.

- **Nueva página `/ajustes`** (botón "⚙️ Ajustes" en el tablero): configura dos recordatorios con hora y on/off:
  - 🍅 **Sesión diaria** ("es tu hora de estudiar").
  - 🌙 **Repaso antes de dormir** (consolida durante el sueño).
- **Aviso a la hora fijada**: con la app abierta, aparece un **banner in-app**; si diste permiso, también una **notificación del sistema** (Web Notifications API nativa, sin librería). Botón para pedir el permiso.
- **Recompensa ampliada**: al cerrar un pomodoro, un mensaje de logro calculado desde `/stats` (racha, pomodoros del día) — más allá del contador de racha.
- **Backend nuevo**: entidad `Reminder` (type + time + isActive, uno por tipo); endpoints `GET/POST/PUT/DELETE /reminders`. Migración `Fase52Recordatorios`.

> ⚠️ **Limitación conocida (no oculta):** los recordatorios solo disparan con **Chunker abierto en el navegador** (el aviso lo lanza JavaScript en el cliente). El modo "siempre encendido" — avisar aunque la app esté cerrada, vía un servicio en segundo plano — es la sub-fase 5.6, aún **no implementada**.

### Cómo probarlo

1. Tablero → "⚙️ Ajustes" → pon una hora y activa un recordatorio → Guardar.
2. (Opcional) "Activar notificaciones" para el permiso del sistema.
3. A la hora fijada, con la app abierta, aparece el banner (y la notificación si diste permiso).

---

## Novedades v0.5.6 — Modo "siempre encendido" (Fase 5.6, solo código)

Infraestructura para que Chunker corra 24/7 como **Servicio de Windows**: los recordatorios suenan aunque la app esté cerrada (solo con la PC encendida), y todo vive en un proceso/puerto.

- **Un solo proceso**: el backend ahora sirve el frontend compilado desde `wwwroot`. `http://localhost:5225` entrega **API + web** con fallback SPA para react-router. **Desarrollo sigue igual** (Vite en `:5173` con proxy).
- **Recordatorios server-side** (`ReminderBackgroundService`): un servicio en segundo plano revisa la tabla cada minuto y dispara un **toast de Windows** (WinRT vía PowerShell, sin librería — decisión D-28). Es la otra mitad de la Fase 5.2.
- **Hosting como servicio**: `UseWindowsService()` (no-op en consola de desarrollo).
- **Estado y apagado** (5.6d): `GET /health` (anónimo) + indicador verde/rojo en la esquina; `POST /admin/shutdown` (autenticado) + botón en Ajustes con confirmación.
- **Scripts** en `scripts/`: `build-web.ps1`, `deploy.ps1`, `iniciar/detener-chunker.bat`.

### ⚙️ Cómo dejarlo "siempre encendido" (lo haces tú, una vez, como administrador)

```powershell
# 1) Compilar la web dentro del backend
.\scripts\build-web.ps1

# 2) Publicar y registrar el servicio (PowerShell como ADMINISTRADOR)
dotnet publish backend\Chunker.Api -c Release -o C:\chunker\publish
sc create ChunkerApi binPath="C:\chunker\publish\Chunker.Api.exe" start=auto
sc start ChunkerApi
```

> ⚠️ **Ruta del SQLite (importante):** como servicio, el directorio de trabajo NO es el de la terminal. Antes de arrancar el servicio, configura una **ruta absoluta** en `appsettings.json` del publicado (p. ej. `"Data Source=C:\\chunker\\chunker.db"`) y **copia tu `chunker.db` actual** ahí; si no, el servicio crearía una base vacía. El backend crea la carpeta si no existe, pero no copia tus datos.
>
> Para reencender tras un apagado: `iniciar-chunker.bat` (o `sc start ChunkerApi`) — el navegador no puede levantar un servidor apagado.

---

## Novedades v0.5.4 — Práctica inteligente (Fase 5.4)

Convierte el historial de repaso (`ReviewLog`) y la dificultad de los temas —datos que **ya se acumulaban**— en modos de estudio más listos. **Sin migración**: todo es lógica de selección en la capa Application.

- **🎯 Práctica deliberada** (toggle en `/repaso-espaciado`): en vez de tratar todas las tarjetas due por igual, las ordena por **lo que más fallas** (proporción de "otra vez"/"difícil" en tu historial). Estudias primero lo difícil.
- **⛰️ Hard-start** (en `/estudiar`): panel "Empezar por lo difícil" con los temas de mayor dificultad; un clic preselecciona materia + tema. El modo difuso trabaja lo duro en segundo plano.
- **🔀 Intercalar** (nueva página `/intercalar`): eliges 2–3 temas (o "sugerir automáticamente") y el sistema **alterna** sus tarjetas a propósito. Distinto del repaso espaciado: mezclar temas construye flexibilidad y transferencia.
- **💡 Señal anti-ilusión**: si una tarjeta lleva 3 calificaciones seguidas "fácil" sin fallar, aparece una sugerencia suave ("¿la pregunta es demasiado sencilla?") — practicar solo lo fácil da *ilusión de competencia*.

### Cómo probarlo
1. Repasa algunas tarjetas variando las calificaciones (falla unas, acierta otras) para generar historial.
2. En `/repaso-espaciado` activa "🎯 Práctica deliberada": la cola se reordena por lo más fallado.
3. **Marca la dificultad de un tema**: 📚 Biblioteca → elige materia y tema → aparece un tercer selector **"⛰️ dificultad"** (1–5). Al marcarla, ese tema sale en el panel "⛰️ Empezar por lo difícil" de `/estudiar`.
4. En `/intercalar` elige 2–3 temas → sesión alternada con el encabezado "🔀 Intercalando: …".

## Novedades v0.6 — Fase 6: Bancos de preguntas y rondas de práctica

Para preparar entrevistas (o cualquier examen oral): pega sets de preguntas de golpe, practícalos en **rondas** escribiendo tu respuesta antes de ver la oficial, y exporta la ronda para que Claude la evalúe fuera del sistema. Las preguntas son `Card` normales: heredan repaso espaciado, práctica deliberada e interleaving.

- **🏦 Bancos (`/bancos`)** — pega texto en formato `pregunta --- respuesta === …`, previsualiza (los ítems mal formados se marcan sin bloquear a los demás) y crea todas las tarjetas en un tema. Botón "📋 Copiar prompt para Claude" para que te devuelva los sets ya en ese formato. Abajo, la señal de rotación: 🏆 temas **dominados** (pide un set más difícil) y 🔁 tarjetas **atascadas** (reescríbelas).
- **🎭 Practicar y mejorar tarjetas (`/practicar`)** — elige 1 tema (o 2–3 para mezclar), tamaño 10/15, y responde de memoria → revela la oficial lado a lado → auto-marcado opcional (👍/👎). Al cerrar, banner "lista para evaluar" + "📋 Copiar para evaluar" (markdown con tu respuesta, la oficial y una instrucción para el evaluador). Una ronda a medias se retoma.
- **⚡ Turbo** — para un evento con fecha: trae TODAS las tarjetas del alcance ignorando la agenda SM-2. Nunca la modifica (es simulacro).

### Cómo probarlo
1. En `/bancos` elige materia y tema, pulsa "📋 Copiar prompt para Claude", pídele un banco, pega el resultado y pulsa "Previsualizar" → "Crear tarjetas".
2. En `/practicar` elige ese tema, escribe respuestas, cierra la ronda y pulsa "Copiar para evaluar". Pégaselo a Claude.
3. Tras varias semanas de repaso, `/bancos` mostrará qué temas ya dominas.

## Novedades v0.7 — Fase 7: Cronómetro (Flowtime), metáfora en tarjetas y código legible

- **⏱️ Dos modos al iniciar sesión** (`/estudiar`). **Temporizador**: el ciclo fijo de siempre. **Cronómetro (Flowtime)**: el foco no tiene duración fija y lo cortas tú con "⏹ Terminar foco". El modo elegido se recuerda para la próxima.
- **📝 El reloj de notas ya no corre sin ti.** Al acabar el foco aparece una pantalla con la consigna (incluido el reto Feynman) y un botón **"Crear nota"**: el tiempo de notas empieza recién al pulsarlo. Antes se te consumía si no oías el beep.
- **Notas cronometradas hacia arriba** en ambos modos (nunca cortan; en temporizador se muestra "sugerido: 5 min"). Las duraciones **reales** de foco y notas quedan guardadas en la sesión.
- **🌙 Descanso proporcional** en cronómetro: <25 min → 5 · 25–50 → 8 · 50–90 → 10 · 90+ → 15. La pantalla explica el porqué: *"Trabajaste 61 min → descanso de 10 min"*. En temporizador el descanso sigue fijo.
- **💡 Metáfora en las tarjetas** (opcional). Se escribe en la Biblioteca o como **tercer segmento** al pegar un banco (`pregunta --- respuesta --- metáfora ===`). En el repaso aparece **solo después de revelar la respuesta** y colapsada: verla antes sería una pista gratis.
- **Bloques de código legibles**: las respuestas con ```` ```csharp ```` se muestran en un cuadro monoespaciado con scroll propio, en repaso, intercalado, rondas, bancos y biblioteca.

### Cómo probarlo
1. En `/estudiar` elige **⏱️ Cronómetro**, arranca, y pulsa "⏹ Terminar foco" cuando quieras.
2. Verás la pantalla de "Crear nota" con el reloj **detenido**; pulsa el botón y recién ahí empieza a contar.
3. Al pasar al descanso, la pantalla te dirá cuánto trabajaste y por qué te toca ese descanso.
4. Pega un banco con metáfora en `/bancos` y repásalo: tras "Mostrar respuesta" aparece **💡 Ver metáfora**.

> La metáfora de las tarjetas **no** viaja al `.md` de Obsidian (el formato del plugin no se toca) — y reimportar **no** la borra.

## Novedades v0.8 — Fase 8: Modo Trabajo (proyectos, bitácora, pendientes y métricas)

El mismo ciclo de Chunker ahora sirve también para **trabajar**, no solo estudiar. Al crear una materia eliges si es 📚 **Materia** (estudio) o 💼 **Proyecto** (trabajo); en un proyecto, sus temas se llaman **tareas** y el ciclo cambia de forma.

- **Apertura del bloque** — antes de arrancar declaras **qué vas a terminar** y **cuántos minutos crees que tomará**. Si la tarea tiene pendientes abiertos, se listan ahí: un clic los convierte en el objetivo.
- **Cierre en vez de notas** — al terminar el foco no aparece el dictado de memoria, sino: **¿lo lograste?** (sí/no), **bitácora** opcional, la comparación *"62 min de 50 estimados — 124%"* y la lista de **pendientes** (marcar resueltos, agregar nuevos).
- **📌 Pendientes persistentes** — cabos sueltos anclados a la tarea (o al tema: también funcionan en estudio). Sobreviven entre sesiones y son la semilla del siguiente objetivo. Se ven y se anotan también en 📚 Biblioteca.
- **📊 Métricas estimado vs. real** — fija una estimación por tema/tarea en la Biblioteca y `/metricas` te muestra el contraste con el tiempo de foco real, en dos vistas: **Progreso** (barra con el exceso en rojo) y **Comparar** (barras apareadas). En proyectos, además, el % de bloques con objetivo logrado.
- **El modo estudio no cambió en nada.** Una materia de estudio se comporta exactamente igual que en la v0.7.
- **🧭 Página de metodología (`/metodologia`, sub-fase 8.5)** — explica de corrido el *por qué* de cada mecánica de los dos modos (14 en total), cada una con su enlace a la pantalla donde vive, y las referencias al pie (Oakley & Sejnowski, Newport, Ericsson, Gollwitzer, Allen, Cirillo, Read-Bivens, Kahneman & Tversky — ninguna afiliada). Todo el texto es paráfrasis propia, sin transcripciones. El "¿por qué objetivo y estimación?" de la apertura enlaza directo a su sección.

### Cómo probarlo
1. En el tablero pulsa **💼 Proyecto**, crea uno, y en 🍅 Estudiar elígelo: te pedirá objetivo y estimación.
2. Corta el foco (o espera la campana) → aparece el cierre: marca si lo lograste, escribe la bitácora y agrega un pendiente.
3. Abre otro bloque en la misma tarea: ese pendiente aparece en la apertura.
4. Fija la estimación de la tarea en 📚 Biblioteca y mira 📊 Métricas.

> El tiempo real no se anota a mano: se deriva de tu foco. Solo cuentan los bloques **completados** (los abandonados no suman).

## Novedades v0.9 — Fase 9: Puente a Google Calendar (una vía)

Tus repasos aparecen como sugerencias en un calendario dedicado **"Chunker"** de tu Google Calendar, visibles en todos tus dispositivos para colocarlos en bloques durante tu planeación.

- **Una sola vía, siempre.** Chunker **escribe** en su propio calendario y **nunca lee el tuyo**. No reacciona a lo que pongas ahí.
- **Solo el día, no la hora.** Los eventos son de **día completo y tentativos**: Chunker sabe *qué día* toca repasar (lo calcula SM-2), tú decides en qué bloque cabe.
- **Idempotente.** Enviar dos veces no duplica nada. Si repasas algo y su fecha cambia, el evento **se mueve**; si sale de la ventana de 14 días, **se borra**.
- **⚙️ Ajustes → 📅 Google Calendar**: Conectar / Desconectar, botón **📤 Enviar repasos** con resumen *("N creados, M actualizados, K borrados")*, y una casilla opcional de envío automático diario (**apagada por defecto**).
- **Privacidad:** permiso mínimo (la app solo administra el calendario que ella crea; no ve tus otros calendarios), el título del evento dice el tema y la materia pero **nunca el contenido de la tarjeta**, y el token se guarda **cifrado fuera de la base de datos**.

### Cómo activarlo
Requiere unas credenciales de Google (gratis, 10 minutos, una sola vez): **guía completa paso a paso en `INSTALACION.md`, Parte 6**. Sin ellas, Ajustes dice "no configurada" y **todo lo demás de Chunker funciona igual**.

---

## Novedades v0.10 — Fase 10: Puente al planificador

**Qué resuelve:** Chunker sabe qué material se te está venciendo, pero no conoce tus compromisos ni cuántas horas te quedan de verdad. La Fase 10 abre una salida para que **otro sistema** (un planificador, que es un proyecto aparte) pregunte dos cosas: *qué hice hoy* y *qué convendría hacer mañana*.

### La página `/puente`

Nueva entrada en el tablero (**🔗 Puente**). Muestra:

- **Sugerencias para mañana** — cada una como una tarjeta con su chip de urgencia (🔴 vencido · 🟡 a tiempo · ⚪ opcional), el tiempo estimado, la técnica que la respalda y **el motivo escrito en español**, no un código.
- **Evidencia de hoy** — bloques completados, minutos reales de foco y de notas, tarjetas repasadas con su desglose, pendientes resueltos y rondas cerradas.
- **📋 Copiar JSON** — el mismo contenido listo para pegar donde haga falta, hoy que el planificador todavía no existe.

Es **solo lectura a propósito**: aquí no se acepta ni se descarta nada. Quien decide qué entra en el día es el planificador (o tú); Chunker solo sugiere. Y si ignoras una sugerencia, no pasa nada: mañana reaparece con más urgencia si sigue haciendo falta.

### De dónde salen los minutos

Chunker nunca cronometró una tarjeta suelta, pero cada calificación deja registrada su hora: la diferencia entre dos consecutivas *es* lo que costó esa tarjeta. Se usa la **mediana** de tu historial reciente, descartando los huecos en que te levantaste. Si aún no hay repasos suficientes, se usa un valor genérico de 30 s — y la respuesta lo dice, para que no confíes en un número que no se ganó.

### Para el otro proyecto

- Endpoint: `GET /api/puente` (JWT). Sin parámetros: evidencia de **hoy** + sugerencias para **mañana**.
- Contrato completo, incluida la frontera entre ambos sistemas: **`CONTRATO-PUENTE.md`** en la raíz del repo.
- Chunker **no cambió de esquema** en esta fase: todo se deriva de datos que ya tenías.

---

## Novedades v0.11 — Fase 11: Cerrar la fuga entre estudiar y repasar

Dos agujeros silenciosos, los dos de **cierre de ciclo**: la nota que nunca llegó a ser tarjeta, y el problema que detectas a mitad de una ronda y se pierde.

### 📝 Notas sin tarjeta (en el tablero)

Si escribiste una nota y no la convertiste en tarjetas, en un mes no queda nada de esa sesión — y hasta ahora nada te lo decía. El tablero muestra hasta 3 notas huérfanas, cada una con acceso directo a su tema.

- Solo cuenta lo de **días anteriores** (la nota de hoy no molesta: aún estás en esa sesión) y **dentro de 14 días** (más allá ya no es material recuperable, es arqueología).
- Solo materias de **estudio**: en un proyecto la nota es bitácora, no algo que debas memorizar.
- Si no hay ninguna, el panel **no aparece**.
- Chunker **no** genera las tarjetas por ti, y es a propósito: decidir qué merece recuperarse es la mitad del trabajo.

### ⚠️ Marcar problemas dentro de la ronda

En `/practicar`, **después de revelar** la respuesta oficial, aparecen dos casillas junto a "La saqué / La fallé":

- ☐ **La pregunta está mal** · ☐ **La metáfora no me sirve** (deshabilitada, con explicación, si la tarjeta no tiene metáfora)
- Al marcar cualquiera se abre un campo opcional para decir qué le ves de malo.

Aparecen solo tras revelar por una razón: antes de ver la respuesta no estás juzgando la tarjeta, estás juzgando tu propia ignorancia.

Lo marcado se acumula en **⚠️ Tarjetas reportadas**, en `/bancos`. Al pulsar una llegas directo a esa tarjeta en la Biblioteca —abierta en edición y resaltada— aunque viva en un banco de 40. **Al editarla desaparece sola del panel**: no hay botón de "resuelto", porque arreglarla ya es resolverlo.

> **Nuevo de paso:** ahora las tarjetas se pueden **editar** desde la Biblioteca (✏️). Antes solo se podían crear o borrar, así que corregir una pregunta mal escrita costaba perder su historial de repaso.

### 📋 Copiar para evaluar

Al cerrar una ronda hay dos botones:

- **📋 Copiar para evaluar** — el prompt de evaluación **y** la ronda, en un solo pegado.
- **📋 Copiar solo la ronda** — el markdown pelado, para archivar o para Obsidian.

Cada pregunta exportada lleva ahora su identificador (`^a3f9c201`), para que quien la evalúe pueda decir exactamente cuál corregir. Las marcas viajan como `⚠️` y `📌`, así que ya no hace falta escribir `[?]` o `[META]` a mano: **esa convención queda derogada**.

### 🧾 Cómo se usa esto

Nueva sección en [`/metodologia#flujos`](http://localhost:5225/metodologia#flujos), enlazada desde el tablero. Las mecánicas de esa página explican **por qué** funciona cada cosa; esta responde otra pregunta: **qué hago yo, y en qué orden**. Los 9 flujos, con los dos pasos que siempre se olvidan marcados aparte — crear las tarjetas al terminar de estudiar, y calificar en `/repaso-espaciado` después de una ronda — y una tabla con las 6 señales que el sistema te muestra sin que preguntes.

---

## Novedades v0.12 — Fase 12: Bitácora de Estudio y exportación por materia

### El problema: el video que resultó ser un tutorial

Un curso mezcla videos que **enseñan** con videos que **instalan y configuran**, y no sabes cuál es cuál hasta terminar de verlo. Al acabar el foco solo había una salida honesta —📝 Crear nota— y para un video procedimental no sirve: no hay nada que recordar de memoria. Las dos opciones eran inventar una nota falsa (que además te aparecía después reclamándote tarjetas) o cerrar la página, perdiendo el tiempo dedicado.

### 📋 Guardar en bitácora

Ahora, al terminar el foco en una sesión de **estudio**, hay **dos botones**:

| | |
|---|---|
| **📝 Crear nota** | *Aprendí algo, lo recuerdo de memoria* |
| **📋 Guardar en bitácora** | *No fue estudio, registro lo que hice* |

El segundo abre un área de texto donde pegas la guía o los pasos que seguiste. Al guardar:

- **El tiempo cuenta igual** en tus estadísticas: la sesión se completa como cualquier otra, no queda abandonada.
- **No se crea ninguna nota**, así que no ensucia tu Biblioteca ni el panel de 📝 Notas sin tarjeta.
- Sigues al descanso con normalidad.

Sin campos nuevos ni migración: se reutiliza el mismo campo de bitácora que ya usaba el modo Trabajo desde la Fase 8. Lo que cambia es la regla: **tener bitácora ya no significa que sea trabajo**.

### 📋 Panel de bitácora en la Biblioteca

Con una materia seleccionada, `/biblioteca` muestra ahora sus entradas de bitácora —fecha, tema, minutos de foco y contenido— y un botón **📋 Exportar bitácora** que copia todas en un solo markdown.

Funciona igual para un **proyecto** de trabajo, mostrando sus cierres con objetivo y si lo lograste. Y no se mezclan nunca: la bitácora es **de la materia**, y estudio y trabajo son materias distintas.

### 📦 Exportar todas las notas de una materia

Antes podías copiar una nota, o todas las de un tema. Ahora hay un botón que exporta **todas las notas de todos los temas** de la materia de golpe, con el mismo formato de siempre para pegarlas en Obsidian.

> ⏳ **Anotado para el futuro:** la palabra "bitácora" se revisará por una más cotidiana. Afecta a la interfaz, al campo de la base de datos y a las rutas, así que se hará en una fase de pulido, no suelta.
