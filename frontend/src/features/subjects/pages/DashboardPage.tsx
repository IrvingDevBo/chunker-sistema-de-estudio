import { BridgeIcon, ImportIcon, LibraryIcon, MethodologyIcon, NoteIcon, PendingIcon, PlanTomorrowIcon, ProjectIcon, ReviewIcon, SettingsIcon, SubjectIcon, VideoIcon } from '../../../shared/icons'
import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { formatDate } from '../../../shared/dates/dates'
import { plansService } from '../../plans/services/plansService'
import type { DailyPlan } from '../../plans/types'
import { Tabs } from '../../../shared/components/Tabs'
import { panelId, tabId } from '../../../shared/components/tabIds'
import { WhyBox } from '../../../shared/components/WhyBox'
import { statsService, type Stats } from '../../stats/services/statsService'
import { studyService } from '../../study/services/studyService'
import type { NotaSinTarjetas, NotasSinTarjetas } from '../../study/types'
import { SubjectPeekModal } from '../components/SubjectPeekModal'
import { useNextAction } from '../hooks/useNextAction'
import { useCompleteExpiredBreak } from '../../pomodoro/hooks/useCompleteExpiredBreak'
import { ordenarPorUrgencia } from '../dashboardOrder'
import { avisoPausa } from '../subjectPause'
import { useSubjects } from '../hooks/useSubjects'
import type { Subject, SubjectType } from '../types'
import { SubjectColorPicker } from '../../../shared/subjectColor/SubjectColorPicker'
import { DEFAULT_SUBJECT_COLOR, subjectColorStyle } from '../../../shared/subjectColor/subjectColor'

/** Pestaña del tablero: materias o proyectos (tarea 1.2, navegacion-por-materia). */
type PestanaHub = 'Materias' | 'Proyectos'

/** Clave de localStorage con la última pestaña elegida. */
const CLAVE_PESTANA = 'chunker.hub.pestana'

/**
 * Lee la última pestaña elegida. Tolerante a fallo: si localStorage no está
 * disponible (modo privado, bloqueado), vuelve a 'Materias' sin romper el tablero.
 */
function leerPestana(): PestanaHub {
  try {
    return localStorage.getItem(CLAVE_PESTANA) === 'Proyectos' ? 'Proyectos' : 'Materias'
  } catch {
    return 'Materias'
  }
}

/**
 * Línea de estado de repaso de la tarjeta (D1, ui-hub-repaso-y-mezclas):
 * con repasos vencidos manda esa cifra; si no, el próximo repaso con fecha
 * CONCRETA (nunca relativa — Irving lo pidió explícito, evita ambigüedad de
 * zona horaria). Sin agenda (`nextReview` nulo) no muestra nada.
 */
function lineaRepaso(s: Subject): ReactNode {
  // B1 (spec subject-pause): una materia en pausa muestra el chip de pausa y NO el estado atrasado.
  if (s.pausedAt) return <>En pausa desde el {formatDate(s.pausedAt)}</>
  if (s.reviewsDue > 0) return <><ReviewIcon className="icon" aria-hidden="true" /> {s.reviewsDue} para repasar hoy</>
  // Hora LOCAL vía el helper único (date-display, polish-ui-and-ux D2): la API ya
  // marca los instantes en UTC, así que el parche `timeZone: 'UTC'` sobra y hacía
  // que la fecha no coincidiera con la de otras pantallas.
  if (s.nextReview) return `próximo: ${formatDate(s.nextReview)}`
  return null
}

// B3 (spec subject-study-ui): el orden del hub vive en una función pura aparte (dashboardOrder.ts),
// testeable sola: ordena por urgencia, una "opcional" con repasos hoy va junto a las aTiempo, y una
// materia en pausa va al final.

/**
 * Lista de materias o de proyectos (Fase 8.1), en tarjetas de grilla (tarea 1.3
 * de navegacion-por-materia). Se extrae como componente porque el tablero pinta
 * la misma vista con distinto filtro. Si está vacía no se renderiza.
 */
