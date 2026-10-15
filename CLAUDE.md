# Chunker — reglas de trabajo

## Flujo
Toda feature: /opsx explore (discutir + evaluar) -> /opsx propose (redactar)
-> Irving revisa -> /opsx apply tarea por tarea -> Irving revisa
-> tutor -> Irving commitea -> archivar.
Cómo se ejecuta el apply (quién escribe tests, con o sin subagentes) lo decide
el MODO DE EJECUCIÓN (ver esa sección). Por defecto: TDD versátil (B).

## Regla de metodologia (en explore, SIEMPRE)
Antes de proponer una feature, evaluala contra los principios de
Learning How to Learn (ver EVALUACION-PRINCIPIOS-LHTL.md). Si tensiona o
rompe un principio, decimelo y dame opciones; no la propongas sin discutir eso.

## Idioma
- **Código e identificadores en INGLÉS** (clases, funciones, variables, constantes,
  archivos nuevos). Mapeo de términos en GLOSARIO.md (ej.: Topic.Difficulty, SessionMode).
- **Valores congelados** (JSON del puente, valores guardados en BD, rutas, frontmatter de
  Obsidian, literales de exportación): NO se traducen. Lista en GLOSARIO.md, sección B.
- **En español:** UI visible, comentarios, títulos de tests, documentación, specs y
  artefactos de OpenSpec, y la charla con Irving.
- **Código existente en español:** no se renombra de paso. Si el cambio no lo requiere, va
  a BACKLOG.md como deuda cosmética (ya está anotado ahí).

## Cadencia
Sub-fases agrupadas: una sola verificacion ejecutando (API + navegador) al
final, no por sub-fase. (La cadencia de COMMITS la fija la sección Commits:
por defecto uno por tarea.) Los tests no van en esa verificacion final: se
escriben por slice (ver Ciclo SDD + TDD).

## Ciclo SDD + TDD (todo cambio de comportamiento)
- Un cambio de comportamiento genera spec (NO skip_specs). Un refactor puro
  puede saltarla.
- Los escenarios de la spec se vuelven tests, escritos en ROJO ANTES del
  codigo. (Caracterizacion de comportamiento existente es la excepcion: nace
  en verde.)
- En tasks.md, por cada slice de comportamiento: primero el test (rojo), luego
  el codigo (verde). No agrupar todos los tests en una fase final.
- Detalle del metodo: ver DESARROLLO-FEATURES.md (pendiente de escribir).

## Modo de ejecucion del apply (quien escribe los tests)
Hay TRES modos. El principio SDD+TDD (test en rojo ANTES del codigo, por slice)
se respeta en los tres; lo que cambia es QUIEN escribe el test y si se usan
subagentes. DEFAULT: B (TDD versatil). Para cambiarlo, decime al iniciar el
apply (o una fase) "modo A"/"TDD estricto" o "modo C"/"inline"; aplica solo a
ese apply/fase.

- A = TDD ESTRICTO (subagentes, tester primero). Por cada slice: lanzo el
  subagente `tester` (escribe el test en ROJO desde los escenarios de la spec)
  -> vos revisas (opcional) -> lanzo `coder` (implementa hasta VERDE). Al cerrar
  la fase: `tutor`. Maxima separacion de roles; el mas caro en tokens (dos
  arranques en frio por slice). Es la practica historica del proyecto.

- B = TDD VERSATIL (subagentes, coder lider). DEFAULT. Lanzo `coder` por tarea
  y el mismo hace el ciclo rojo->verde. Al cerrar la fase, lanzo `tester` como
  una pasada INDEPENDIENTE (casos borde, caracterizacion) sobre el codigo ya
  hecho; luego `tutor`. Un arranque en frio por tarea + un tester al final:
  menos ping-pong que A.

- C = TDD INLINE (sin subagentes). El mas barato. Yo, en la sesion, con los
  tres sombreros: (tester) test rojo -> (coder) codigo verde, por slice; al
  cerrar, (tutor) reviso que siga siendo material de estudio. Respeto las reglas
  de CODER.md/TESTER.md/TUTOR.md, pero NO lanzo ningun subagente (contexto
  caliente, sin aislamiento de roles).

Los subagentes (A/B) se invocan con la tool Agent (`subagent_type`:
coder/tester/tutor). En C no se invoca ninguno.

## Datos de prueba
Emails *@test.local, materias/notas con prefijo [TEST]. Limpiar al cerrar.
Nunca tocar test@test.com ni la materia real. Verificacion contra una base
aislada/descartable, nunca la real.

## Commits
Sugerime el cuerpo del commit (una linea de resumen + que cambio y por que).
NO ejecutes el commit: lo reviso y lo hago yo.
POR DEFECTO: un commit por TAREA (cada 2.1, 2.2... su propio commit), al
terminarla y aprobarla. Pero si en una fase te pido explicitamente "agrupa
las tareas X a Y en un commit", lo haces asi para esa fase.
AL TERMINAR UN /opsx propose (antes de que yo lo apruebe o aplique):
sugerime el/los commit(s) del propose: QUE ARCHIVOS entran (la carpeta del
change openspec/changes/<nombre>/ + cualquier doc que hayas tocado al redactar,
p.ej. BACKLOG.md) y el mensaje de cada uno. Por defecto UN commit (prefijo
"spec:"). NO lo ejecutes.
Y ADEMAS, en ese mismo mensaje de cierre del propose, mostrame el MENU de
opciones para el apply que sigue, para que elija antes de /opsx apply:
  - Modo de ejecucion: A (TDD estricto) / B (TDD versatil, DEFAULT) / C (inline).
  - Cadencia de commits: por tarea (DEFAULT) / por fase / "agrupa X a Y".
Cuando sugerir commits durante el trabajo: (1) al terminar el propose; (2) en el
apply, al aprobar cada tarea (default por tarea) o al cerrar cada fase si elijo
esa cadencia; (3) al archivar, si queda algo del cierre. Siempre los SUGIERO,
nunca los ejecuto.

## Archivos especiales
CONTRATO-PUENTE.md es un contrato COMPARTIDO con el proyecto planificador.
No lo cambies unilateralmente: si una feature lo necesita, para y
planteamelo como decision a negociar, no como detalle de implementacion.