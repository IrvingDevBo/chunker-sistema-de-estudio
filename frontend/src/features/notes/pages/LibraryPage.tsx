import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { safeReturnPath } from '../../../shared/navigation/safeReturnPath'
import { studyService } from '../../study/services/studyService'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { formatDate } from '../../../shared/dates/dates'
import { ActionItemTask } from '../../actionItems/components/ActionItemTask'
import { subjectsService } from '../../subjects/services/subjectsService'
import { vocabulario, type Subject } from '../../subjects/types'
import { topicsService } from '../../topics/services/topicsService'
import type { Topic } from '../../topics/types'
import { NoteDetail } from '../components/NoteDetail'
import { NewNoteForm } from '../components/NewNoteForm'
import { TextWithCode } from '../../../shared/components/TextWithCode'
import { journalService, type JournalEntry } from '../../pomodoro/services/journalService'
import { notesService } from '../services/notesService'
import type { Note } from '../types'
import { CopyIcon, DoneIcon, ExportIcon, FocusIcon, JournalIcon, LibraryIcon, LinkIcon, MetricsIcon, NotAchievedIcon, ProjectIcon, SubjectIcon } from '../../../shared/icons'

/**
 * Biblioteca (PRD §5.1): navegar la jerarquía del chunking
 * Materia → Tema → Notas, y trabajar cada chunk: tags, enlaces, edición y
 * exportación a Obsidian. Es la vista "second brain" del sistema — las notas
 * nacen en el ciclo Pomodoro, pero aquí se conectan y se exportan.
 */
