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

- A = TDD ESTRICTO (subagentes, tester primero).
  QUE SIGNIFICA: los tests los escribe el `tester` ANTES, en un proceso aparte,
  y recien despues el `coder` programa para que pasen. Maxima disciplina y
  separacion de roles; el MAS CARO en tokens. Es la practica historica.
  COMO: por cada slice lanzo `tester` (test en ROJO desde los escenarios de la
  spec) -> vos revisas (opcional) -> lanzo `coder` (implementa hasta VERDE). Al
  cerrar la fase: `tutor`. (Dos arranques en frio por slice = el costo.)

- B = TDD VERSATIL (subagentes, coder lider). DEFAULT.
  QUE SIGNIFICA: el `coder` programa Y testea el mismo (escribe el test rojo y
  el codigo verde juntos); el `tester` pasa DESPUES, solo a reforzar con casos
  borde. Equilibrio entre disciplina y costo; por eso es el default.
  COMO: lanzo `coder` por tarea (ciclo rojo->verde). Al cerrar la fase, lanzo
  `tester` como pasada INDEPENDIENTE sobre el codigo ya hecho; luego `tutor`.
  (Un arranque en frio por tarea + un tester al final = menos ping-pong que A.)

- C = TDD INLINE (sin subagentes). El MAS BARATO.
  QUE SIGNIFICA: lo hago TODO yo en esta sesion, poniendome los tres sombreros,
  sin abrir ningun subagente. Sin aislamiento de roles, pero contexto caliente
  (cero re-lecturas) = el menor gasto de tokens.
  COMO: por slice, (tester) test rojo -> (coder) codigo verde; al cerrar,
  (tutor) reviso que siga siendo material de estudio. Respeto igual las reglas
  de CODER.md/TESTER.md/TUTOR.md.

Los subagentes (A/B) se invocan con la tool Agent (`subagent_type`:
coder/tester/tutor). En C no se invoca ninguno.

## Datos de prueba
Emails *@test.local, materias/notas con prefijo [TEST]. Limpiar al cerrar.
Nunca tocar test@test.com ni la materia real. Verificacion contra una base
aislada/descartable, nunca la real.

