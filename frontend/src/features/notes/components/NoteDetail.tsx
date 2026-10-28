import { useEffect, useState, type FormEvent, type KeyboardEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import { TextWithCode } from '../../../shared/components/TextWithCode'
import { WhyBox } from '../../../shared/components/WhyBox'
import { CardsEditor } from '../../cards/components/CardsEditor'
import { CardUpdateImport } from '../../import/components/CardUpdateImport'
import { tutorReviewService } from '../../import/services/tutorReviewService'
import type { Topic } from '../../topics/types'
import { VideoLinker } from '../../videos/components/VideoLinker'
import { NoteStages } from './NoteStages'
import { VaultExportButton } from './VaultExportButton'
import { notesService } from '../services/notesService'
import type { Note } from '../types'
import { CopyIcon, DoneIcon, LinkIcon, MetaphorIcon } from '../../../shared/icons'
import { formatDate } from '../../../shared/dates/dates'

interface Props {
  nota: Note
  /** Temas de la materia actual (para el selector de enlaces). */
  topics: Topic[]
  onCambio: (notaActualizada: Note) => void
  onBorrada: (id: string) => void
  /** Fase 11.3: tarjeta a la que se llegó por enlace profundo (?card=). */
  cardDestacada?: string | null
  /** change polish-ui-and-ux (D6): se reenvía a CardsEditor; la Biblioteca lo activa para ocultar respuestas. */
  hideAnswersByDefault?: boolean
}

/**
 * Detalle de una nota en la Biblioteca: aquí vive el CHUNKING completo —
 * tags, enlaces con otras notas (las piezas del rompecabezas) y el botón
 * "Copiar markdown" que alimenta el second brain en Obsidian.
 */
export function NoteDetail({ nota, topics, onCambio, onBorrada, cardDestacada, hideAnswersByDefault }: Props) {
  const [error, setError] = useState<string | null>(null)

  // --- edición del contenido ---
  const [editando, setEditando] = useState(false)
  const [title, setTitle] = useState(nota.title)
  const [body, setBody] = useState(nota.body)
  const [metaphor, setMetaphor] = useState(nota.metaphor ?? '')
  // Recurso (A2a): el texto se manda tal cual; el backend no lo recorta (spec note-resource).
  const [resource, setResource] = useState(nota.resource ?? '')
  // Puente al vault: marca la nota como material de referencia (se exporta como source_kind reference).
  const [esReferencia, setEsReferencia] = useState(nota.isReference ?? false)

  // --- tags ---
  const [nuevoTag, setNuevoTag] = useState('')

  // --- enlaces ---
  const [temaDestino, setTemaDestino] = useState(nota.topicId)
  const [notasDestino, setNotasDestino] = useState<Note[]>([])
  const [notaDestino, setNotaDestino] = useState('')

  // --- exportación ---
  const [copiado, setCopiado] = useState(false)

  // "Revisar con IA" (A2e): aviso cuando la nota no tiene Recurso (se copia igual).
  const [avisoRevisar, setAvisoRevisar] = useState<string | null>(null)
  const [revisarCopiado, setRevisarCopiado] = useState(false)

  // Confirmación in-app de "Eliminar nota" (reemplaza window.confirm).
  const [confirmandoBorrado, setConfirmandoBorrado] = useState(false)

  // Cargar las notas candidatas a destino cuando cambia el tema del selector.
  // Los enlaces pueden cruzar temas: así "useEffect" conecta con "Ciclo de
  // vida" aunque vivan en temas distintos (los chunks encajan entre sí).
  useEffect(() => {
    notesService
      .getByTopic(temaDestino)
      .then(setNotasDestino)
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [temaDestino])

  async function guardarEdicion(e: FormEvent) {
    e.preventDefault()
    setError(null)
    try {
      const updated = await notesService.update(nota.id, {
        title: title.trim(),
        body: body.trim(),
        metaphor: metaphor.trim() || null,
        difficulty: nota.difficulty,
        isReference: esReferencia,
        resource,
      })
      onCambio(updated)
      setEditando(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function agregarTag(e: KeyboardEvent<HTMLInputElement>) {
    if (e.key !== 'Enter') return
    e.preventDefault() // que el Enter no dispare otro submit
    const tag = nuevoTag.trim().toLowerCase()
    if (!tag) return
    setError(null)
    try {
      // PUT del conjunto completo: el backend reemplaza (idempotente).
      const updated = await notesService.setTags(nota.id, [...nota.tags, tag])
      onCambio(updated)
      setNuevoTag('')
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function quitarTag(tag: string) {
    setError(null)
    try {
      const updated = await notesService.setTags(
        nota.id,
        nota.tags.filter((t) => t !== tag),
      )
      onCambio(updated)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function agregarEnlace() {
    if (!notaDestino) return
    setError(null)
    try {
      const updated = await notesService.addLink(nota.id, notaDestino)
      onCambio(updated)
      setNotaDestino('')
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function quitarEnlace(toNoteId: string) {
    setError(null)
    try {
      const updated = await notesService.removeLink(nota.id, toNoteId)
      onCambio(updated)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function copiarMarkdown() {
    setError(null)
    try {
      const md = await notesService.getMarkdown(nota.id)
      const ok = await copiarAlPortapapeles(md.markdown)
      if (!ok) {
        setError('No se pudo copiar al portapapeles.')
        return
      }
      setCopiado(true) // feedback efímero "¡Copiado!"
      setTimeout(() => setCopiado(false), 2000)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function revisarConIa() {
    setError(null)
    setAvisoRevisar(null)
    try {
      const { prompt } = await tutorReviewService.forNote(nota.id)
      const ok = await copiarAlPortapapeles(prompt)
      if (!ok) {
        setError('No se pudo copiar al portapapeles.')
        return
      }
      setRevisarCopiado(true)
      setTimeout(() => setRevisarCopiado(false), 2000)
      // Sin Recurso la IA no puede validar contra la fuente: se avisa, pero se copia igual.
      if (!nota.resource) {
        setAvisoRevisar('Esta nota no tiene Recurso: la IA no podrá validar contra la fuente, solo revisar la forma.')
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function borrar() {
    setError(null)
    try {
      await notesService.remove(nota.id)
      onBorrada(nota.id)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  return (
    <div className="nota-detalle">
      {editando ? (
        <form className="form-nota" onSubmit={guardarEdicion}>
          <label>
            Título
            <input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={200} required />
          </label>
          <label>
            Cuerpo
            <textarea value={body} onChange={(e) => setBody(e.target.value)} rows={5} required />
          </label>
          <label>
            {/* MICROTEXTO PEDAGÓGICO (Fase 5.1b) — metáfora/analogía (ficha 10).
                Segundo uso de <WhyBox> (el componente es reutilizable): hace
                visible por qué vale la pena molestarse en escribir una metáfora. */}
            Metáfora o analogía{' '}
            <WhyBox>
              Una buena metáfora se recuerda mejor que una definición: engancha el concepto
              nuevo a estructuras neuronales que ya tienes. Conviértelo en algo visual —
              y absurdo si hace falta; lo raro se recuerda más.
            </WhyBox>
            <input value={metaphor} onChange={(e) => setMetaphor(e.target.value)} maxLength={500} />
          </label>
          {/* Recurso (A2a): pega solo lo que corresponde a ESTA nota; no se recorta ni se divide. */}
          <label>
            Recurso
            <textarea value={resource} onChange={(e) => setResource(e.target.value)} rows={6} />
          </label>
          <p className="muted">La fuente de esta nota: transcripción, apuntes o enlaces. Pega solo lo que le corresponde.</p>
          {/* Puente al vault: una referencia (configuración, apuntes ajenos) no lleva Q&A ni metáfora
              en el Second Brain. Se marca aquí, no al exportar, para que el archivo sea predecible. */}
          <label className="casilla">
            <input
              type="checkbox"
              checked={esReferencia}
              onChange={(e) => setEsReferencia(e.target.checked)}
            />{' '}
            Material de referencia
          </label>
          <div className="acciones-nota">
            <button type="submit">Guardar cambios</button>
            <button type="button" className="secundario" onClick={() => setEditando(false)}>
              Cancelar
            </button>
          </div>
        </form>
      ) : (
        <>
          {/* Nota PROTAGONISTA: texto completo, antes que cualquier otra cosa.
              Se ve la nota mientras se escriben las preguntas (recuperación activa).
              CONCEPTO: TextWithCode da formato (bloques ``` y código en línea) sin
              dangerouslySetInnerHTML. POR QUÉ un div y no un p: TextWithCode mete
              <pre> dentro, y un <p> no puede contener bloques (HTML inválido). */}
          <TextWithCode texto={nota.body} className="nota-cuerpo nota-protagonista" />
          <NoteStages note={nota} />
          {/* Origen de pomodoro (change note-pomodoro-origin, spec note-origin): procedencia de
              la nota, fijada al crearla y nunca editable después. QUÉ: fecha + tema de LA SESIÓN
              (no el tema de la nota). POR QUÉ nunca minutos: LHTL ficha 14 — "estudiaste 25 min"
              es ilusión de productividad, no mide aprendizaje. */}
          <p className="muted nota-origen">{pomodoroOrigin(nota)}</p>
          {nota.metaphor && <p className="muted"><MetaphorIcon className="icon" aria-hidden="true" /> {nota.metaphor}</p>}
          {/* Recurso (A2a): la fuente de ESTA nota, para validar sus tarjetas. Se muestra aquí, en la nota;
              nunca en el repaso ni en la práctica (spec note-resource). pre-wrap conserva los saltos. */}
          {nota.resource && (
            <section className="nota-recurso">
              <h3>Recurso</h3>
              <p className="nota-recurso__texto">{nota.resource}</p>
            </section>
          )}
        </>
      )}

      {/* ---- Tags ---- */}
      <div className="tags-editor">
        {nota.tags.map((tag) => (
          <span key={tag} className="tag-chip">
            #{tag}
            <button type="button" className="chip-x" onClick={() => quitarTag(tag)} title="Quitar tag">
              ×
            </button>
          </span>
        ))}
        <input
          value={nuevoTag}
          onChange={(e) => setNuevoTag(e.target.value)}
          onKeyDown={agregarTag}
          placeholder="+ tag y Enter"
          maxLength={50}
        />
      </div>

      {/* ---- Enlaces (chunking: cómo encaja esta pieza) ---- */}
      <div className="enlaces-editor">
        <p className="muted etiqueta-seccion"><LinkIcon className="icon" aria-hidden="true" /> Conecta con:</p>
        {nota.links.length === 0 && <span className="muted">— aún sin enlaces —</span>}
        <ul className="lista-enlaces">
          {nota.links.map((l) => (
            <li key={l.toNoteId}>
              [[{l.title}]]
              <button type="button" className="chip-x" onClick={() => quitarEnlace(l.toNoteId)} title="Quitar enlace">
                ×
              </button>
            </li>
          ))}
        </ul>
        <div className="agregar-enlace">
          <select value={temaDestino} onChange={(e) => setTemaDestino(e.target.value)} title="Tema destino">
            {topics.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name}
              </option>
            ))}
          </select>
          <select value={notaDestino} onChange={(e) => setNotaDestino(e.target.value)} title="Nota destino">
            <option value="">— enlazar con… —</option>
            {notasDestino
              .filter((n) => n.id !== nota.id) // sin auto-enlaces
              .map((n) => (
                <option key={n.id} value={n.id}>
                  {n.title}
                </option>
              ))}
          </select>
          <button type="button" className="secundario" onClick={agregarEnlace} disabled={!notaDestino}>
            Enlazar
          </button>
        </div>
      </div>

      {/* ---- Tarjetas de repaso (Fase 3) ---- */}
      <CardsEditor
        noteId={nota.id}
        onTotalCambio={(total) => onCambio({ ...nota, cards: total })}
        cardDestacada={cardDestacada}
        hideAnswersByDefault={hideAnswersByDefault}
      />

      {/* ---- Revisar con IA (spec ai-tutor-review): copia el Recurso, las tarjetas con su marcador
          y el prompt de tutor de nota. Sin Recurso avisa pero copia igual. ---- */}
      <div className="acciones-nota">
        <button type="button" className="secundario pequeno" onClick={revisarConIa}>
          {revisarCopiado ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiado!</> : <><CopyIcon className="icon" aria-hidden="true" /> Revisar con IA</>}
        </button>
      </div>
      {avisoRevisar && <p className="muted">{avisoRevisar}</p>}

      {/* ---- Actualizar preguntas (spec card-update-import): pega el resultado de "Revisar con IA"
          de ESTA nota. Las tarjetas con marcador se actualizan; las nuevas se crean en esta nota. ---- */}
      <CardUpdateImport
        context={{ kind: 'note', noteId: nota.id }}
        onApplied={() => {
          notesService.getById(nota.id).then(onCambio).catch(() => {})
        }}
      />

      {/* ---- Videos de referencia (Fase 4) ---- */}
      <VideoLinker
        noteId={nota.id}
        vinculados={nota.videos}
        onCambio={() => {
          // Releer la nota para refrescar la lista de videos vinculados.
          notesService.getById(nota.id).then(onCambio).catch(() => {})
        }}
      />

      {error && <p className="error">{error}</p>}

      <div className="acciones-nota">
        <button type="button" className="secundario pequeno" onClick={copiarMarkdown}>
          {copiado ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiado!</> : <><CopyIcon className="icon" aria-hidden="true" /> Copiar markdown</>}
        </button>
        {/* Puente al vault: exportar es manual y NO cuenta como estudio (no toca rachas ni pomodoros). */}
        <VaultExportButton nota={nota} onCambio={onCambio} />
        {!editando && (
          <button type="button" className="secundario" onClick={() => setEditando(true)}>
            Editar
          </button>
        )}
        <button type="button" className="ghost danger" onClick={() => setConfirmandoBorrado(true)}>
          Eliminar
        </button>
      </div>

      {confirmandoBorrado && (
        <ConfirmDialog
          message={`¿Eliminar la nota "${nota.title}"?`}
          destructive
          confirmLabel="Borrar nota"
          cancelLabel="Conservarla"
          onConfirm={borrar}
          onClose={() => setConfirmandoBorrado(false)}
        />
      )}
    </div>
  )
}

/**
 * Texto de procedencia de la nota (change note-pomodoro-origin, spec note-origin).
 * CONCEPTO: función pura a partir del DTO (fecha + tema de la sesión, o nada).
 * POR QUÉ aparte: así el render queda legible y el criterio de armado (con tema,
 * sin tema, sin sesión) se lee de un vistazo.
 */
function pomodoroOrigin(nota: Note): string {
  if (!nota.pomodoroStartedAt) return 'Creada sin pomodoro'
  const date = formatDate(nota.pomodoroStartedAt)
  return nota.pomodoroTopicName
    ? `Creada en un pomodoro del ${date} (${nota.pomodoroTopicName})`
    : `Creada en un pomodoro del ${date}`
}