export function LibraryPage() {
  // Preselección por query params (?subject=&topic=): así un ítem del plan
  // nocturno o cualquier acceso directo puede aterrizar en un tema concreto.
  const [searchParams] = useSearchParams()

  const [subjects, setSubjects] = useState<Subject[]>([])
  const [topics, setTopics] = useState<Topic[]>([])
  const [notas, setNotas] = useState<Note[]>([])
  const [subjectId, setSubjectId] = useState(searchParams.get('subject') ?? '')
  const [topicId, setTopicId] = useState('')
  const [abierta, setAbierta] = useState<string | null>(null) // nota expandida
  const [error, setError] = useState<string | null>(null)
  const [copiadoTodo, setCopiadoTodo] = useState(false)
  // Fase 12.2/12.3: exportación y bitácora, ambas a nivel MATERIA.
  const [copiadoMateria, setCopiadoMateria] = useState(false)
  const [copiadaBitacora, setCopiadaBitacora] = useState(false)
  // A2b: aviso de "Recolectar recursos" (cuántos se copiaron, o que no hay ninguno).
  const [avisoRecursos, setAvisoRecursos] = useState<string | null>(null)
  const [journal, setJournal] = useState<JournalEntry[]>([])

  // El tema del query param se aplica DESPUÉS de que carguen los temas de la
  // materia (el efecto de [subjectId] limpia topicId, así que se re-fija aquí).
  const topicParam = searchParams.get('topic')
  // Fase 11.3: enlace PROFUNDO hasta una tarjeta concreta. Se extiende la
  // convención existente (?subject=&topic=) en vez de inventar otra ruta.
  // Tolerante a propósito: si el id no existe o no pertenece a esta jerarquía,
  // la página carga hasta donde pueda resolver, sin error ni pantalla en blanco.
  const noteParam = searchParams.get('note')
  const cardParam = searchParams.get('card')
  // D10: de dónde vienes (solo rutas internas; cualquier otra cosa lleva al tablero).
  const returnTo = searchParams.get('returnTo')
  // D10 (C6): se llegó desde el panel de reportadas; el editor ofrece "Guardar y siguiente".
  const reportadas = searchParams.get('reported') === '1'
  const navigate = useNavigate()

  /** Tras guardar una reportada: ir a la primera que quede (distinta de la recién guardada) o volver al panel. */
  async function irALaSiguienteReportada(cardId: string) {
    const destino = safeReturnPath(returnTo)
    try {
      const lista = await studyService.getTarjetasReportadas()
      const siguiente = lista.find((t) => t.cardId !== cardId)
      if (siguiente) {
        navigate(
          `/biblioteca?subject=${siguiente.subjectId}&topic=${siguiente.topicId}&note=${siguiente.noteId}` +
            `&card=${siguiente.cardId}&returnTo=${encodeURIComponent(destino)}&reported=1`,
        )
        return
      }
    } catch {
      // Si no se puede consultar la lista, se vuelve al panel: lo guardado ya está a salvo.
    }
    navigate(destino)
  }

  // Alcance (materia|tema) que se ve ahora. Lo compara updateNote al volver su recarga. Se
  // actualiza en un efecto (y no en el render) para no escribir refs durante el render.
  const alcanceVigente = useRef('')
  useEffect(() => {
    alcanceVigente.current = `${subjectId}|${topicId}`
  })

  useEffect(() => {
    subjectsService
      .getAll()
      .then(setSubjects)
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [])

  // Fase 12.3: la bitácora es de la MATERIA, así que se recarga con ella y no
  // con el tema. El filtro por SubjectId es lo que impide que la bitácora de
  // Estudio y la de Trabajo se mezclen: son materias distintas.
  useEffect(() => {
    setJournal([])
    if (!subjectId) return
    journalService.getBySubject(subjectId).then(setJournal).catch(() => setJournal([]))
  }, [subjectId])

  // G6 (design D13): "vigente" descarta la respuesta de temas si cambió la materia mientras volaba.
  useEffect(() => {
    setTopics([])
    setTopicId('')
    if (!subjectId) return
    let vigente = true
    topicsService
      .getBySubject(subjectId)
      .then((temas) => {
        if (!vigente) return
        setTopics(temas)
        // Si venimos con ?topic= y pertenece a esta materia, preseleccionarlo.
        if (topicParam && temas.some((t) => t.id === topicParam)) {
          setTopicId(topicParam)
        }
      })
      .catch((err) => {
        if (vigente) setError(getApiErrorMessage(err))
      })
    return () => {
      vigente = false
    }
  }, [subjectId, topicParam])

  // QUÉ: con tema elegido carga las notas de ese tema; sin tema, las de TODA la materia (cada una trae su
  // topicName). POR QUÉ: "contenido primero" (note-library) no debe exigir elegir tema para ver notas.
  // "vigente" descarta respuestas viejas si cambian materia/tema mientras la petición vuela.
  useEffect(() => {
    setNotas([])
    setAbierta(null)
    if (!subjectId) return
    let vigente = true
    const carga = topicId ? notesService.getByTopic(topicId) : notesService.getBySubject(subjectId)
    carga
      .then((lista) => {
        if (!vigente) return
        setNotas(lista)
        // Si venimos con ?note= y esa nota está en la lista, se despliega
        // sola: es el paso que evita tener que buscarla a mano.
        if (noteParam && lista.some((n) => n.id === noteParam)) setAbierta(noteParam)
      })
      .catch((err) => {
        if (vigente) setError(getApiErrorMessage(err))
      })
    return () => {
      vigente = false
    }
  }, [subjectId, topicId, noteParam])

  /** Reemplaza una nota en la lista tras un cambio (tags, enlaces, edición). */
  function updateNote(updated: Note) {
    // El PUT no trae topicName: se conserva el que ya tenía la nota en la lista.
    setNotas((prev) =>
      prev.map((n) => (n.id === updated.id ? { ...updated, topicName: updated.topicName ?? n.topicName } : n)),
    )
    // Puente al vault: el PUT de la nota no trae vaultStatus (solo la lista lo calcula), así que tras
    // un cambio se relee la lista (del MISMO alcance: tema o materia) para que el estado no quede desfasado.
    // G6 (design D13): si cambió la materia o el tema mientras volaba, la respuesta vieja se descarta.
    const alcance = `${subjectId}|${topicId}`
    const recarga = topicId ? notesService.getByTopic(topicId) : notesService.getBySubject(subjectId)
    recarga
      .then((lista) => {
        if (alcanceVigente.current === alcance) setNotas(lista)
      })
      .catch(() => {})
  }

  const currentTopic = topics.find((t) => t.id === topicId) ?? null
  // Fase 8.1: la materia decide el vocabulario (Materia/Tema vs. Proyecto/Tarea).
  const currentSubject = subjects.find((s) => s.id === subjectId) ?? null
  const voc = vocabulario(currentSubject?.type ?? 'Estudio')

  /**
   * Marca la DIFICULTAD del tema seleccionado (1–5). Alimenta el "hard-start"
   * de la Fase 5.4: los temas con dificultad aparecen en "Empezar por lo
   * difícil" al iniciar un pomodoro.
   */
  async function changeDifficulty(valor: string) {
    if (!currentTopic) return
    const difficulty = valor === '' ? null : Number(valor)
    setError(null)
    try {
      // OJO: el PUT reemplaza el tema entero: hay que reenviar la ESTIMACIÓN
      // actual o cambiar la dificultad la borraría en silencio (misma trampa
      // del bug #12 con Card.Metafora en la reimportación).
      const updatedTopic = await topicsService.update(
        currentTopic.id, currentTopic.name, difficulty, currentTopic.estimatedTimeMin,
      )
      setTopics((prev) => prev.map((t) => (t.id === updatedTopic.id ? updatedTopic : t)))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /**
   * Fase 8.4: fija la ESTIMACIÓN del tema/tarea (minutos). Es la hipótesis
   * contra la que /metricas contrasta el tiempo de foco real. Igual que arriba,
   * se reenvía la dificultad actual para no borrarla.
   */
  async function cambiarEstimacion(valor: string) {
    if (!currentTopic) return
    const estimado = valor === '' ? null : Number(valor)
    setError(null)
    try {
      const updatedTopic = await topicsService.update(
        currentTopic.id, currentTopic.name, currentTopic.difficulty, estimado,
      )
      setTopics((prev) => prev.map((t) => (t.id === updatedTopic.id ? updatedTopic : t)))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function copiarTodas() {
    setError(null)
    try {
      const archivos = await notesService.getTopicMarkdown(topicId)
      if (archivos.length === 0) return
      // Un .md por nota (decisión §12.4): al copiar en bloque se separan con
      // una línea divisoria clara para trocearlos al pegar en Obsidian.
      const todo = archivos
        .map((a) => `<!-- ==== archivo: ${a.fileName} ==== -->\n\n${a.markdown}`)
        .join('\n\n')
      if (await copiarAlPortapapeles(todo)) {
        setCopiadoTodo(true)
        setTimeout(() => setCopiadoTodo(false), 2000)
      } else {
        setError('No se pudo copiar al portapapeles.')
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /**
   * Fase 12.2: todas las notas de la materia, de todos sus temas. Reutiliza el
   * MISMO separador que "copiar las N notas" — el formato del separador vive en
   * un solo sitio del cliente, y el del .md en un solo sitio del backend.
   */
  async function copiarMateriaCompleta() {
    setError(null)
    try {
      const archivos = await notesService.getSubjectMarkdown(subjectId)
      if (archivos.length === 0) return
      const todo = archivos
        .map((a) => `<!-- ==== archivo: ${a.fileName} ==== -->\n\n${a.markdown}`)
        .join('\n\n')
      if (await copiarAlPortapapeles(todo)) {
        setCopiadoMateria(true)
        setTimeout(() => setCopiadoMateria(false), 2000)
      } else {
        setError('No se pudo copiar al portapapeles.')
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /**
   * A2b (spec note-resource): junta los Recursos del tema o de la materia y los copia. Sin Recursos
   * avisa y NO toca el portapapeles. La cantidad sale del backend, así el aviso dice cuántos entraron.
   */
  async function recolectarRecursos(alcance: 'tema' | 'materia') {
    setError(null)
    setAvisoRecursos(null)
    try {
      const { markdown, cantidad } = alcance === 'tema'
        ? await notesService.getResourcesByTopic(topicId)
        : await notesService.getResourcesBySubject(subjectId)
      if (cantidad === 0) {
        setAvisoRecursos('No hay recursos para copiar: ninguna nota tiene Recurso todavía.')
        return
      }
      if (await copiarAlPortapapeles(markdown)) {
        setAvisoRecursos(cantidad === 1 ? 'Se copió 1 recurso.' : `Se copiaron ${cantidad} recursos.`)
      } else {
        setError('No se pudo copiar al portapapeles.')
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /** Fase 12.3: la bitácora sí viaja como UN documento (se lee como un diario). */
  async function copiarBitacora() {
    setError(null)
    try {
      const md = await journalService.getMarkdown(subjectId)
      if (await copiarAlPortapapeles(md.markdown)) {
        setCopiadaBitacora(true)
        setTimeout(() => setCopiadaBitacora(false), 2000)
      } else {
        setError('No se pudo copiar al portapapeles.')
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  return (
    <div className="page">

      <main className="content width-wide">
        <section className="card">
          {returnTo !== null && (
            <p>
              <Link to={safeReturnPath(returnTo)} className="boton-link secundario pequeno">← Volver</Link>
            </p>
          )}
          <h2><LibraryIcon className="icon" aria-hidden="true" /> Biblioteca de chunks</h2>
          <p className="muted">
            Navega {voc.subject} → {voc.topic} → Notas. Conecta las piezas y expórtalas a Obsidian.
          </p>

          <div className="filtros-biblioteca">
            <select value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
              <option value="">— materia o proyecto —</option>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.type === 'Trabajo' ? '💼 ' : '📚 '}{s.name}
                </option>
              ))}
            </select>

            <select value={topicId} onChange={(e) => setTopicId(e.target.value)} disabled={!subjectId}>
              <option value="">— {voc.topic.toLowerCase()} —</option>
              {topics.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name}
                  {t.difficulty ? ` ${'★'.repeat(t.difficulty)}` : ''}
                </option>
              ))}
            </select>
          </div>

          {/* Estado vacío útil (note-library, 5.4): sin materia elegida, un punto de partida con contenido
              (las materias disponibles) en vez de dos selectores vacíos. */}
          {!subjectId && subjects.length > 0 && (
            <div className="estado-vacio-biblioteca">
              <p className="muted">Elige una materia para ver sus notas:</p>
              <ul>
                {subjects.map((s) => (
                  <li key={s.id}>
                    <Link to={`/biblioteca?subject=${s.id}`} onClick={() => setSubjectId(s.id)}>
                      {s.type === 'Trabajo' ? <ProjectIcon className="icon" aria-hidden="true" /> : <SubjectIcon className="icon" aria-hidden="true" />} {s.name}
                    </Link>
                  </li>
                ))}
              </ul>
            </div>
          )}

          {error && <p className="error">{error}</p>}
        </section>

        {/* A2f (spec connection-questions): al abrir el tema de conexiones, explicar qué es. */}
        {topics.find((t) => t.id === topicId)?.isConnections && (
          <section className="card intro-conexiones" aria-label="Qué es este tema">
            <p className="muted">
              <strong>Conexiones y escenarios</strong> reúne preguntas que conectan temas entre sí o los
              llevan a escenarios reales. Las creas con la IA desde "Crear preguntas de conexión con IA"
              al armar una práctica.
            </p>
          </section>
        )}

        {topicId && notas.length === 0 && !error && (
          <p className="muted centrado-texto">
            Este tema aún no tiene notas. Se crean estudiando: <Link to="/estudiar">🍅 empieza un pomodoro</Link>.
          </p>
        )}

        {/* CONTENIDO PRIMERO (note-library, 5.3): la lista de notas va antes que cualquier control de
            configuración. Sin tema elegido muestra las de TODA la materia, cada una con su tema. */}
        <ul className="lista-notas">
          {notas.map((n) => (
            <li key={n.id} className="card nota-item">
              {/* Accordion: solo una nota expandida a la vez (menos ruido). */}
              <button
                type="button"
                className="nota-cabecera"
                onClick={() => setAbierta(abierta === n.id ? null : n.id)}
              >
                <strong>{n.title}</strong>
                <span className="muted">
                  {!topicId && n.topicName && `${n.topicName} · `}
                  {n.tags.map((t) => `#${t}`).join(' ')}
                  {n.links.length > 0 && <> · <LinkIcon className="icon" aria-hidden="true" />{n.links.length}</>}
                  {' · '}
                  {formatDate(n.createdAt)}
                </span>
              </button>

              {abierta === n.id && (
                <NoteDetail
                  nota={n}
                  topics={topics}
                  onCambio={updateNote}
                  onBorrada={(id) => setNotas((prev) => prev.filter((x) => x.id !== id))}
                  cardDestacada={n.id === noteParam ? cardParam : null}
                  alGuardarYSiguiente={reportadas ? irALaSiguienteReportada : undefined}
                  // Respuestas ocultas por defecto SOLO aquí (note-library): evita la relectura pasiva.
                  hideAnswersByDefault
                />
              )}
            </li>
          ))}
        </ul>

        {/* Controles de la materia y del tema: van DESPUÉS de las notas. */}
        {currentSubject && (
          <section className="card">
            <div className="filtros-biblioteca">
              {/* Dificultad del tema (Fase 5.4b): lo que habilita el hard-start.
                  Sin este control el campo existía en BD/API pero nada lo escribía. */}
              {currentTopic && (
                <select
                  value={currentTopic.difficulty ?? ''}
                  onChange={(e) => changeDifficulty(e.target.value)}
                  title="Dificultad del tema (habilita Empezar por lo difícil)"
                >
                  <option value="">⛰️ dificultad: sin marcar</option>
                  {[1, 2, 3, 4, 5].map((n) => (
                    <option key={n} value={n}>
                      ⛰️ dificultad {'★'.repeat(n)} ({n})
                    </option>
                  ))}
                </select>
              )}

              {/* Fase 8.4: estimación del tema/tarea — la hipótesis que /metricas contrasta con el tiempo de
                  foco real. Etiqueta VISIBLE (note-library): el placeholder desaparece cuando hay valor. */}
              {currentTopic && (
                <label className="etiqueta-estimacion">
                  Estimación del tema (minutos)
                  <input
                    type="number"
                    min={1}
                    max={6000}
                    className="input-estimacion"
                    value={currentTopic.estimatedTimeMin ?? ''}
                    onChange={(e) => cambiarEstimacion(e.target.value)}
                    title="Cuántos minutos crees que tomará (alimenta Métricas)"
                  />
                </label>
              )}

              {topicId && notas.length > 0 && (
                // Singular con 1 nota (note-library, concordancia de número): "Copiar las 1 notas" suena roto.
                <button type="button" className="secundario" onClick={copiarTodas}>
                  {copiadoTodo ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiado!</> : <><CopyIcon className="icon" aria-hidden="true" /> {notas.length === 1 ? 'Copiar la nota' : `Copiar las ${notas.length} notas`}</>}
                </button>
              )}

              {/* A2b: los recursos de las notas del tema. Nombre distinto al de la materia para que
                  se distingan en pantalla y en los lectores de pantalla. */}
              {topicId && (
                <button type="button" className="secundario" onClick={() => recolectarRecursos('tema')}>
                  <CopyIcon className="icon" aria-hidden="true" /> Recolectar recursos del tema
                </button>
              )}

              {/* Fase 12.2: no depende del tema — exporta la materia entera. */}
              <button type="button" className="secundario" onClick={copiarMateriaCompleta}>
                {copiadoMateria ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiado!</> : <><ExportIcon className="icon" aria-hidden="true" /> Exportar todas las notas</>}
              </button>

              {/* A2b: los recursos de todas las notas de la materia (todos sus temas). */}
              <button type="button" className="secundario" onClick={() => recolectarRecursos('materia')}>
                <CopyIcon className="icon" aria-hidden="true" /> Recolectar recursos de la materia
              </button>
              {avisoRecursos && <p className="muted" role="status">{avisoRecursos}</p>}
            </div>

            {/* El tipo materia/proyecto y la URL del curso ya no se editan aquí (note-library): se mudan a la
                página de la materia (grupo 6). */}
            <p className="muted tipo-materia">
              <Link to={`/metricas?subject=${currentSubject.id}`}><MetricsIcon className="icon" aria-hidden="true" /> ver métricas</Link>
            </p>

            {/* Fase 8.3: pendientes del tema/tarea. Disponibles en AMBOS tipos —
                un cabo suelto de estudio ("revisar el capítulo 4") es tan real
                como uno de trabajo. */}
            {currentTopic && (
              <ActionItemTask topicId={currentTopic.id} subject={currentSubject.type === 'Trabajo' ? 'esta tarea' : 'este tema'} />
            )}
          </section>
        )}

        {/* 9.3: nota nueva directo en el tema (sin pomodoro); queda abierta, lista
            para crearle sus tarjetas. */}
        {topicId && (
          <NewNoteForm
            topicId={topicId}
            onCreada={(n) => {
              setNotas((prev) => [n, ...prev])
              setAbierta(n.id)
            }}
          />
        )}

        {/* Fase 12.3: la bitácora de ESTA materia. Existe para que lo escrito en
            12.1 no quede invisible — un campo que se escribe y nada muestra es
            una feature fantasma (bug #11). Sirve igual a Estudio y a Trabajo. */}
        {journal.length > 0 && (
          <section className="card bitacora-card">
            <div className="bitacora-cabecera">
              <h2><JournalIcon className="icon" aria-hidden="true" /> Registro de sesiones <span className="chip">{journal.length}</span></h2>
              <button type="button" className="secundario pequeno" onClick={copiarBitacora}>
                {copiadaBitacora ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiada!</> : <><CopyIcon className="icon" aria-hidden="true" /> Exportar registro</>}
              </button>
            </div>
            <p className="muted">
              Lo que registraste al cerrar un bloque sin convertirlo en notas
              {currentSubject?.type === 'Trabajo' ? ' de trabajo' : ' de estudio'}.
            </p>
            <ul className="lista-bitacora">
              {journal.map((b) => (
                <li key={b.sessionId}>
                  <div className="bitacora-meta">
                    <strong>{formatDate(b.date)}</strong>
                    {b.status === 'Incompleto' && <> <span className="chip">interrumpido</span></>}
                    <span className="muted">
                      {' '}· {b.topicName} · {b.focusMinutes} min de foco
                      {b.achieved !== null && (b.achieved ? <> · <FocusIcon className="icon" aria-hidden="true" /> logrado</> : <> · <NotAchievedIcon className="icon" aria-hidden="true" /> sin lograr</>)}
                    </span>
                  </div>
                  {b.goal && <p className="muted"><FocusIcon className="icon" aria-hidden="true" /> {b.goal}</p>}
                  <TextWithCode texto={b.content} className="bitacora-contenido" />
                </li>
              ))}
            </ul>
          </section>
        )}
      </main>
    </div>
  )
}
