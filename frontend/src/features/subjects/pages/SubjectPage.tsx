import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import { subjectsService } from '../services/subjectsService'
import { statsService } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import type { Metrics } from '../../metrics/types'
import { videosService } from '../../videos/services/videosService'
import type { Video } from '../../videos/types'
import type { Subject, SubjectType } from '../types'
import { topicsService } from '../../topics/services/topicsService'
import { notesService } from '../../notes/services/notesService'
import { CourseUrlEditor } from '../components/CourseUrlEditor'
import { ImportIntoSubject } from '../components/ImportIntoSubject'
import { TopicClosureCount } from '../../notes/components/TopicClosureCount'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'
import { BanksIcon, DoneIcon, JournalIcon, LibraryIcon, MetricsIcon, PracticeIcon, ProjectIcon, ReviewIcon, StopwatchIcon, VideoIcon } from '../../../shared/icons'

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

  // --- change polish-header-and-vocabulary (D10): renombrar en línea y borrar un tema.
  const [renamingId, setRenamingId] = useState<string | null>(null)
  const [renameValue, setRenameValue] = useState('')
  const [topicError, setTopicError] = useState<string | null>(null)
  // Guarda QUÉ tema se va a borrar (no solo si el modal está abierto), para poder decir su conteo.
  const [topicToDelete, setTopicToDelete] = useState<(typeof topicsClosure)[number] | null>(null)

  function startRename(t: { id: string; name: string }) {
    setTopicError(null)
    setRenamingId(t.id)
    setRenameValue(t.name)
  }

  /**
   * QUÉ: guarda el nombre nuevo CONSERVANDO dificultad y estimación del tema.
   * POR QUÉ: el PUT /topics/{id} es de reemplazo total (trampa #13 de CONCEPTOS.md): enviar solo el nombre
   * borraría esos dos campos en silencio. La lista de esta página no los trae, así que se leen del tema
   * (getBySubject) justo antes de enviar.
   */
  async function saveRename(id: string) {
    const name = renameValue.trim()
    if (!name) {
      setTopicError('El tema necesita un nombre.')
      return
    }
    setTopicError(null)
    try {
      const current = (await topicsService.getBySubject(subjectId!)).find((t) => t.id === id)
      // QUÉ: si el tema ya no existe, NO se envía el PUT. POR QUÉ: con null/null el reemplazo total
      // (trampa #13) borraría dificultad y estimación de un tema que otro dispositivo pudo tocar.
      if (!current) {
        setTopicError('Ese tema ya no existe. Recarga la página.')
        return
      }
      await topicsService.update(id, name, current.difficulty ?? null, current.estimatedTimeMin ?? null)
      setTopicsClosure((prev) => prev.map((t) => (t.id === id ? { ...t, name } : t)))
      setRenamingId(null)
    } catch (err) {
      setTopicError(getApiErrorMessage(err))
    }
  }

  async function deleteTopic(id: string) {
    setTopicError(null)
    try {
      await topicsService.remove(id)
      setTopicsClosure((prev) => prev.filter((t) => t.id !== id))
    } catch (err) {
      setTopicError(getApiErrorMessage(err))
    }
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

  // QUÉ: cambia el tipo (Estudio ↔ Trabajo) de la materia; mudado desde la Biblioteca (UX-6).
  // POR QUÉ: es configuración de la materia, y su casa es la página de la materia. Reenvía
  // todos los campos (el PUT reemplaza la fila); solo cambia el tipo.
  async function changeType(newType: SubjectType) {
    if (!subject || subject.type === newType) return
    setError(null)
    try {
      const updated = await subjectsService.update(subject.id, {
        name: subject.name,
        description: subject.description,
        color: subject.color,
        type: newType,
      })
      setSubject(updated)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  const removeLabel = subject?.type === 'Trabajo' ? 'el proyecto' : 'la materia'

  // --- Pausa y regreso (B1, spec subject-pause) ---
  const [pausando, setPausando] = useState(false)
  const [pauseReason, setPauseReason] = useState('')
  const [pauseUntil, setPauseUntil] = useState('')

  async function pausar() {
    if (!subject) return
    setError(null)
    try {
      const actualizada = await subjectsService.pause(subject.id, {
        reason: pauseReason.trim() || null,
        until: pauseUntil ? new Date(pauseUntil).toISOString() : null,
      })
      setSubject(actualizada)
      setPausando(false)
      setPauseReason('')
      setPauseUntil('')
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function retomar() {
    if (!subject) return
    setError(null)
    try {
      setSubject(await subjectsService.resume(subject.id))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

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

      <main className="content width-wide">
        {loading && <p className="muted">Cargando…</p>}
        {error && <p className="error">{error}</p>}

        {/* Tarea 4.1 (navegacion-por-materia): pantalla de PROYECTO. Mismo modelo que una
            materia (Subject con type Trabajo); cambia el flujo: el bloque exige objetivo
            y tiempo estimado, como ya hace el setup de trabajo. */}
        {subject && subject.type === 'Trabajo' && (
          <section className="card">
            <h2><ProjectIcon className="icon" aria-hidden="true" /> {subject.name}</h2>
            {subject.description && <p className="muted">{subject.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${subject.id}`} className="boton-link">
                <ProjectIcon className="icon" aria-hidden="true" /> Empezar bloque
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
                  <JournalIcon className="icon" aria-hidden="true" /> Registro y pendientes
                </Link>
                <Link to={`/metricas?subject=${subject.id}`} className="boton-link secundario pequeno">
                  <MetricsIcon className="icon" aria-hidden="true" /> Métricas
                </Link>
              </div>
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

            {/* Pausa y regreso (B1, spec subject-pause): pausar/retomar desde la página de la materia. */}
            <div className="materia-pausa">
              {subject.pausedAt ? (
                <>
                  <p className="muted">
                    En pausa{subject.pauseReason ? <>: <strong>{subject.pauseReason}</strong></> : ''}
                  </p>
                  <button type="button" className="secundario pequeno" onClick={retomar}>Retomar</button>
                </>
              ) : pausando ? (
                <div className="pausar-form">
                  <p className="muted">¿Por qué la pausas? (opcional)</p>
                  <input
                    value={pauseReason}
                    onChange={(e) => setPauseReason(e.target.value)}
                    placeholder="Motivo (opcional)"
                    maxLength={500}
                  />
                  <label>
                    Hasta (opcional)
                    <input type="date" value={pauseUntil} onChange={(e) => setPauseUntil(e.target.value)} />
                  </label>
                  <div className="cta-botones">
                    <button type="button" onClick={pausar}>Pausar</button>
                    <button type="button" className="secundario" onClick={() => setPausando(false)}>Cancelar</button>
                  </div>
                </div>
              ) : (
                <button type="button" className="secundario pequeno" onClick={() => setPausando(true)}>Pausar materia</button>
              )}
            </div>

            {/* Tarea 3.3: informativo. Sin métricas de producto (ni "temas dominados"
                ni "% completado"): solo tiempo y bloques de foco reales. */}
            <div className="materia-estadisticas">
              <p className="muted">
                <strong>Estadísticas</strong> <span>(informativas)</span>
              </p>
              <p>🍅 {pomodoros === null ? '—' : pomodoros} pomodoros completados</p>
              <p><StopwatchIcon className="icon" aria-hidden="true" /> {timeSummary(metrics)}</p>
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
                  <ReviewIcon className="icon" aria-hidden="true" /> Repaso espaciado
                </Link>
                <Link to={`/practicar?subject=${subject.id}`} className="boton-link secundario pequeno">
                  <PracticeIcon className="icon" aria-hidden="true" /> Practicar
                </Link>
                <Link to={`/bancos?subject=${subject.id}`} className="boton-link secundario pequeno">
                  <BanksIcon className="icon" aria-hidden="true" /> Bancos
                </Link>
                <Link to={`/biblioteca?subject=${subject.id}`} className="boton-link secundario pequeno">
                  <LibraryIcon className="icon" aria-hidden="true" /> Biblioteca
                </Link>
                <Link to={`/metricas?subject=${subject.id}`} className="boton-link secundario pequeno">
                  <MetricsIcon className="icon" aria-hidden="true" /> Métricas
                </Link>
                {/* D6: la vista de videos se abre al pedirla, no de entrada. */}
                <button
                  type="button"
                  className="boton-link secundario pequeno"
                  onClick={openVideos}
                >
                  <VideoIcon className="icon" aria-hidden="true" /> Videos
                </button>
              </div>
            </div>

            {/* spec subject-study-ui: CADA tema ofrece ir a sus notas, tenga o no notas todavía. */}
            {topicsClosure.length > 0 && (
              <div className="materia-accesos">
                <p className="muted">
                  <strong>Temas</strong>
                </p>
                <ul className="temas-lista">
                  {topicsClosure.map((t) => (
                    <li key={t.id} className="tema-fila">
                      {/* UX-6 (subject-study-ui): el tema lleva a sus notas en la Biblioteca,
                          con materia y tema ya elegidos. POR QUÉ: era un callejón sin salida:
                          ver "3 notas" sin poder abrirlas desde aquí. */}
                      {renamingId === t.id ? (
                        <span className="tema-renombrar">
                          <input
                            aria-label="Nombre del tema"
                            value={renameValue}
                            onChange={(e) => setRenameValue(e.target.value)}
                            maxLength={100}
                            autoFocus
                            onKeyDown={(e) => {
                              if (e.key === 'Enter') saveRename(t.id)
                              if (e.key === 'Escape') {
                                // stopPropagation: que el Escape no cierre otros diálogos/atajos de la página.
                                e.stopPropagation()
                                setRenamingId(null)
                                setTopicError(null)
                              }
                            }}
                          />{' '}
                          <button type="button" className="pequeno" onClick={() => saveRename(t.id)}>Guardar</button>{' '}
                          <button type="button" className="secundario pequeno" onClick={() => { setRenamingId(null); setTopicError(null) }}>Cancelar</button>
                        </span>
                      ) : (
                        <Link to={`/biblioteca?subject=${subjectId}&topic=${t.id}`}>{t.name}</Link>
                      )}{' '}
                      <TopicClosureCount notes={t.notes} />
                      {/* 7.7: estado de aprobación del tema. El conteo "N en práctica" hace
                          visible que hay material sin aprobar; aprobar lo manda al repaso
                          espaciado. Si no hay ninguna en práctica, el tema ya está aprobado
                          y se ofrece devolverlo a la práctica. */}
                      {t.cardsInPractice > 0 ? (
                        <span className="tema-aprobacion">
                          <span className="chip">
                            {t.cardsInPractice} en práctica
                          </span>
                          <button className="secundario pequeno" onClick={() => aprobarTema(t.id)}>
                            <DoneIcon className="icon" aria-hidden="true" /> Aprobar tema
                          </button>
                        </span>
                      ) : (
                        <span className="tema-aprobacion">
                          <span className="chip">aprobado</span>
                          <button className="secundario pequeno" onClick={() => devolverTemaAPractica(t.id)}>
                            ↩ Devolver a la práctica
                          </button>
                        </span>
                      )}
                      {/* D18: "Estudiar" abre el setup con esta materia y este tema elegidos (no arranca el foco). */}
                      {renamingId !== t.id && (
                        <Link to={`/estudiar?subject=${subjectId}&topic=${t.id}`} className="boton-link secundario pequeno">Estudiar</Link>
                      )}{' '}
                      {/* D10: "Renombrar" es habitual; "Borrar" va aparte y con estilo de peligro. */}
                      {renamingId !== t.id && (
                        <button type="button" className="secundario pequeno" onClick={() => startRename(t)}>Renombrar</button>
                      )}{' '}
                      {/* F2: "Borrar" va apartado a la derecha de la fila (.tema-fila__peligro). */}
                      <span className="tema-fila__peligro">
                        <button type="button" className="ghost danger pequeno" onClick={() => setTopicToDelete(t)}>Borrar</button>
                      </span>
                    </li>
                  ))}
                </ul>
                {topicError && <p className="error" role="alert">{topicError}</p>}
              </div>
            )}

            {/* Grupo 11.2: importar notas/tarjetas a ESTA materia (ignora `materia:` del archivo). */}
            <ImportIntoSubject subjectId={subject.id} />

            {showVideos && (
              <div className="materia-accesos materia-videos">
                <p className="muted">
                  <strong><VideoIcon className="icon" aria-hidden="true" /> Videos de esta materia</strong>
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
                          <VideoIcon className="icon" aria-hidden="true" /> {v.title}
                        </a>
                        {v.platform && <span className="muted"> · {v.platform}</span>}
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            )}
          </section>
        )}

        {/* UX-6 (subject-study-ui): configuración de la materia (tipo y URL del curso) y,
            aparte y al final, la zona de eliminación. POR QUÉ: lo destructivo y poco
            frecuente no convive con estudiar/importar/aprobar (borrados por error). */}
        {subject && (
          <section className="card configuracion-materia">
            <p className="muted">
              <strong>Configuración</strong>
            </p>
            <div className="row-form" role="group" aria-label="Tipo">
              Tipo:{' '}
              {(['Estudio', 'Trabajo'] as SubjectType[]).map((t) => (
                <button
                  key={t}
                  type="button"
                  className={`pequeno ${subject.type === t ? '' : 'secundario'}`}
                  aria-pressed={subject.type === t}
                  onClick={() => changeType(t)}
                >
                  {t === 'Estudio' ? 'Materia' : 'Proyecto'}
                </button>
              ))}
            </div>
            <CourseUrlEditor key={subject.id} materia={subject} onCambio={setSubject} />
          </section>
        )}

        {subject && (
          <section className="card zona-peligro">
            <button type="button" className="ghost danger pequeno" onClick={() => setConfirmandoBorrado(true)}>
              Eliminar
            </button>
          </section>
        )}

        {topicToDelete && (
          <ConfirmDialog
            message={(() => {
              // QUÉ: el conteo sale de las notas del tema y de la suma de sus tarjetas. POR QUÉ: el borrado no se
              // deshace y arrastra pendientes y sesiones; decir qué se pierde evita confirmar por reflejo.
              const n = topicToDelete.notes.length
              const m = topicToDelete.notes.reduce((sum, x) => sum + x.cards, 0)
              return `¿Borrar el tema "${topicToDelete.name}"? Se borrarán ${n} ${n === 1 ? 'nota' : 'notas'} y ${m} ${m === 1 ? 'tarjeta' : 'tarjetas'}, junto con sus pendientes y sus sesiones de estudio. No se puede deshacer.`
            })()}
            destructive
            confirmLabel="Borrar tema"
            cancelLabel="Conservar tema"
            onConfirm={() => deleteTopic(topicToDelete.id)}
            onClose={() => setTopicToDelete(null)}
          />
        )}

        {confirmandoBorrado && subject && (
          <ConfirmDialog
            message={`¿Eliminar ${removeLabel} "${subject.name}"?`}
            destructive
            confirmLabel="Eliminar definitivamente"
            cancelLabel="Conservar"
            onConfirm={remove}
            onClose={() => setConfirmandoBorrado(false)}
          />
        )}
      </main>
    </div>
  )
}