function ListaSubjects({
  titulo,
  items,
  sinTarjetasPorMateria,
  notasSinTarjetas,
  vacio,
  alta,
  panelPestana,
}: {
  /** Pestaña que este panel representa; si existe, la tarjeta es el tabpanel (D14). */
  panelPestana?: PestanaHub
  vacio: string
  alta: ReactNode
  titulo: ReactNode
  items: Subject[]
  sinTarjetasPorMateria: Record<string, number>
  notasSinTarjetas: NotaSinTarjetas[]
}) {
  // QUÉ: materia cuyo modal informativo está abierto (null = ninguno). POR QUÉ: estado
  // local y descartable; el modal es solo lectura, no cambia datos (4.3).
  const [abierta, setAbierta] = useState<Subject | null>(null)
  return (
    <section
      className="card"
      {...(panelPestana && {
        role: 'tabpanel',
        id: panelId('hub'),
        'aria-labelledby': tabId('hub', panelPestana),
      })}
    >
      <h2>{titulo}</h2>
      {items.length === 0 && <p className="muted">{vacio}</p>}
      <ul className="subjects-grid">
        {items.map((s) => (
          <li
            key={s.id}
            className="subject-card subject-tint subject-card-abrible"
            style={subjectColorStyle(s.color)}
            onClick={() => setAbierta(s)}
          >
            {/* QUÉ: tarjeta calma (2.2) cuyo CUERPO abre el modal informativo (4.3). Siempre
                visible: nombre + color, "Empezar", chip quieto de cierre y repaso del día.
                POR QUÉ: el detalle (pomodoros, min, métricas) vive en el modal. El control
                enfocable REAL es el botón del nombre (teclado/lectores); el onClick del <li>
                solo extiende el área de clic para el mouse. "Empezar" hace stopPropagation
                para no abrir el modal. */}
            <div className="subject-card-cabecera">
              <strong>
                <button
                  type="button"
                  className="subject-card-abrir"
                  aria-haspopup="dialog"
                  onClick={(e) => {
                    e.stopPropagation()
                    setAbierta(s)
                  }}
                >
                  {s.name}
                </button>
              </strong>
            </div>
            <div className="subject-card-datos muted">
              {/* D1/D2 (ui-hub-repaso-y-mezclas): el dato de repaso se SUMA, no decora;
                  sin badge ni color de alarma, aunque la urgencia sea "vencido". */}
              {lineaRepaso(s) && <span>{lineaRepaso(s)}</span>}
              {/* 2.1/2.2: chip QUIETO de cierre — solo si hay notas sin tarjetas
                  (recuperación pendiente, LHTL). Sin color de alarma. */}
              {(sinTarjetasPorMateria[s.id] ?? 0) > 0 && (
                <span className="chip chip-quieto">{sinTarjetasPorMateria[s.id]} sin tarjetas</span>
              )}
              {/* B1 (spec subject-pause): aviso suave de retomar o de pausa larga; no bloquea. */}
              {avisoPausa(s, new Date()) && <span className="muted">{avisoPausa(s, new Date())}</span>}
            </div>
            <div className="subject-card-acciones">
              {/* Tarea 1.4: empezar directo, con esta materia ya elegida en el setup. */}
              <Link
                to={`/estudiar?subject=${s.id}`}
                className="boton-link pequeno"
                title="Empezar a estudiar esta materia"
                onClick={(e) => e.stopPropagation()}
              >
                ▶ Empezar
              </Link>
              {/* 2.3: "Eliminar" salió del hub; vive en SubjectPage (zona de administración). */}
            </div>
          </li>
        ))}
      </ul>
      {abierta && (
        <SubjectPeekModal
          subject={abierta}
          notesWithoutCards={notasSinTarjetas.filter((n) => n.subjectId === abierta.id)}
          onClose={() => setAbierta(null)}
        />
      )}
      {alta}
    </section>
  )
}

/**
 * Dashboard de la Fase 0: demuestra el stack completo funcionando
 * (JWT → interceptor → API protegida → SQLite) con el CRUD de materias,
 * el nivel superior del chunking. En la Fase 1 este dashboard será el punto
 * de partida del ciclo Pomodoro ("proceso, no producto": la UI se centrará
 * en EMPEZAR una sesión, no en metas grandes).
 */
