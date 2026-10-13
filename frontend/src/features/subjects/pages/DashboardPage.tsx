import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { useAuth } from '../../auth/hooks/useAuth'
import { plansService } from '../../plans/services/plansService'
import type { PlanDiario } from '../../plans/types'
import { WhyBox } from '../../../shared/components/WhyBox'
import { statsService, type Stats } from '../../stats/services/statsService'
import { studyService } from '../../study/services/studyService'
import type { NotasSinTarjetas } from '../../study/types'
import { useSubjects } from '../hooks/useSubjects'
import type { Subject, TipoMateria } from '../types'

/**
 * Lista de materias o de proyectos (Fase 8.1). Se extrae como componente
 * porque el tablero ahora pinta dos listas idénticas con distinto filtro.
 * Si está vacía no se renderiza: una sección "Mis proyectos" en cero solo
 * ocupa sitio a quien nunca usa el modo trabajo.
 */
function ListaSubjects({
  titulo,
  items,
  onDelete,
}: {
  titulo: string
  items: Subject[]
  onDelete: (id: string, nombre: string) => void
}) {
  if (items.length === 0) return null
  return (
    <section className="card">
      <h2>{titulo}</h2>
      <ul className="subject-list">
        {items.map((s) => (
          <li key={s.id} className="subject-item">
            <span className="subject-color" style={{ backgroundColor: s.color ?? '#64748b' }} />
            <div className="subject-text">
              <strong>{s.nombre}</strong>
              {s.descripcion && <span className="muted">{s.descripcion}</span>}
            </div>
            {/* Fase 8.4: acceso directo al estimado-vs-real de esta materia. */}
            <Link to={`/metricas?subject=${s.id}`} className="boton-link secundario pequeno" title="Métricas">
              📊
            </Link>
            <button className="ghost danger" onClick={() => onDelete(s.id, s.nombre)}>
              Eliminar
            </button>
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

  // Seguimiento (PRD §5.7): racha, repasos de hoy, totales.
  const [stats, setStats] = useState<Stats | null>(null)
  useEffect(() => {
    statsService.get().then(setStats).catch(() => setStats(null))
  }, [])

  // Plan de HOY (Fase 5.3): lo que planeaste anoche. Se muestra como accesos
  // directos a esos temas — retoma el hilo sin pensar qué tocaba.
  const [planHoy, setPlanHoy] = useState<PlanDiario | null>(null)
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

  const [nombre, setNombre] = useState('')
  const [descripcion, setDescripcion] = useState('')
  const [color, setColor] = useState('#7c3aed')
  // Fase 8.1: qué se crea — una materia (estudio) o un proyecto (trabajo).
  const [tipo, setTipo] = useState<TipoMateria>('Estudio')
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleCreate(e: FormEvent) {
    e.preventDefault()
    setFormError(null)
    setSaving(true)
    try {
      await create({ nombre, descripcion: descripcion || null, color, tipo })
      setNombre('')
      setDescripcion('')
    } catch (err) {
      setFormError(getApiErrorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  async function handleDelete(id: string, nombreMateria: string) {
    // confirm nativo: suficiente para la Fase 0; se reemplazará por un
    // modal propio cuando exista el sistema de diseño.
    if (!window.confirm(`¿Eliminar la materia "${nombreMateria}"?`)) return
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
          <span className="muted">Hola, {user?.nombre}</span>
          <button className="ghost" onClick={logout}>
            Cerrar sesión
          </button>
        </div>
      </header>

      <main className="content">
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
            <Link to="/repaso" className="boton-link secundario">
              🔁 Repasar{stats && stats.repasosPendientes > 0 && ` (${stats.repasosPendientes})`}
            </Link>
            <Link to="/intercalar" className="boton-link secundario">
              🔀 Intercalar
            </Link>
            <Link to="/rondas" className="boton-link secundario">
              🎤 Rondas
            </Link>
            <Link to="/bancos" className="boton-link secundario">
              🏦 Bancos
            </Link>
            <Link to="/biblioteca" className="boton-link secundario">
              📚 Biblioteca
            </Link>
            <Link to="/videos" className="boton-link secundario">
              🎬 Videos
            </Link>
            <Link to="/importar" className="boton-link secundario">
              📥 Importar
            </Link>
            <Link to="/planificar" className="boton-link secundario">
              🌙 Planificar mañana
            </Link>
            <Link to="/metricas" className="boton-link secundario">
              📊 Métricas
            </Link>
            <Link to="/puente" className="boton-link secundario">
              🔗 Puente
            </Link>
            <Link to="/metodologia" className="boton-link secundario">
              🧭 Metodología
            </Link>
            <Link to="/ajustes" className="boton-link secundario">
              ⚙️ Ajustes
            </Link>
          </div>
          {/* Fase 11.5: el ritual escrito. Discreto a propósito — se busca una
              vez, cuando no recuerdas en qué orden va cada cosa. */}
          <p className="muted enlace-ritual">
            <Link to="/metodologia#flujos">¿Cómo se usa esto?</Link>
          </p>
        </section>

        {/* Plan de HOY (Fase 5.3): lo que planeaste anoche, como accesos
            directos. Retomar el hilo sin decidir "¿qué tocaba?" reduce la
            fricción de arranque (proceso, no producto). */}
        {planHoy && planHoy.items.length > 0 && (
          <section className="card plan-hoy-card">
            <h2>🌙 Tu plan para hoy</h2>
            <ul className="plan-hoy-lista">
              {planHoy.items.map((item) => (
                <li key={item.id}>
                  {item.topicId ? (
                    // Ítem anclado a un tema → acceso directo a ese tema en la
                    // Biblioteca vía query params (?subject=&topic=).
                    <Link to={`/biblioteca?subject=${item.subjectId}&topic=${item.topicId}`}>
                      📌 {item.texto}
                      <span className="muted"> · {item.subjectNombre} / {item.topicNombre}</span>
                    </Link>
                  ) : (
                    <span>📌 {item.texto}</span>
                  )}
                </li>
              ))}
            </ul>
          </section>
        )}

        {/* Fase 11.1: la señal de cierre de ciclo. Solo se pinta si hay algo
            que hacer — un panel de "todo al día" ocupa sitio y enseña a
            ignorar la zona donde luego sí aparecerá algo importante. */}
        {sinTarjetas && sinTarjetas.total > 0 && (
          <section className="card notas-sin-tarjeta-card">
            <h2>
              📝 Notas sin tarjeta{' '}
              <span className="chip">{sinTarjetas.total}</span>
            </h2>
            <ul className="plan-hoy-lista">
              {/* Hasta 3: el mismo tope que el planner. Una lista larga se
                  lee como una deuda y se deja de mirar. */}
              {sinTarjetas.notas.slice(0, 3).map((n) => (
                <li key={n.id}>
                  <Link to={`/biblioteca?subject=${n.subjectId}&topic=${n.temaId}`}>
                    📄 {n.titulo}
                    <span className="muted">
                      {' '}· {n.materiaNombre} / {n.temaNombre} · hace{' '}
                      {n.diasDesdeCreacion === 1 ? '1 día' : `${n.diasDesdeCreacion} días`}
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
              <WhyBox titulo="¿por qué no basta con haberla escrito?">
                Escribir la nota es <strong>elaboración</strong>: te obliga a poner el material
                en tus palabras, y por eso funciona. Pero lo que fija el recuerdo a largo plazo
                es <strong>recuperarlo</strong> después, cuando ya se estaba borrando — y para
                eso hace falta una pregunta que lo pida. Sin tarjeta, la nota es un archivo que
                puedes releer, no un recuerdo que puedas usar. Chunker no las genera por ti a
                propósito: decidir qué merece recuperarse es la mitad del estudio.
              </WhyBox>
            </p>
          </section>
        )}

        {/* Seguimiento y hábitos (PRD §5.7): la racha visible es la
            recompensa del hábito ("don't break the chain", técnica 10). */}
        {stats && (
          <section className="card stats-card">
            <div className="stats-fila">
              <div className="stat">
                <span className="stat-numero">🔥 {stats.rachaDias}</span>
                <span className="muted">{stats.rachaDias === 1 ? 'día de racha' : 'días de racha'}</span>
              </div>
              <div className="stat">
                <span className="stat-numero">🍅 {stats.pomodorosHoy}</span>
                <span className="muted">pomodoros hoy ({stats.pomodorosSemana} en 7 días)</span>
              </div>
              <div className="stat">
                <span className="stat-numero">🔁 {stats.repasosPendientes}</span>
                <span className="muted">repasos pendientes ({stats.repasosHechosHoy} hechos hoy)</span>
              </div>
              <div className="stat">
                <span className="stat-numero">✍️ {stats.totalNotas}</span>
                <span className="muted">notas · {stats.totalTarjetas} tarjetas</span>
              </div>
            </div>
            {stats.porMateria.length > 0 && (
              <p className="muted stats-materias">
                {stats.porMateria.map((m) => `${m.materia}: ${m.pomodoros} 🍅`).join(' · ')}
              </p>
            )}
          </section>
        )}

        <section className="card">
          <h2>{tipo === 'Trabajo' ? 'Nuevo proyecto' : 'Nueva materia'}</h2>
          <p className="muted">
            {tipo === 'Trabajo' ? (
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
              className={`modo-opcion ${tipo === 'Estudio' ? 'activo' : ''}`}
              aria-pressed={tipo === 'Estudio'}
              onClick={() => setTipo('Estudio')}
            >
              📚 Materia
              <span className="muted">Estudiar (notas y repaso)</span>
            </button>
            <button
              type="button"
              className={`modo-opcion ${tipo === 'Trabajo' ? 'activo' : ''}`}
              aria-pressed={tipo === 'Trabajo'}
              onClick={() => setTipo('Trabajo')}
            >
              💼 Proyecto
              <span className="muted">Trabajar (objetivo y bitácora)</span>
            </button>
          </div>

          <form className="row-form" onSubmit={handleCreate}>
            <input
              value={nombre}
              onChange={(e) => setNombre(e.target.value)}
              placeholder="Ej. React, Álgebra, Inglés…"
              required
              maxLength={100}
            />
            <input
              value={descripcion}
              onChange={(e) => setDescripcion(e.target.value)}
              placeholder="Descripción (opcional)"
              maxLength={500}
            />
            <input
              type="color"
              value={color}
              onChange={(e) => setColor(e.target.value)}
              title="Color de la materia"
            />
            <button type="submit" disabled={saving}>
              {saving ? 'Guardando…' : 'Agregar'}
            </button>
          </form>
          {formError && <p className="error">{formError}</p>}
        </section>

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

        <ListaSubjects
          titulo="📚 Mis materias"
          items={subjects.filter((s) => s.tipo !== 'Trabajo')}
          onDelete={handleDelete}
        />
        <ListaSubjects
          titulo="💼 Mis proyectos"
          items={subjects.filter((s) => s.tipo === 'Trabajo')}
          onDelete={handleDelete}
        />
      </main>
    </div>
  )
}
