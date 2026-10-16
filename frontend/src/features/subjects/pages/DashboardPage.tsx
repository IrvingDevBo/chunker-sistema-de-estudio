import { useEffect, useState, type FormEvent } from 'react'
import { ThemeToggle } from '../../../shared/theme/ThemeToggle'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { useAuth } from '../../auth/hooks/useAuth'
import { plansService } from '../../plans/services/plansService'
import type { DailyPlan } from '../../plans/types'
import { WhyBox } from '../../../shared/components/WhyBox'
import { statsService, type Stats } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import type { Metrics } from '../../metrics/types'
import { studyService } from '../../study/services/studyService'
import type { NotasSinTarjetas } from '../../study/types'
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

/** Resumen estimado-vs-real de una tarjeta. `undefined` = aún cargando o falló. */
function resumenMetricas(m: Metrics | undefined): string {
  if (!m) return '—'
  if (m.totalEstimatedMin === 0) return `${m.totalActualMin} min reales (sin estimar)`
  return `${m.totalActualMin} de ${m.totalEstimatedMin} min estimados`
}

/**
 * Línea de estado de repaso de la tarjeta (D1, ui-hub-repaso-y-mezclas):
 * con repasos vencidos manda esa cifra; si no, el próximo repaso con fecha
 * CONCRETA (nunca relativa — Irving lo pidió explícito, evita ambigüedad de
 * zona horaria). Sin agenda (`nextReview` nulo) no muestra nada.
 */
function lineaRepaso(s: Subject): string | null {
  if (s.reviewsDue > 0) return `🔁 ${s.reviewsDue} para repasar hoy`
  // timeZone: 'UTC' — el backend agenda en UTC (DateTime.UtcNow); sin esto, a
  // la izquierda del meridiano de Greenwich la fecha mostrada puede retroceder
  // un día frente a la que el backend realmente agendó.
  if (s.nextReview)
    return `próximo: ${new Date(s.nextReview).toLocaleDateString('es-AR', { timeZone: 'UTC' })}`
  return null
}

/** Rango de orden por urgencia (D2): vencido primero, luego aTiempo, luego opcional. */
const RANGO_URGENCIA: Record<string, number> = { vencido: 0, aTiempo: 1, opcional: 2 }

/**
 * Ordena las materias por `reviewUrgency` (D2, ui-hub-repaso-y-mezclas): solo
 * ORDENA, no oculta ni decora. `Array.sort` es estable, así que materias con
 * la misma urgencia conservan su orden relativo de llegada. Una urgencia
 * ausente/desconocida se trata como "aTiempo" (mismo default que el backend,
 * `SuggestionUrgency.OnTime`): no rompe el orden ni empuja la materia al final.
 */
function ordenarPorUrgencia(items: Subject[]): Subject[] {
  const rango = (s: Subject) => RANGO_URGENCIA[s.reviewUrgency] ?? RANGO_URGENCIA.aTiempo
  return [...items].sort((a, b) => rango(a) - rango(b))
}

/**
 * Lista de materias o de proyectos (Fase 8.1), en tarjetas de grilla (tarea 1.3
 * de navegacion-por-materia). Se extrae como componente porque el tablero pinta
 * la misma vista con distinto filtro. Si está vacía no se renderiza.
 * `pomodorosPorNombre` es null mientras /stats no llegó; la relación es por
 * NOMBRE porque el DTO de /stats no trae id (limitación conocida).
 */
