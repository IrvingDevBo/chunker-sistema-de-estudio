import { useEffect, useState } from 'react'
import { ThemeToggle } from '../../../shared/theme/ThemeToggle'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../services/subjectsService'
import { statsService } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import type { Metrics } from '../../metrics/types'
import { videosService } from '../../videos/services/videosService'
import type { Video } from '../../videos/types'
import type { Subject } from '../types'
import { topicsService } from '../../topics/services/topicsService'
import { notesService } from '../../notes/services/notesService'
import { ImportIntoSubject } from '../components/ImportIntoSubject'
import { TopicClosureCount } from '../../notes/components/TopicClosureCount'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'

/**
 * Pantalla de detalle de una MATERIA (3.1–3.3) o de un PROYECTO (4.1–4.2), según su
 * tipo (navegacion-por-materia). Se llega desde el nombre de la tarjeta del tablero.
 * "Empezar" lleva la materia/proyecto elegido al setup con el parámetro `subject`.
 */
export function SubjectPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [materia, setMateria] = useState<Subject | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState<string | null>(null)

  // Tarea 3.3: estadísticas INFORMATIVAS de la materia (no de producto, LHTL ficha 14).
  // Pomodoros vienen de /stats (relación por nombre, igual que las tarjetas) y el
  // estimado vs. real de /metricas/{id}. Cada una tolera su fallo por separado.
  const [pomodoros, setPomodoros] = useState<number | null>(null)
  const [metricas, setMetricas] = useState<Metrics | null>(null)

  // Tarea 5.2 (ui-hub-repaso-y-mezclas, D6): videos de ESTA materia, ocultos
  // hasta que se pide (mismo patrón que "en esta materia" ya existente).
  const [mostrarVideos, setMostrarVideos] = useState(false)
  const [videos, setVideos] = useState<Video[] | null>(null)
  const [errorVideos, setErrorVideos] = useState<string | null>(null)

  const materiaId = materia?.id
  const materiaNombre = materia?.name
  useEffect(() => {
    if (!materiaId || !materiaNombre) return
    let vigente = true
    statsService
      .get()
      .then((s) => {
        if (vigente) setPomodoros(s.bySubject.find((x) => x.subject === materiaNombre)?.pomodoros ?? 0)
      })
      .catch(() => {
        if (vigente) setPomodoros(null)
      })
    metricsService
      .get(materiaId)
      .then((m) => {
        if (vigente) setMetricas(m)
      })
      .catch(() => {
        if (vigente) setMetricas(null)
      })
    return () => {
      vigente = false
    }
  }, [materiaId, materiaNombre])

  // Tarea 5.2: se carga SOLO al abrir la pestaña (no al montar la página),
  // igual criterio que el resto de "en esta materia": no es lo primero que
  // se ve al entrar a la materia.
  function verVideos() {
    setMostrarVideos(true)
    if (videos !== null || !materiaId) return
    setErrorVideos(null)
    videosService
      .getAll(materiaId)
      .then(setVideos)
      .catch((err) => setErrorVideos(getApiErrorMessage(err)))
  }

  // Conteo de cierre por tema ("N notas · M sin cerrar"). QUÉ: texto quieto sobre
  // cuántas notas faltan por cerrar con tarjetas. POR QUÉ: señala el siguiente paso
  // sin barra ni % (nada que "llenar"). Tolera fallos: sin conteo, la página sigue igual.
  const [temasCierre, setTemasCierre] = useState<{ id: string; name: string; notes: { cards: number }[] }[]>([])
  useEffect(() => {
    if (!materiaId) return
    let vigente = true
    topicsService
      .getBySubject(materiaId)
      .then((temas) =>
        Promise.all(
          temas.map((t) =>
            notesService
              .getByTopic(t.id)
              .catch(() => [])
              .then((notes) => ({ id: t.id, name: t.name, notes })),
          ),
        ),
      )
      .then((r) => {
        if (vigente) setTemasCierre(r)
      })
      .catch(() => {
        if (vigente) setTemasCierre([])
      })
    return () => {
      vigente = false
    }
  }, [materiaId])

  const resumenTiempo = (m: Metrics | null): string => {
    if (!m) return '—'
    if (m.totalEstimatedMin === 0) return `${m.totalActualMin} min de foco (sin estimar)`
    return `${m.totalActualMin} min de foco, de ${m.totalEstimatedMin} estimados`
  }

  // QUÉ: "Eliminar" vive aquí, no en la tarjeta del hub (grupo 2.3). POR QUÉ: es una
  // acción destructiva y poco frecuente; sacarla del hub lo deja calmo y evita
  // borrados por error. Se conserva el confirm nativo de antes.
  async function eliminar() {
    if (!materia) return
    const etiqueta = materia.type === 'Trabajo' ? 'el proyecto' : 'la materia'
    if (!window.confirm(`¿Eliminar ${etiqueta} "${materia.name}"?`)) return
    try {
      await subjectsService.remove(materia.id)
      navigate('/')
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  useEffect(() => {
    if (!id) return
    let vigente = true
    setCargando(true)
    setError(null)
    subjectsService
      .getById(id)
      .then((s) => {
        if (vigente) setMateria(s)
      })
      .catch((err) => {
        if (vigente) setError(getApiErrorMessage(err))
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [id])

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">
          ← Tablero
        </Link>
        <ThemeToggle />
      </header>

      <main className="content">
        {cargando && <p className="muted">Cargando…</p>}
        {error && <p className="error">{error}</p>}

        {/* Tarea 4.1 (navegacion-por-materia): pantalla de PROYECTO. Mismo modelo que una
            materia (Subject con type Trabajo); cambia el flujo: el bloque exige objetivo
            y tiempo estimado, como ya hace el setup de trabajo. */}
        {materia && materia.type === 'Trabajo' && (
          <section className="card">
            <h2>💼 {materia.name}</h2>
            {materia.description && <p className="muted">{materia.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${materia.id}`} className="boton-link">
                💼 Empezar bloque
              </Link>
            </div>
            <p className="muted">El bloque pide un objetivo y un tiempo estimado antes de empezar.</p>

            {/* Tarea 4.2: bitácora y pendientes viven en Biblioteca (la bitácora por
                proyecto y los pendientes por tarea), así que se agrupan en un acceso. */}
            <div className="materia-accesos">
              <p className="muted">
                <strong>En este proyecto</strong>
              </p>
              <div className="cta-botones">
                <Link to={`/biblioteca?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📋 Bitácora y pendientes
                </Link>
                <Link to={`/metricas?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📊 Métricas
                </Link>
              </div>
            </div>
            <div className="materia-accesos">
              <button type="button" className="ghost danger pequeno" onClick={eliminar}>
                Eliminar
              </button>
            </div>
          </section>
        )}

        {materia && materia.type !== 'Trabajo' && (
          <section className="card subject-tint" style={subjectColorStyle(materia.color)}>
            <h2>{materia.name}</h2>
            {materia.description && <p className="muted">{materia.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${materia.id}`} className="boton-link">
                🍅 Estudiar esta materia
              </Link>
            </div>

            {/* Tarea 3.3: informativo. Sin métricas de producto (ni "temas dominados"
                ni "% completado"): solo tiempo y bloques de foco reales. */}
            <div className="materia-estadisticas">
              <p className="muted">
                <strong>Estadísticas</strong> <span>(informativas)</span>
              </p>
              <p>🍅 {pomodoros === null ? '—' : pomodoros} pomodoros completados</p>
              <p>⏱ {resumenTiempo(metricas)}</p>
              {metricas && <p className="muted">{metricas.totalBlocks} bloques de foco</p>}
            </div>

            {/* Tarea 3.2 (navegacion-por-materia) + D6/D7 (ui-hub-repaso-y-mezclas):
                lo que vive dentro de la materia. Cada acceso abre en su contexto
                (?subject=). Repasar y Videos por materia YA tienen backend: quedan
                habilitados, acotados a esta sola materia. */}
            <div className="materia-accesos">
              <p className="muted">
                <strong>En esta materia</strong>
              </p>
              <div className="cta-botones">
                {/* D7: repaso filtrado a ESTA materia; es una elección del usuario,
                    no una obligación (misma mecánica que /repaso, D4). */}
                <Link
                  to={`/repaso?subjects=${materia.id}`}
                  className="boton-link secundario pequeno"
                >
                  🔁 Repasar esta materia
                </Link>
                <Link to={`/rondas?subject=${materia.id}`} className="boton-link secundario pequeno">
                  🎤 Rondas
                </Link>
                <Link to={`/bancos?subject=${materia.id}`} className="boton-link secundario pequeno">
                  🏦 Bancos
                </Link>
                <Link to={`/biblioteca?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📚 Biblioteca
                </Link>
                <Link to={`/metricas?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📊 Métricas
                </Link>
                {/* D6: la vista de videos se abre al pedirla, no de entrada. */}
                <button
                  type="button"
                  className="boton-link secundario pequeno"
                  onClick={verVideos}
                >
                  🎬 Videos
                </button>
              </div>
            </div>

            {temasCierre.some((t) => t.notes.length > 0) && (
              <div className="materia-accesos">
                <p className="muted">
                  <strong>Temas</strong>
                </p>
                <ul className="plan-hoy-lista">
                  {temasCierre.map((t) => (
                    <li key={t.id}>
                      {t.name} <TopicClosureCount notes={t.notes} />
                    </li>
                  ))}
                </ul>
              </div>
            )}

            {/* Grupo 11.2: importar notas/tarjetas a ESTA materia (ignora `materia:` del archivo). */}
            <ImportIntoSubject subjectId={materia.id} />

            {mostrarVideos && (
              <div className="materia-accesos materia-videos">
                <p className="muted">
                  <strong>🎬 Videos de esta materia</strong>
                </p>
                {errorVideos && <p className="error">{errorVideos}</p>}
                {videos === null && !errorVideos && <p className="muted">Cargando…</p>}
                {videos !== null && videos.length === 0 && (
                  <p className="muted">Todavía no hay videos asociados a esta materia.</p>
                )}
                {videos !== null && videos.length > 0 && (
                  <ul className="plan-hoy-lista">
                    {videos.map((v) => (
                      <li key={v.id}>
                        <a href={v.url} target="_blank" rel="noreferrer">
                          🎬 {v.title}
                        </a>
                        {v.platform && <span className="muted"> · {v.platform}</span>}
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            )}
            <div className="materia-accesos">
              <button type="button" className="ghost danger pequeno" onClick={eliminar}>
                Eliminar
              </button>
            </div>
          </section>
        )}
      </main>
    </div>
  )
}