## Commits
Sugerime el cuerpo del commit (una linea de resumen + que cambio y por que).
NO ejecutes el commit: lo reviso y lo hago yo.
LA CADENCIA define DOS cosas a la vez: como se AGRUPAN los commits Y donde PARA
el apply. En cada punto de parada: marco los checkbox hechos, SUGIERO el commit
de ese tramo y ME DETENGO — no sigo hasta que vos lo revises y commitees. Esto
vale en los tres modos (A/B/C) y es un override deliberado del "corre hasta
terminar" de /opsx:apply. (Una tarea de solo-verificacion puede no generar
commit; igual paro para tu revision.)
FORMATO DE LOS COMANDOS GIT QUE ME SUGIERAS (Irving usa PowerShell en Windows):
cada `git add` va en UNA SOLA LINEA, rutas separadas por espacio, con "/" y
SIN continuacion de linea con "\" (eso es bash y en PowerShell falla). Nada de
&&, heredocs ni sintaxis de bash. Para el mensaje de commit, dame el texto en
un bloque aparte (asunto + cuerpo) para pegarlo; si das un `git commit`, que sea
valido en PowerShell (un `-m` por parrafo, o here-string @'...'@).
Terminos: "subtarea" = cada checkbox (1.1, 1.2, 2.1...); "grupo" = cada
encabezado numerado (## 1, ## 2...).
Las tres cadencias (de menos a mas granular):
  - POR GRUPO (DEFAULT): hago TODAS las subtareas de un grupo (## 1 entero), ahi
    paro, sugiero el commit del grupo y espero tu revision; luego sigo con ## 2,
    etc. INTENCION: que cada parada/commit sea una pieza COMPLETA y revisable
    (el guard entero, la config entera) — ni tan fina que parta una idea en
    pedazos, ni tan gruesa que mezcle todo. Es el equilibrio por defecto.
  - POR SUBTAREA: paro y commiteo en cada checkbox (1.1, luego 1.2, luego 2.1...).
    INTENCION: maximo control — revisas y commiteas paso a paso. Para cambios
    delicados o cuando querés mirar cada microcambio. Historial muy fino.
  - TODO JUNTO: hago todos los grupos de corrido SIN parar y, al final, paro UNA
    sola vez con UN commit de todo. INTENCION: velocidad — para cambios chicos y
    confiables donde no necesitás revisar por partes.
    SOLO con esta cadencia (TODO JUNTO), al terminar todos los grupos (tester,
    tutor y verificación incluidos), EN EL MENSAJE FINAL DEL APPLY (antes de
    archivar, no después): (1) la opción A: UN commit con el git add de todos los
    archivos y su mensaje; (2) la opción B, SIEMPRE y OBLIGATORIA: UN commit POR
    CADA GRUPO (## 1, ## 2...) con SU git add (archivos concretos) y SU mensaje.
    Si un archivo (p. ej. index.css) tocó varios grupos, decilo y asignalo al
    grupo donde más pesa o indicá git add -p. Los docs/artefactos van en un
    último commit aparte. NO ejecutes ningún commit. Con POR GRUPO o POR
    SUBTAREA, esto no aplica.
  - (ad-hoc) "agrupa X a Y": junta ese rango puntual en un commit; vale solo
    para la fase donde lo pida, no cambia el default.
AL TERMINAR UN /opsx propose (antes de que yo lo apruebe o aplique):
sugerime el/los commit(s) del propose: QUE ARCHIVOS entran (la carpeta del
change openspec/changes/<nombre>/ + cualquier doc que hayas tocado al redactar,
p.ej. BACKLOG.md) y el mensaje de cada uno. Por defecto UN commit (prefijo
"spec:"). NO lo ejecutes.
Y ADEMAS, en ese mismo mensaje de cierre del propose, mostrame el MENU de
opciones para el apply que sigue, para que elija antes de /opsx apply:
  - Modo de ejecucion: A (TDD estricto) / B (TDD versatil, DEFAULT) / C (inline).
  - Cadencia de commits (define donde PARA el apply): por grupo (DEFAULT) /
    por subtarea / todo junto.
Despues del menu, preguntame si apruebo el propose, y recomendame hacer el
apply en una SESION NUEVA (contexto liviano = menos tokens; vos la abris, yo no
puedo). CUANDO CONFIRME, genera un BLOQUE DE TRASPASO (fenced, listo para pegar
en la sesion nueva) con SOLO esto:
  - nombre del change + schema; que los artefactos estan listos y validados;
  - estado del apply (0/N tareas);
  - las TRES opciones de modo por NOMBRE (TDD estricto / TDD versatil / TDD
    inline) y las de cadencia (por grupo / por subtarea / todo junto), SIN
    recomendar ninguna — las elige Irving en la sesion nueva;
  - recordatorio de que la cadencia define donde PARA el apply para revisar y
    commitear;
  - por donde empezar (primera tarea) y que la verificacion API+navegador es
    UNICA al final;
  - una linea con el modelo sugerido (solo el nombre, sin justificar).
NO metas en el bloque la lista de archivos a commitear: eso va APARTE, como la
sugerencia de commit normal del cierre del propose. Si prefiero seguir en la
misma sesion, seguimos sin traspaso.
Cuando sugerir commits durante el trabajo: (1) al terminar el propose; (2) en el
apply, al aprobar cada tarea (default por tarea) o al cerrar cada fase si elijo
esa cadencia; (3) al archivar, si queda algo del cierre. Siempre los SUGIERO,
nunca los ejecuto.

## Archivos especiales
CONTRATO-PUENTE.md es un contrato COMPARTIDO con el proyecto planificador.
No lo cambies unilateralmente: si una feature lo necesita, para y
planteamelo como decision a negociar, no como detalle de implementacion.