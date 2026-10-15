# Chunker — reglas de trabajo

## Flujo
Toda feature: /opsx explore (discutir + evaluar) -> /opsx propose (redactar)
-> Irving revisa -> /opsx apply tarea por tarea (coder) -> Irving revisa
-> tester -> tutor -> Irving commitea -> archivar.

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
final, no por sub-fase. Commit por fase. Los tests no van en esa verificacion
final: se escriben por slice (ver Ciclo SDD + TDD).

## Ciclo SDD + TDD (todo cambio de comportamiento)
- Un cambio de comportamiento genera spec (NO skip_specs). Un refactor puro
  puede saltarla.
- Los escenarios de la spec se vuelven tests, escritos en ROJO ANTES del
  codigo. (Caracterizacion de comportamiento existente es la excepcion: nace
  en verde.)
- En tasks.md, por cada slice de comportamiento: primero el test (rojo), luego
  el codigo (verde). No agrupar todos los tests en una fase final.
- Detalle del metodo: ver DESARROLLO-FEATURES.md (pendiente de escribir).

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

## Archivos especiales
CONTRATO-PUENTE.md es un contrato COMPARTIDO con el proyecto planificador.
No lo cambies unilateralmente: si una feature lo necesita, para y
planteamelo como decision a negociar, no como detalle de implementacion.