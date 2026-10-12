import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { PendientesTarea } from '../../pendientes/components/PendientesTarea'
import { subjectsService } from '../../subjects/services/subjectsService'
import { vocabulario, type Subject, type TipoMateria } from '../../subjects/types'
import { topicsService } from '../../topics/services/topicsService'
import type { Topic } from '../../topics/types'
import { NoteDetail } from '../components/NoteDetail'
import { TextoConCodigo } from '../../../shared/components/TextoConCodigo'
import { bitacoraService, type BitacoraEntrada } from '../../pomodoro/services/bitacoraService'
import { notesService } from '../services/notesService'
import type { Note } from '../types'

/**
 * Biblioteca (PRD §5.1): navegar la jerarquía del chunking
 * Materia → Tema → Notas, y trabajar cada chunk: tags, enlaces, edición y
 * exportación a Obsidian. Es la vista "second brain" del sistema — las notas
 * nacen en el ciclo Pomodoro, pero aquí se conectan y se exportan.
 */
export function BibliotecaPage() {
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
  const [bitacora, setBitacora] = useState<BitacoraEntrada[]>([])

  // El tema del query param se aplica DESPUÉS de que carguen los temas de la
  // materia (el efecto de [subjectId] limpia topicId, así que se re-fija aquí).
  const topicParam = searchParams.get('topic')
  // Fase 11.3: enlace PROFUNDO hasta una tarjeta concreta. Se extiende la
  // convención existente (?subject=&topic=) en vez de inventar otra ruta.
  // Tolerante a propósito: si el id no existe o no pertenece a esta jerarquía,
  // la página carga hasta donde pueda resolver, sin error ni pantalla en blanco.
  const noteParam = searchParams.get('note')
  const cardParam = searchParams.get('card')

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
    setBitacora([])
    if (!subjectId) return
    bitacoraService.getBySubject(subjectId).then(setBitacora).catch(() => setBitacora([]))
  }, [subjectId])

  useEffect(() => {
    setTopics([])
    setTopicId('')
    if (!subjectId) return
    topicsService
      .getBySubject(subjectId)
      .then((temas) => {
        setTopics(temas)
        // Si venimos con ?topic= y pertenece a esta materia, preseleccionarlo.
        if (topicParam && temas.some((t) => t.id === topicParam)) {
          setTopicId(topicParam)
        }
      })
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [subjectId, topicParam])

  useEffect(() => {
    setNotas([])
    setAbierta(null)
    if (!topicId) return
    notesService
      .getByTopic(topicId)
      .then((lista) => {
        setNotas(lista)
        // Si venimos con ?note= y esa nota está en este tema, se despliega
        // sola: es el paso que evita tener que buscarla a mano.
        if (noteParam && lista.some((n) => n.id === noteParam)) setAbierta(noteParam)
      })
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [topicId, noteParam])

  /** Reemplaza una nota en la lista tras un cambio (tags, enlaces, edición). */
  function actualizarNota(actualizada: Note) {
    setNotas((prev) => prev.map((n) => (n.id === actualizada.id ? actualizada : n)))
  }

  const temaActual = topics.find((t) => t.id === topicId) ?? null
  // Fase 8.1: la materia decide el vocabulario (Materia/Tema vs. Proyecto/Tarea).
  const materiaActual = subjects.find((s) => s.id === subjectId) ?? null
  const voc = vocabulario(materiaActual?.tipo ?? 'Estudio')

  /**
   * Marca la DIFICULTAD del tema seleccionado (1–5). Alimenta el "hard-start"
   * de la Fase 5.4: los temas con dificultad aparecen en "⛰️ Empezar por lo
   * difícil" al iniciar un pomodoro.
   */
  async function cambiarDificultad(valor: string) {
    if (!temaActual) return
    const dificultad = valor === '' ? null : Number(valor)
    setError(null)
    try {
      // ⚠️ El PUT reemplaza el tema entero: hay que reenviar la ESTIMACIÓN
      // actual o cambiar la dificultad la borraría en silencio (misma trampa
      // del bug #12 con Card.Metafora en la reimportación).
      const actualizado = await topicsService.update(
        temaActual.id, temaActual.nombre, dificultad, temaActual.tiempoEstimadoMin,
      )
      setTopics((prev) => prev.map((t) => (t.id === actualizado.id ? actualizado : t)))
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
    if (!temaActual) return
    const estimado = valor === '' ? null : Number(valor)
    setError(null)
    try {
      const actualizado = await topicsService.update(
        temaActual.id, temaActual.nombre, temaActual.dificultad, estimado,
      )
      setTopics((prev) => prev.map((t) => (t.id === actualizado.id ? actualizado : t)))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /** Fase 8.1: cambia el tipo de la materia (Estudio ↔ Trabajo). */
  async function cambiarTipo(nuevoTipo: TipoMateria) {
    if (!materiaActual) return
    setError(null)
    try {
      const actualizada = await subjectsService.update(materiaActual.id, {
        nombre: materiaActual.nombre,
        descripcion: materiaActual.descripcion,
        color: materiaActual.color,
        tipo: nuevoTipo,
      })
      setSubjects((prev) => prev.map((s) => (s.id === actualizada.id ? actualizada : s)))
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

  /** Fase 12.3: la bitácora sí viaja como UN documento (se lee como un diario). */
  async function copiarBitacora() {
    setError(null)
    try {
      const md = await bitacoraService.getMarkdown(subjectId)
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
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">📚 Biblioteca</span>
      </header>

      <main className="content">
        <section className="card">
          <h2>📚 Biblioteca de chunks</h2>
          <p className="muted">
            Navega {voc.materia} → {voc.tema} → Notas. Conecta las piezas y expórtalas a Obsidian.
          </p>

          <div className="filtros-biblioteca">
            <select value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
              <option value="">— materia o proyecto —</option>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.tipo === 'Trabajo' ? '💼 ' : '📚 '}{s.nombre}
                </option>
              ))}
            </select>

            <select value={topicId} onChange={(e) => setTopicId(e.target.value)} disabled={!subjectId}>
              <option value="">— {voc.tema.toLowerCase()} —</option>
              {topics.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.nombre}
                  {t.dificultad ? ` ${'★'.repeat(t.dificultad)}` : ''}
                </option>
              ))}
            </select>

            {/* Dificultad del tema (Fase 5.4b): lo que habilita el hard-start.
                Sin este control el campo existía en BD/API pero nada lo escribía. */}
            {temaActual && (
              <select
                value={temaActual.dificultad ?? ''}
                onChange={(e) => cambiarDificultad(e.target.value)}
                title="Dificultad del tema (habilita ⛰️ Empezar por lo difícil)"
              >
                <option value="">⛰️ dificultad: sin marcar</option>
                {[1, 2, 3, 4, 5].map((n) => (
                  <option key={n} value={n}>
                    ⛰️ dificultad {'★'.repeat(n)} ({n})
                  </option>
                ))}
              </select>
            )}

            {/* Fase 8.4: estimación del tema/tarea — la hipótesis que /metricas
                contrasta con el tiempo de foco real. */}
            {temaActual && (
              <input
                type="number"
                min={1}
                max={6000}
                className="input-estimacion"
                value={temaActual.tiempoEstimadoMin ?? ''}
                onChange={(e) => cambiarEstimacion(e.target.value)}
                placeholder="⏳ estimado (min)"
                title="Cuántos minutos crees que tomará (alimenta 📊 Métricas)"
              />
            )}

            {topicId && notas.length > 0 && (
              <button type="button" className="ghost" onClick={copiarTodas}>
                {copiadoTodo ? '✅ ¡Copiado!' : `📋 Copiar las ${notas.length} notas`}
              </button>
            )}

            {/* Fase 12.2: no depende del tema — exporta la materia entera. */}
            {subjectId && (
              <button type="button" className="ghost" onClick={copiarMateriaCompleta}>
                {copiadoMateria ? '✅ ¡Copiado!' : '📦 Exportar todas las notas'}
              </button>
            )}
          </div>

          {/* Fase 8.1: cambiar el tipo de la materia. Es solo presentación +
              flujo: las sesiones históricas NO se reinterpretan. */}
          {materiaActual && (
            <p className="muted tipo-materia">
              Tipo:{' '}
              {(['Estudio', 'Trabajo'] as TipoMateria[]).map((t) => (
                <button
                  key={t}
                  type="button"
                  className={`ghost pequeno ${materiaActual.tipo === t ? 'activo' : ''}`}
                  aria-pressed={materiaActual.tipo === t}
                  onClick={() => cambiarTipo(t)}
                >
                  {t === 'Trabajo' ? '💼 Proyecto' : '📚 Materia'}
                </button>
              ))}
              {materiaActual.tipo === 'Trabajo' && (
                <> · sus bloques abren con objetivo y cierran con bitácora.</>
              )}{' '}
              <Link to={`/metricas?subject=${materiaActual.id}`}>📊 ver métricas</Link>
            </p>
          )}

          {/* Fase 8.3: pendientes del tema/tarea. Disponibles en AMBOS tipos —
              un cabo suelto de estudio ("revisar el capítulo 4") es tan real
              como uno de trabajo. */}
          {temaActual && (
            <PendientesTarea topicId={temaActual.id} sujeto={materiaActual?.tipo === 'Trabajo' ? 'esta tarea' : 'este tema'} />
          )}

          {error && <p className="error">{error}</p>}
        </section>

        {/* Fase 12.3: la bitácora de ESTA materia. Existe para que lo escrito en
            12.1 no quede invisible — un campo que se escribe y nada muestra es
            una feature fantasma (bug #11). Sirve igual a Estudio y a Trabajo. */}
        {bitacora.length > 0 && (
          <section className="card bitacora-card">
            <div className="bitacora-cabecera">
              <h2>📋 Bitácora <span className="chip">{bitacora.length}</span></h2>
              <button type="button" className="ghost pequeno" onClick={copiarBitacora}>
                {copiadaBitacora ? '✅ ¡Copiada!' : '📋 Exportar bitácora'}
              </button>
            </div>
            <p className="muted">
              Lo que registraste al cerrar un bloque sin convertirlo en notas
              {materiaActual?.tipo === 'Trabajo' ? ' de trabajo' : ' de estudio'}.
            </p>
            <ul className="lista-bitacora">
              {bitacora.map((b) => (
                <li key={b.sessionId}>
                  <div className="bitacora-meta">
                    <strong>{new Date(b.fecha).toLocaleDateString()}</strong>
                    <span className="muted">
                      {' '}· {b.temaNombre} · {b.minutosFoco} min de foco
                      {b.logrado !== null && (b.logrado ? ' · 🎯 logrado' : ' · ⚪ sin lograr')}
                    </span>
                  </div>
                  {b.objetivo && <p className="muted">🎯 {b.objetivo}</p>}
                  <TextoConCodigo texto={b.contenido} className="bitacora-contenido" />
                </li>
              ))}
            </ul>
          </section>
        )}

        {topicId && notas.length === 0 && !error && (
          <p className="muted centrado-texto">
            Este tema aún no tiene notas. Se crean estudiando: <Link to="/estudiar">🍅 empieza un pomodoro</Link>.
          </p>
        )}

        <ul className="lista-notas">
          {notas.map((n) => (
            <li key={n.id} className="card nota-item">
              {/* Accordion: solo una nota expandida a la vez (menos ruido). */}
              <button
                type="button"
                className="nota-cabecera"
                onClick={() => setAbierta(abierta === n.id ? null : n.id)}
              >
                <strong>{n.titulo}</strong>
                <span className="muted">
                  {n.tags.map((t) => `#${t}`).join(' ')}
                  {n.enlaces.length > 0 && ` · 🔗${n.enlaces.length}`}
                  {' · '}
                  {new Date(n.createdAt).toLocaleDateString()}
                </span>
              </button>

              {abierta === n.id && (
                <NoteDetail
                  nota={n}
                  topics={topics}
                  onCambio={actualizarNota}
                  onBorrada={(id) => setNotas((prev) => prev.filter((x) => x.id !== id))}
                  cardDestacada={n.id === noteParam ? cardParam : null}
                />
              )}
            </li>
          ))}
        </ul>
      </main>
    </div>
  )
}