function ListaSubjects({
  titulo,
  items,
  onDelete,
  pomodorosPorNombre,
  metricas,
}: {
  titulo: string
  items: Subject[]
  onDelete: (id: string, name: string) => void
  pomodorosPorNombre: Record<string, number> | null
  metricas: Record<string, Metrics>
}) {
  if (items.length === 0) return null
  return (
    <section className="card">
      <h2>{titulo}</h2>
      <ul className="subjects-grid">
        {items.map((s) => (
          <li key={s.id} className="subject-card subject-tint" style={subjectColorStyle(s.color)}>
            <div className="subject-card-cabecera">
              <strong>
                {/* Tareas 3.1 y 4.1: materias y proyectos abren su pantalla de detalle. */}
                <Link to={`/materia/${s.id}`}>{s.name}</Link>
              </strong>
            </div>
            {s.description && <span className="muted">{s.description}</span>}
            <div className="subject-card-datos muted">
              <span>🍅 {pomodorosPorNombre === null ? '—' : (pomodorosPorNombre[s.name] ?? 0)} pomodoros</span>
              <span>{resumenMetricas(metricas[s.id])}</span>
              {/* D1/D2 (ui-hub-repaso-y-mezclas): el dato de repaso se SUMA, no decora;
                  sin badge ni color de alarma, aunque la urgencia sea "vencido". */}
              {lineaRepaso(s) && <span>{lineaRepaso(s)}</span>}
            </div>
            <div className="subject-card-acciones">
              {/* Tarea 1.4: empezar directo, con esta materia ya elegida en el setup. */}
              <Link
                to={`/estudiar?subject=${s.id}`}
                className="boton-link pequeno"
                title="Empezar a estudiar esta materia"
              >
                ▶ Empezar
              </Link>
              {/* Fase 8.4: acceso directo al estimado-vs-real de esta materia. */}
              <Link to={`/metricas?subject=${s.id}`} className="boton-link secundario pequeno" title="Métricas">
                📊
              </Link>
              <button className="ghost danger pequeno" onClick={() => onDelete(s.id, s.name)}>
                Eliminar
              </button>
            </div>
          </li>
        ))}
      </ul>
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
  const { user, logout } = useAuth()
  const { subjects, loading, error, create, remove } = useSubjects()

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

  // Tarea 1.3: estimado-vs-real por tarjeta. Una petición por materia; si una
  // falla, su tarjeta muestra "—" y no afecta a las demás.
  const [metricas, setMetricas] = useState<Record<string, Metrics>>({})
  const idsKey = subjects.map((s) => s.id).join(',')
  useEffect(() => {
    const ids = idsKey ? idsKey.split(',') : []
    let vigente = true
    Promise.allSettled(ids.map((id) => metricsService.get(id))).then((resultados) => {
      if (!vigente) return
      const mapa: Record<string, Metrics> = {}
      for (const r of resultados) {
        if (r.status === 'fulfilled') mapa[r.value.subjectId] = r.value
      }
      setMetricas(mapa)
    })
    return () => {
      vigente = false
    }
  }, [idsKey])

  // Seguimiento (PRD §5.7): racha, repasos de hoy, totales.
  const [stats, setStats] = useState<Stats | null>(null)
  useEffect(() => {
    statsService.get().then(setStats).catch(() => setStats(null))
  }, [])

  // Pomodoros por materia, desde /stats (relación por nombre; ver ListaSubjects).
  const pomodorosPorNombre = stats
    ? Object.fromEntries(stats.bySubject.map((x) => [x.subject, x.pomodoros]))
    : null

  // Plan de HOY (Fase 5.3): lo que planeaste anoche. Se muestra como accesos
  // directos a esos temas — retoma el hilo sin pensar qué tocaba.
  const [planHoy, setPlanHoy] = useState<DailyPlan | null>(null)
  useEffect(() => {
    plansService.getToday().then(setPlanHoy).catch(() => setPlanHoy(null))
  }, [])

  // Fase 11.1: notas que se escribieron y nunca se convirtieron en tarjetas.
  // Es la fuga más silenciosa del sistema: la sesión "salió bien", la nota
  // existe, y aun así en un mes no queda nada porque nunca entró a la cola.
  const [sinTarjetas, setSinTarjetas] = useState<NotasSinTarjetas | null>(null)
  useEffect(() => {
    studyService.getNotasSinTarjetas().then(setSinTarjetas).catch(() => setSinTarjetas(null))
  }, [])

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
    } catch (err) {
      setFormError(getApiErrorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  async function handleDelete(id: string, subjectName: string) {
    // confirm nativo: suficiente para la Fase 0; se reemplazará por un
    // modal propio cuando exista el sistema de diseño.
    if (!window.confirm(`¿Eliminar la materia "${subjectName}"?`)) return
    try {
      await remove(id)
    } catch (err) {
      setFormError(getApiErrorMessage(err))
    }
  }

  return (
    <div className="page">
      <header className="topbar">
        <span className="brand">🧠 Chunker</span>
        <div className="topbar-right">
          <ThemeToggle />
          <span className="muted">Hola, {user?.name}</span>
          <button className="ghost" onClick={logout}>
            Cerrar sesión
          </button>
        </div>
      </header>

      <main className="content tablero">
        {/* "Proceso, no producto" (técnica 8): el tablero empuja UNA acción —
            empezar un pomodoro — no muestra metas grandes. */}
        <section className="card cta-estudiar">
          <div>
            <h2>¿Listo para estudiar?</h2>
            <p className="muted">
              25 min de foco → 5 de notas de memoria → 3 sin pantalla. Solo empieza.
            </p>
          </div>
          <div className="cta-botones">
            <Link to="/estudiar" className="boton-link">
              🍅 Empezar a estudiar
            </Link>
            <Link to="/videos" className="boton-link secundario">
              🎬 Videos
            </Link>
          </div>
          {/* Fase 11.5: el ritual escrito. Discreto a propósito — se busca una
              vez, cuando no recuerdas en qué orden va cada cosa. */}
          <p className="muted enlace-ritual">
            <Link to="/metodologia#flujos">¿Cómo se usa esto?</Link>
          </p>
        </section>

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
                <span className="stat-numero">🔁 {stats.pendingReviews}</span>
                <span className="muted">repasos pendientes ({stats.reviewsDoneToday} hechos hoy)</span>
              </div>
              <div className="stat">
                <span className="stat-numero">✍️ {stats.totalNotes}</span>
                <span className="muted">notas · {stats.totalCards} tarjetas</span>
              </div>
            </div>
          )}
          {/* Plan de HOY (Fase 5.3, tarea 2.2): lo que planeaste anoche, como
              accesos directos. Vive en el bloque global; si no hay plan, no se pinta. */}
          {planHoy && planHoy.items.length > 0 && (
            <div className="plan-hoy-bloque">
              <p>
                <strong>🌙 Tu plan para hoy</strong>
              </p>
              <ul className="plan-hoy-lista">
                {planHoy.items.map((item) => (
                  <li key={item.id}>
                    {item.topicId ? (
                      // Ítem anclado a un tema → acceso directo a ese tema en la
                      // Biblioteca vía query params (?subject=&topic=).
                      <Link to={`/biblioteca?subject=${item.subjectId}&topic=${item.topicId}`}>
                        📌 {item.text}
                        <span className="muted"> · {item.subjectName} / {item.topicName}</span>
                      </Link>
                    ) : (
                      <span>📌 {item.text}</span>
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
                <strong>📝 Notas sin tarjeta</strong>{' '}
                <span className="chip">{sinTarjetas.total}</span>
              </p>
              <ul className="plan-hoy-lista">
                {/* Hasta 3: el mismo tope que el planner. Una lista larga se
                    lee como una deuda y se deja de mirar. */}
                {sinTarjetas.notes.slice(0, 3).map((n) => (
                  <li key={n.id}>
                    <Link to={`/biblioteca?subject=${n.subjectId}&topic=${n.topicId}`}>
                      📄 {n.title}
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
            {/* D3 (ui-hub-repaso-y-mezclas): ya no va directo a /repaso — pasa por
                /mezclas, donde "Repasar todo" sigue siendo la acción principal. */}
            <Link to="/mezclas" className="boton-link secundario">
              🔁 Repasar hoy (todo){stats && stats.pendingReviews > 0 && ` (${stats.pendingReviews})`}
            </Link>
            <Link to="/intercalar" className="boton-link secundario">
              🔀 Intercalar
            </Link>
            <Link to="/planificar" className="boton-link secundario">
              🌙 Planificar mañana
            </Link>
          </div>
        </section>

        <section className="card nueva-materia">
          <h2>{type === 'Trabajo' ? 'Nuevo proyecto' : 'Nueva materia'}</h2>
          <p className="muted">
            {type === 'Trabajo' ? (
              <>
                Un <strong>proyecto</strong> usa el mismo ciclo, pero cada bloque abre
                declarando un objetivo y cierra con bitácora y pendientes:
                Proyecto → Tarea → bloques de trabajo.
              </>
            ) : (
              <>
                Las materias son el nivel superior del <strong>chunking</strong>:
                Materia → Tema → Nota. Los temas se crean al estudiar y las notas
                viven en la 📚 Biblioteca.
              </>
            )}
          </p>

          {/* Fase 8.1: el TIPO decide el vocabulario y el flujo del ciclo. */}
          <div className="modo-sesion">
            <button
              type="button"
              className={`modo-opcion ${type === 'Estudio' ? 'activo' : ''}`}
              aria-pressed={type === 'Estudio'}
              onClick={() => setType('Estudio')}
            >
              📚 Materia
              <span className="muted">Estudiar (notas y repaso)</span>
            </button>
            <button
              type="button"
              className={`modo-opcion ${type === 'Trabajo' ? 'activo' : ''}`}
              aria-pressed={type === 'Trabajo'}
              onClick={() => setType('Trabajo')}
            >
              💼 Proyecto
              <span className="muted">Trabajar (objetivo y bitácora)</span>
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
          {formError && <p className="error">{formError}</p>}
        </section>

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

        {!loading && !error && subjects.length > 0 && (
          <div className="vista-toggle" role="group" aria-label="Ver materias o proyectos">
            <button
              type="button"
              className={`ghost pequeno ${pestana === 'Materias' ? 'activo' : ''}`}
              aria-pressed={pestana === 'Materias'}
              onClick={() => elegirPestana('Materias')}
            >
              📚 Materias · {materias.length}
            </button>
            <button
              type="button"
              className={`ghost pequeno ${pestana === 'Proyectos' ? 'activo' : ''}`}
              aria-pressed={pestana === 'Proyectos'}
              onClick={() => elegirPestana('Proyectos')}
            >
              💼 Proyectos · {proyectos.length}
            </button>
          </div>
        )}

        {pestana === 'Materias' ? (
          materias.length === 0 ? (
            <p className="muted">Todavía no tienes materias. Crea una arriba.</p>
          ) : (
            <ListaSubjects
              titulo="📚 Mis materias"
              items={materias}
              onDelete={handleDelete}
              pomodorosPorNombre={pomodorosPorNombre}
              metricas={metricas}
            />
          )
        ) : proyectos.length === 0 ? (
          <p className="muted">Todavía no tienes proyectos. Crea uno arriba.</p>
        ) : (
          <ListaSubjects
            titulo="💼 Mis proyectos"
            items={proyectos}
            onDelete={handleDelete}
            pomodorosPorNombre={pomodorosPorNombre}
            metricas={metricas}
          />
        )}
        </div>

        {/* Tarea 2.4 (navegacion-por-materia): "Otros" son funciones de uso ocasional,
            fuera del flujo de estudio. Puente es una vista para el planificador externo
            (CONTRATO-PUENTE.md): no se usa a diario, por eso va aquí. */}
        <section className="card otros">
          <p className="muted">
            <strong>Otros</strong>
          </p>
          <div className="cta-botones">
            <Link to="/importar" className="boton-link secundario pequeno">
              📥 Importar
            </Link>
            <Link to="/puente" className="boton-link secundario pequeno">
              🔗 Puente
            </Link>
            <Link to="/metodologia" className="boton-link secundario pequeno">
              🧭 Metodología
            </Link>
            <Link to="/ajustes" className="boton-link secundario pequeno">
              ⚙️ Ajustes
            </Link>
          </div>
        </section>
      </main>
    </div>
  )
}