export function DashboardPage() {
  const { subjects, loading, error, create } = useSubjects()

  // Tarea 1.2: el tablero muestra UNA lista a la vez (materias o proyectos),
  // con selector que cuenta cada una. La pestaña elegida se recuerda.
  const [pestana, setPestana] = useState<PestanaHub>(leerPestana)
  function elegirPestana(p: PestanaHub) {
    setPestana(p)
    try {
      localStorage.setItem(CLAVE_PESTANA, p)
    } catch {
      // Sin almacenamiento la pestaña funciona igual; solo no se recuerda.
    }
  }
  const materias = ordenarPorUrgencia(subjects.filter((s) => s.type !== 'Trabajo'))
  const proyectos = subjects.filter((s) => s.type === 'Trabajo')
  // Las pestañas (y el tabpanel que enlaza a ellas) solo existen cuando hay algo que listar.
  const hayPestanas = !loading && !error && subjects.length > 0

  // Seguimiento (PRD §5.7): racha, repasos de hoy, totales.
  const [stats, setStats] = useState<Stats | null>(null)
  useEffect(() => {
    statsService.get().then(setStats).catch(() => setStats(null))
  }, [])

  // Plan de HOY (Fase 5.3): lo que planeaste anoche. Se muestra como accesos
  // directos a esos temas — retoma el hilo sin pensar qué tocaba.
  const [planHoy, setPlanHoy] = useState<DailyPlan | null>(null)
  const [planListo, setPlanListo] = useState(false)
  useEffect(() => {
    plansService.getToday().then(setPlanHoy).catch(() => setPlanHoy(null)).finally(() => setPlanListo(true))
  }, [])

  // D6: UNA acción principal según lo que toca (pendiente → repasar → plan → continuar → empezar). El botón
  // se pinta solo cuando todo lo que decide ya cargó, para que no cambie de texto delante del usuario.
  // D8 (paso 0): si cerraste la app durante el descanso y ya venció, el bloque se completa solo y se avisa.
  const avisoDescanso = useCompleteExpiredBreak()
  const accion = useNextAction({ subjects, plan: planHoy })

  // D1: avisos bajo la acción principal (máximo 3: reportadas, notas sin tarjetas, planificar mañana).
  const [reportadasN, setReportadasN] = useState(0)
  useEffect(() => {
    studyService.getTarjetasReportadas().then((r) => setReportadasN(r.length)).catch(() => setReportadasN(0))
  }, [])
  // "Planificar mañana" solo desde las 20:00 y si todavía no hay plan para mañana (hora LOCAL).
  const [sinPlanManana, setSinPlanManana] = useState(false)
  useEffect(() => {
    const ahora = new Date()
    if (ahora.getHours() < 20) return
    const m = new Date(ahora.getFullYear(), ahora.getMonth(), ahora.getDate() + 1)
    const manana = `${m.getFullYear()}-${String(m.getMonth() + 1).padStart(2, '0')}-${String(m.getDate()).padStart(2, '0')}`
    plansService.getByDate(manana)
      .then((p) => setSinPlanManana(!p || p.items.length === 0))
      .catch(() => setSinPlanManana(false))
  }, [])
  const accionLista = accion !== null && planListo && !loading

  // Fase 11.1: notas que se escribieron y nunca se convirtieron en tarjetas.
  // Es la fuga más silenciosa del sistema: la sesión "salió bien", la nota
  // existe, y aun así en un mes no queda nada porque nunca entró a la cola.
  const [sinTarjetas, setSinTarjetas] = useState<NotasSinTarjetas | null>(null)
  useEffect(() => {
    studyService.getNotasSinTarjetas().then(setSinTarjetas).catch(() => setSinTarjetas(null))
  }, [])

  // QUÉ: conteo de notas sin tarjetas AGRUPADO por materia (grupo 2.1). POR QUÉ: la
  // tarjeta calma muestra un chip quieto "N sin tarjetas" solo donde hay algo por
  // cerrar; reusa el endpoint existente en vez de sumar uno nuevo.
  const sinTarjetasPorMateria: Record<string, number> = {}
  for (const n of sinTarjetas?.notes ?? []) {
    sinTarjetasPorMateria[n.subjectId] = (sinTarjetasPorMateria[n.subjectId] ?? 0) + 1
  }

  // QUÉ: el alta de materia/proyecto arranca COLAPSADA (1.3). POR QUÉ: crear materias
  // es administración, ocasional; el hub debe dedicarse a empezar a estudiar.
  const [mostrarAlta, setMostrarAlta] = useState(false)

  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [color, setColor] = useState(DEFAULT_SUBJECT_COLOR)
  // Fase 8.1: qué se crea — una materia (estudio) o un proyecto (trabajo).
  const [type, setType] = useState<SubjectType>('Estudio')
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleCreate(e: FormEvent) {
    e.preventDefault()
    setFormError(null)
    setSaving(true)
    try {
      await create({ name, description: description || null, color, type })
      setName('')
      setDescription('')
      setMostrarAlta(false)
    } catch (err) {
      setFormError(getApiErrorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  // UX-6 (subject-study-ui): el alta de materia se pinta DENTRO de la sección "Mis
  // materias/proyectos". POR QUÉ: era un bloque suelto lejos de la lista a la que pertenece;
  // junto a ella se encuentra donde se espera. Sigue colapsada por defecto (ver mostrarAlta).
  const altaNode = (
    <div className="nueva-materia">
      {!mostrarAlta ? (
        <button type="button" className="secundario" onClick={() => setMostrarAlta(true)}>
          + Nueva materia
        </button>
      ) : (
      <>
      <h2>{type === 'Trabajo' ? 'Nuevo proyecto' : 'Nueva materia'}</h2>
      <p className="muted">
        {type === 'Trabajo' ? (
          <>
            Un <strong>proyecto</strong> usa el mismo ciclo, pero cada bloque abre
            declarando un objetivo y cierra con registro y pendientes:
            Proyecto → Tarea → bloques de trabajo.
          </>
        ) : (
          <>
            Las materias son el nivel superior del <strong>chunking</strong>:
            Materia → Tema → Nota. Los temas se crean al estudiar y las notas
            viven en la <LibraryIcon className="icon" aria-hidden="true" /> Biblioteca.
          </>
        )}
      </p>

      {/* Fase 8.1: el TIPO decide el vocabulario y el flujo del ciclo. */}
      <div className="modo-sesion">
        <button
          type="button"
          className={`modo-opcion ${type === 'Estudio' ? '' : 'secundario'}`}
          aria-pressed={type === 'Estudio'}
          onClick={() => setType('Estudio')}
        >
          <SubjectIcon className="icon" aria-hidden="true" /> Materia
          <span className="muted">Estudiar (notas y repaso)</span>
        </button>
        <button
          type="button"
          className={`modo-opcion ${type === 'Trabajo' ? '' : 'secundario'}`}
          aria-pressed={type === 'Trabajo'}
          onClick={() => setType('Trabajo')}
        >
          <ProjectIcon className="icon" aria-hidden="true" /> Proyecto
          <span className="muted">Trabajar (objetivo y registro)</span>
        </button>
      </div>

      <form className="row-form" onSubmit={handleCreate}>
        <input
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="Ej. React, Álgebra, Inglés…"
          required
          maxLength={100}
        />
        <input
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder="Descripción (opcional)"
          maxLength={500}
        />
        <SubjectColorPicker value={color} onChange={setColor} />
        <button type="submit" disabled={saving}>
          {saving ? 'Guardando…' : 'Agregar'}
        </button>
      </form>
      <button type="button" className="secundario pequeno" onClick={() => setMostrarAlta(false)}>
        Cancelar
      </button>
      </>
      )}
      {formError && <p className="error">{formError}</p>}
    </div>
  )

  return (
    <div className="page">

      <main className="content width-wide tablero">
        {/* "Proceso, no producto" (técnica 8): el tablero empuja UNA acción —
            empezar un pomodoro — no muestra metas grandes. */}
        <section className="card cta-estudiar">
          <div>
            <h2>¿Listo para estudiar?</h2>
            <p className="muted">
              25 min de foco → 5 de notas de memoria → 3 sin pantalla. Solo empieza.
            </p>
            {/* Fase 11.5: el ritual escrito. Discreto a propósito — se busca una vez,
                cuando no recuerdas en qué orden va cada cosa.
                QUÉ/POR QUÉ (D11): vive DENTRO del bloque de texto, bajo la descripción,
                para no ocupar una fila propia del flex-wrap del hero. */}
            <p className="muted enlace-ritual">
              <Link to="/metodologia#flujos">¿Cómo se usa esto?</Link>
            </p>
          </div>
          <div className="cta-botones">
            {/* QUÉ: puerta canónica (5.2, D6). POR QUÉ: una sola acción primaria que propone qué toca; las demás
                puertas llevan etiquetas distintas (tarjeta: "Empezar"; SubjectPage: "Estudiar esta materia")
                para que no haya dos iguales con distinto comportamiento (Nielsen #4). */}
            {accionLista && (
              <Link to={accion.to} className="boton-link">
                {accion.label}
              </Link>
            )}
            <Link to="/videos" className="boton-link secundario">
              <VideoIcon className="icon" aria-hidden="true" /> Videos
            </Link>
          </div>
        </section>

        {/* D1: avisos (máximo 3). Un aviso sin nada que contar no se pinta; sin avisos, la sección tampoco. */}
        {(reportadasN > 0 || (sinTarjetas?.total ?? 0) > 0 || sinPlanManana) && (
          <section className="avisos" aria-label="Avisos">
            {reportadasN > 0 && (
              <Link to="/bancos" className="aviso">
                <span>Tarjetas reportadas</span> <span className="chip">{reportadasN}</span>
              </Link>
            )}
            {sinTarjetas && sinTarjetas.total > 0 && (
              <Link
                to={`/biblioteca?subject=${sinTarjetas.notes[0]?.subjectId ?? ''}&topic=${sinTarjetas.notes[0]?.topicId ?? ''}`}
                className="aviso"
              >
                <span>Notas sin tarjetas</span> <span className="chip">{sinTarjetas.total}</span>
              </Link>
            )}
            {sinPlanManana && (
              <Link to="/planificar" className="aviso">
                <PlanTomorrowIcon className="icon" aria-hidden="true" /> <span>Planificar mañana</span>
              </Link>
            )}
          </section>
        )}

        {avisoDescanso && <p className="aviso-descanso" role="status">{avisoDescanso}</p>}

        {/* 1.2: orden de lectura = acción de estudio (arriba) → materias → stats y alta
            (subordinadas). Mismo orden en móvil (DOM) y en escritorio (grid-areas). */}
        {/* Columna principal del tablero (layout en pantalla ancha): materias y proyectos. */}
        <div className="tablero-principal">
        {/* Fase 8.1: materias y proyectos van en secciones SEPARADAS — son dos
            flujos distintos (adquirir vs. desempeñar) y mezclarlos en una lista
            obliga a leer el chip para saber qué abre cada uno. */}
        {loading && <p className="muted">Cargando…</p>}
        {error && <p className="error">{error}</p>}
        {!loading && !error && subjects.length === 0 && (
          <section className="card">
            <p className="muted">
              Aún no hay materias ni proyectos. Crea el primero: es el primer paso del
              hábito (y los hábitos se construyen empezando, no planeando).
            </p>
          </section>
        )}

        {hayPestanas && (
          // QUÉ: pestañas accesibles (D14) unidas a la tarjeta de la lista, que es su tabpanel.
          // POR QUÉ: reemplaza el grupo de botones con aria-pressed; el lector anuncia la
          // pestaña seleccionada y el teclado usa flechas/Home/End (patrón WAI-ARIA).
          <Tabs
            label="Ver materias o proyectos"
            idPrefix="hub"
            selectedId={pestana}
            onSelect={(id) => elegirPestana(id as PestanaHub)}
            tabs={[
              { id: 'Materias', label: <><SubjectIcon className="icon" aria-hidden="true" /> Materias</>, count: materias.length },
              { id: 'Proyectos', label: <><ProjectIcon className="icon" aria-hidden="true" /> Proyectos</>, count: proyectos.length },
            ]}
          />
        )}

        {pestana === 'Materias' ? (
          <ListaSubjects
            titulo={<><SubjectIcon className="icon" aria-hidden="true" /> Mis materias</>}
            items={materias}
            sinTarjetasPorMateria={sinTarjetasPorMateria}
            notasSinTarjetas={sinTarjetas?.notes ?? []}
            vacio="Todavía no tienes materias. Crea una abajo."
            alta={altaNode}
            panelPestana={hayPestanas ? 'Materias' : undefined}
          />
        ) : (
          <ListaSubjects
            titulo={<><ProjectIcon className="icon" aria-hidden="true" /> Mis proyectos</>}
            items={proyectos}
            sinTarjetasPorMateria={sinTarjetasPorMateria}
            notasSinTarjetas={sinTarjetas?.notes ?? []}
            vacio="Todavía no tienes proyectos. Crea uno abajo."
            alta={altaNode}
            panelPestana={hayPestanas ? 'Proyectos' : undefined}
          />
        )}
        </div>

        {/* Seguimiento y hábitos (PRD §5.7): la racha visible es la
            recompensa del hábito ("don't break the chain", técnica 10). */}
        {/* Tarea 2.1 (navegacion-por-materia): bloque GLOBAL compacto del hub.
            La racha es global a propósito (recompensa del hábito, LHTL ficha 13).
            Las entradas que cruzan materias (repaso de todo, intercalar, planificar)
            van aquí aunque /stats falle: no deben desaparecer del tablero. Las
            estadísticas por materia viven en cada tarjeta (son informativas). */}
        <section className="card hoy-global">
          {stats && (
            <div className="stats-fila">
              <div className="stat">
                <span className="stat-numero">🔥 {stats.streakDays}</span>
                <span className="muted">{stats.streakDays === 1 ? 'día de racha' : 'días de racha'}</span>
              </div>
              <div className="stat">
                <span className="stat-numero">🍅 {stats.pomodorosToday}</span>
                <span className="muted">pomodoros hoy ({stats.pomodorosThisWeek} en 7 días)</span>
              </div>
              <div className="stat">
                <span className="stat-numero"><ReviewIcon className="icon" aria-hidden="true" /> {stats.pendingReviews}</span>
                <span className="muted">repasos pendientes ({stats.reviewsDoneToday} hechos hoy)</span>
              </div>
              <div className="stat">
                <span className="stat-numero"><NoteIcon className="icon" aria-hidden="true" /> {stats.totalNotes}</span>
                <span className="muted">notas · {stats.totalCards} tarjetas</span>
              </div>
            </div>
          )}
          {/* Plan de HOY (Fase 5.3, tarea 2.2): lo que planeaste anoche, como
              accesos directos. Vive en el bloque global; si no hay plan, no se pinta. */}
          {planHoy && planHoy.items.length > 0 && (
            <div className="plan-hoy-bloque">
              <p>
                <strong><PlanTomorrowIcon className="icon" aria-hidden="true" /> Tu plan para hoy</strong>
              </p>
              <ul className="plan-hoy-lista">
                {planHoy.items.map((item) => (
                  <li key={item.id}>
                    {item.topicId ? (
                      // Ítem anclado a un tema → acceso directo a ese tema en la
                      // Biblioteca vía query params (?subject=&topic=), y "Estudiar" que
                      // abre el Setup con materia y tema prellenados (no arranca solo).
                      <>
                        <Link to={`/biblioteca?subject=${item.subjectId}&topic=${item.topicId}`}>
                          <PendingIcon className="icon" aria-hidden="true" /> {item.text}
                          <span className="muted"> · {item.subjectName} / {item.topicName}</span>
                        </Link>{' '}
                        <Link
                          to={`/estudiar?subject=${item.subjectId}&topic=${item.topicId}`}
                          className="boton-link secundario"
                        >
                          Estudiar
                        </Link>
                      </>
                    ) : (
                      <span><PendingIcon className="icon" aria-hidden="true" /> {item.text}</span>
                    )}
                  </li>
                ))}
              </ul>
            </div>
          )}
          {/* Fase 11.1 (tarea 2.3): la señal de cierre de ciclo. Vive en el bloque
              global; solo se pinta si hay algo que hacer — un panel de "todo al día"
              ocupa sitio y enseña a ignorar la zona donde sí aparecerá algo importante. */}
          {sinTarjetas && sinTarjetas.total > 0 && (
            <div className="notas-sin-tarjeta-bloque">
              <p>
                <strong><NoteIcon className="icon" aria-hidden="true" /> Notas sin tarjeta</strong>{' '}
                <span className="chip">{sinTarjetas.total}</span>
              </p>
              <ul className="plan-hoy-lista">
                {/* Hasta 3: el mismo tope que el planner. Una lista larga se
                    lee como una deuda y se deja de mirar. */}
                {sinTarjetas.notes.slice(0, 3).map((n) => (
                  <li key={n.id}>
                    <Link to={`/biblioteca?subject=${n.subjectId}&topic=${n.topicId}`}>
                      <NoteIcon className="icon" aria-hidden="true" /> {n.title}
                      <span className="muted">
                        {' '}· {n.subjectName} / {n.topicName} · hace{' '}
                        {n.daysSinceCreation === 1 ? '1 día' : `${n.daysSinceCreation} días`}
                      </span>
                    </Link>
                  </li>
                ))}
              </ul>
              {sinTarjetas.total > 3 && (
                <p className="muted">y {sinTarjetas.total - 3} más.</p>
              )}
              <p className="microtexto-pedagogico">
                Ábrelas y crea sus tarjetas.{' '}
                <WhyBox title="¿por qué no basta con haberla escrito?">
                  Escribir la nota es <strong>elaboración</strong>: te obliga a poner el material
                  en tus palabras, y por eso funciona. Pero lo que fija el recuerdo a largo plazo
                  es <strong>recuperarlo</strong> después, cuando ya se estaba borrando — y para
                  eso hace falta una pregunta que lo pida. Sin tarjeta, la nota es un archivo que
                  puedes releer, no un recuerdo que puedas usar. Chunker no las genera por ti a
                  propósito: decidir qué merece recuperarse es la mitad del estudio.
                </WhyBox>
              </p>
            </div>
          )}
          <div className="cta-botones">
            {/* D3 (ui-hub-repaso-y-mezclas): ya no va directo a /repaso-espaciado — pasa por
                /mezclas, donde "Repasar todo" sigue siendo la acción principal. */}
            <Link to="/mezclas" className="boton-link secundario">
              <ReviewIcon className="icon" aria-hidden="true" /> Repasar hoy (todo){stats && stats.pendingReviews > 0 && ` (${stats.pendingReviews})`}
            </Link>
          </div>
        </section>


        {/* Tarea 2.4 (navegacion-por-materia): "Otros" son funciones de uso ocasional,
            fuera del flujo de estudio. Puente es una vista para el planificador externo
            (CONTRATO-PUENTE.md): no se usa a diario, por eso va aquí. */}
        <section className="card otros">
          <p className="muted">
            <strong>Otros</strong>
          </p>
          <div className="cta-botones">
            <Link to="/importar" className="boton-link secundario pequeno">
              <ImportIcon className="icon" aria-hidden="true" /> Importar
            </Link>
            <Link to="/puente" className="boton-link secundario pequeno">
              <BridgeIcon className="icon" aria-hidden="true" /> Puente
            </Link>
            <Link to="/metodologia" className="boton-link secundario pequeno">
              <MethodologyIcon className="icon" aria-hidden="true" /> Metodología
            </Link>
            <Link to="/ajustes" className="boton-link secundario pequeno">
              <SettingsIcon className="icon" aria-hidden="true" /> Ajustes
            </Link>
          </div>
        </section>
      </main>
    </div>
  )
}
