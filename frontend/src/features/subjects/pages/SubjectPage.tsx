import { useEffect, useState } from 'react'
import { ThemeToggle } from '../../../shared/theme/ThemeToggle'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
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
  const [subject, setSubject] = useState<Subject | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  // Tarea 3.3: estadísticas INFORMATIVAS de la materia (no de producto, LHTL ficha 14).
  // Pomodoros vienen de /stats (relación por nombre, igual que las tarjetas) y el
  // estimado vs. real de /metricas/{id}. Cada una tolera su fallo por separado.
  const [pomodoros, setPomodoros] = useState<number | null>(null)
  const [metrics, setMetrics] = useState<Metrics | null>(null)

  // Tarea 5.2 (ui-hub-repaso-y-mezclas, D6): videos de ESTA materia, ocultos
  // hasta que se pide (mismo patrón que "en esta materia" ya existente).
  const [showVideos, setShowVideos] = useState(false)
  const [videos, setVideos] = useState<Video[] | null>(null)
  const [videosError, setVideosError] = useState<string | null>(null)

  // Confirmación in-app de "Eliminar" (reemplaza window.confirm).
  const [confirmandoBorrado, setConfirmandoBorrado] = useState(false)

  const subjectId = subject?.id
  const subjectName = subject?.name
  useEffect(() => {
    if (!subjectId || !subjectName) return
    let active = true
    statsService
      .get()
      .then((s) => {
        if (active) setPomodoros(s.bySubject.find((x) => x.subject === subjectName)?.pomodoros ?? 0)
      })
      .catch(() => {
        if (active) setPomodoros(null)
      })
    metricsService
      .get(subjectId)
      .then((m) => {
        if (active) setMetrics(m)
      })
      .catch(() => {
        if (active) setMetrics(null)
      })
    return () => {
      active = false
    }
  }, [subjectId, subjectName])

  // Tarea 5.2: se carga SOLO al abrir la pestaña (no al montar la página),
  // igual criterio que el resto de "en esta materia": no es lo primero que
  // se ve al entrar a la materia.
  function openVideos() {
    setShowVideos(true)
    if (videos !== null || !subjectId) return
    setVideosError(null)
    videosService
      .getAll(subjectId)
      .then(setVideos)
      .catch((err) => setVideosError(getApiErrorMessage(err)))
  }

  // Conteo de cierre por tema ("N notas · M sin cerrar"). QUÉ: texto quieto sobre
  // cuántas notas faltan por cerrar con tarjetas. POR QUÉ: señala el siguiente paso
  // sin barra ni % (nada que "llenar"). Tolera fallos: sin conteo, la página sigue igual.
  const [topicsClosure, setTopicsClosure] = useState<{ id: string; name: string; cardsInPractice: number; notes: { cards: number }[] }[]>([])
  // Recarga aparte (incrementable) para refrescar tras aprobar / devolver a la práctica.
  const [recargaTemas, setRecargaTemas] = useState(0)
  useEffect(() => {
    if (!subjectId) return
    let active = true
    topicsService
      .getBySubject(subjectId)
      .then((temas) =>
        Promise.all(
          temas.map((t) =>
            notesService
              .getByTopic(t.id)
              .catch(() => [])
              .then((notes) => ({ id: t.id, name: t.name, cardsInPractice: t.cardsInPractice, notes })),
          ),
        ),
      )
      .then((r) => {
        if (active) setTopicsClosure(r)
      })
      .catch(() => {
        if (active) setTopicsClosure([])
      })
    return () => {
      active = false
    }
  }, [subjectId, recargaTemas])

  // 7.7: aprobar un tema o devolverlo a la práctica desde su vista. Tras la acción
  // se recargan los temas para que el conteo "N en práctica" refleje el cambio.
  async function aprobarTema(id: string) {
    await topicsService.approve(id)
    setRecargaTemas((n) => n + 1)
  }
  async function devolverTemaAPractica(id: string) {
    await topicsService.returnToPractice(id)
    setRecargaTemas((n) => n + 1)
  }

  const timeSummary = (m: Metrics | null): string => {
    if (!m) return '—'
    if (m.totalEstimatedMin === 0) return `${m.totalActualMin} min de foco (sin estimar)`
    return `${m.totalActualMin} min de foco, de ${m.totalEstimatedMin} estimados`
  }

  // QUÉ: "Eliminar" vive aquí, no en la tarjeta del hub (grupo 2.3). POR QUÉ: es una
  // acción destructiva y poco frecuente; sacarla del hub lo deja calmo y evita
  // borrados por error. Ahora confirma con el modal in-app (ConfirmDialog), no con
  // el window.confirm nativo.
  async function remove() {
    if (!subject) return
    try {
      await subjectsService.remove(subject.id)
      navigate('/')
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  const removeLabel = subject?.type === 'Trabajo' ? 'el proyecto' : 'la materia'

  useEffect(() => {
    if (!id) return
    let active = true
    setLoading(true)
    setError(null)
    subjectsService
      .getById(id)
      .then((s) => {
        if (active) setSubject(s)
      })
      .catch((err) => {
        if (active) setError(getApiErrorMessage(err))
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => {
      active = false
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
        {loading && <p className="muted">Cargando…</p>}
        {error && <p className="error">{error}</p>}

        {/* Tarea 4.1 (navegacion-por-materia): pantalla de PROYECTO. Mismo modelo que una
            materia (Subject con type Trabajo); cambia el flujo: el bloque exige objetivo
            y tiempo estimado, como ya hace el setup de trabajo. */}
        {subject && subject.type === 'Trabajo' && (
          <section className="card">
            <h2>💼 {subject.name}</h2>
            {subject.description && <p className="muted">{subject.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${subject.id}`} className="boton-link">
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
                <Link to={`/biblioteca?subject=${subject.id}`} className="boton-link secundario pequeno">
                  📋 Bitácora y pendientes
                </Link>
                <Link to={`/metricas?subject=${subject.id}`} className="boton-link secundario pequeno">
                  📊 Métricas
                </Link>
              </div>
            </div>
            <div className="materia-accesos">
              <button type="button" className="ghost danger pequeno" onClick={() => setConfirmandoBorrado(true)}>
                Eliminar
              </button>
            </div>
          </section>
        )}

        {subject && subject.type !== 'Trabajo' && (
          <section className="card subject-tint" style={subjectColorStyle(subject.color)}>
            <h2>{subject.name}</h2>
            {subject.description && <p className="muted">{subject.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${subject.id}`} className="boton-link">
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
              <p>⏱ {timeSummary(metrics)}</p>
              {metrics && <p className="muted">{metrics.totalBlocks} bloques de foco</p>}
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
                    no una obligación (misma mecánica que /repaso-espaciado, D4). */}
                <Link
                  to={`/repaso-espaciado?subjects=${subject.id}`}
                  className="boton-link secundario pequeno"
                >
                  🔁 Repaso espaciado
                </Link>
                <Link to={`/practicar?subject=${subject.id}`} className="boton-link secundario pequeno">
                  🎭 Practicar
                </Link>
                <Link to={`/bancos?subject=${subject.id}`} className="boton-link secundario pequeno">
                  🏦 Bancos
                </Link>
                <Link to={`/biblioteca?subject=${subject.id}`} className="boton-link secundario pequeno">
                  📚 Biblioteca
                </Link>
                <Link to={`/metricas?subject=${subject.id}`} className="boton-link secundario pequeno">
                  📊 Métricas
                </Link>
                {/* D6: la vista de videos se abre al pedirla, no de entrada. */}
                <button
                  type="button"
                  className="boton-link secundario pequeno"
                  onClick={openVideos}
                >
                  🎬 Videos
                </button>
              </div>
            </div>

            {topicsClosure.some((t) => t.notes.length > 0) && (
              <div className="materia-accesos">
                <p className="muted">
                  <strong>Temas</strong>
                </p>
                <ul className="plan-hoy-lista">
                  {topicsClosure.map((t) => (
                    <li key={t.id}>
                      {t.name} <TopicClosureCount notes={t.notes} />
                      {/* 7.7: estado de aprobación del tema. El conteo "N en práctica" hace
                          visible que hay material sin aprobar; aprobar lo manda al repaso
                          espaciado. Si no hay ninguna en práctica, el tema ya está aprobado
                          y se ofrece devolverlo a la práctica. */}
                      {t.cardsInPractice > 0 ? (
                        <span className="tema-aprobacion">
                          <span className="chip">
                            {t.cardsInPractice} en práctica
                          </span>
                          <button className="ghost pequeno" onClick={() => aprobarTema(t.id)}>
                            ✅ Aprobar tema
                          </button>
                        </span>
                      ) : (
                        <span className="tema-aprobacion">
                          <span className="chip">aprobado</span>
                          <button className="ghost pequeno" onClick={() => devolverTemaAPractica(t.id)}>
                            ↩ Devolver a la práctica
                          </button>
                        </span>
                      )}
                    </li>
                  ))}
                </ul>
              </div>
            )}

            {/* Grupo 11.2: importar notas/tarjetas a ESTA materia (ignora `materia:` del archivo). */}
            <ImportIntoSubject subjectId={subject.id} />

            {showVideos && (
              <div className="materia-accesos materia-videos">
                <p className="muted">
                  <strong>🎬 Videos de esta materia</strong>
                </p>
                {videosError && <p className="error">{videosError}</p>}
                {videos === null && !videosError && <p className="muted">Cargando…</p>}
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
              <button type="button" className="ghost danger pequeno" onClick={() => setConfirmandoBorrado(true)}>
                Eliminar
              </button>
            </div>
          </section>
        )}

        {confirmandoBorrado && subject && (
          <ConfirmDialog
            message={`¿Eliminar ${removeLabel} "${subject.name}"?`}
            destructive
            onConfirm={remove}
            onClose={() => setConfirmandoBorrado(false)}
          />
        )}
      </main>
    </div>
  )
}
