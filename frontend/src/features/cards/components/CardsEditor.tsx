import { useEffect, useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import { TextWithCode } from '../../../shared/components/TextWithCode'
import { formatDate } from '../../../shared/dates/dates'
import { cardsService } from '../services/cardsService'
import { parseCardLines } from '../../notes/utils/closure'
import type { Card } from '../types'
import { CardsIcon, EditIcon, ImportIcon, MetaphorIcon, SaveIcon } from '../../../shared/icons'

interface Props {
  noteId: string
  /** Notifica el nuevo total (para el contador de la lista de notas). */
  onTotalCambio: (total: number) => void
  /**
   * Fase 11.3: id de la tarjeta a la que se llegó por enlace profundo
   * (?card=). Se abre en edición, se resalta y se hace scroll hasta ella.
   */
  cardDestacada?: string | null
  /**
   * change polish-ui-and-ux (D6): oculta la respuesta (y la metáfora) de cada tarjeta hasta que el usuario
   * la pida. QUÉ: la Biblioteca lo activa; la vista de autoría tras el pomodoro NO (necesita ver lo que
   * escribe). POR QUÉ: releer pregunta y respuesta juntas es relectura pasiva (ilusión de competencia, LHTL);
   * ocultarla invita a recordar primero y comprobar después.
   */
  hideAnswersByDefault?: boolean
  /**
   * D10 (C6): al corregir reportadas una tras otra, se ofrece "Guardar y siguiente" en el editor de la tarjeta. Se llama
   * con el id de la tarjeta DESPUÉS de guardarla; quien lo pasa decide a dónde ir.
   */
  alGuardarYSiguiente?: (cardId: string) => void | Promise<void>
}

// Indicación del campo de pregunta (spec ui-language, "Restricciones de formato explicadas").
// QUÉ: explica la restricción y su motivo, no solo el símbolo prohibido.
// POR QUÉ: `::` separa pregunta y respuesta al importar un lote; si va dentro de la pregunta,
// el importador la partiría mal. Decir el motivo evita que parezca una regla arbitraria.
const QUESTION_HINT = "Pregunta (no uses '::': separa pregunta y respuesta al importar)"

/**
 * Tarjetas de una nota (PRD §5.4): una nota puede generar varias tarjetas
 * pregunta/respuesta, y puedes AGREGAR MÁS en cualquier momento sin perder
 * el historial de las existentes (cada una tiene su propia agenda SM-2).
 */
export function CardsEditor({ noteId, onTotalCambio, cardDestacada, hideAnswersByDefault = false, alGuardarYSiguiente }: Props) {
  const [cards, setCards] = useState<Card[]>([])
  // Revelado POR TARJETA (ids): revelar una no toca las demás. Vive en memoria: al recargar vuelven a ocultarse.
  const [reveladas, setReveladas] = useState<Set<string>>(new Set())
  // --- Fase 11.3: edición en línea de una tarjeta existente.
  const [editandoId, setEditandoId] = useState<string | null>(null)
  const [edQuestion, setEdQuestion] = useState('')
  const [edAnswer, setEdAnswer] = useState('')
  const [edMetaphor, setEdMetaphor] = useState('')
  const [resaltada, setResaltada] = useState<string | null>(null)
  const [question, setQuestion] = useState('')
  const [answer, setAnswer] = useState('')
  // Fase 7.5: metáfora opcional (se muestra al repasar, tras revelar).
  const [metaphor, setMetaphor] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)
  // --- Lote `pregunta :: respuesta`: pegar -> revisar (preview) -> guardar.
  const [loteAbierto, setLoteAbierto] = useState(false)
  const [loteTexto, setLoteTexto] = useState('')
  const [loteRevision, setLoteRevision] = useState<ReturnType<typeof parseCardLines> | null>(null)
  // Confirmación in-app de "Eliminar tarjeta" (reemplaza window.confirm): guarda
  // QUÉ tarjeta se va a borrar, no solo si el modal está abierto.
  const [aBorrar, setABorrar] = useState<Card | null>(null)

  useEffect(() => {
    cardsService
      .getByNote(noteId)
      .then(setCards)
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [noteId])

  async function crear(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    try {
      const nueva = await cardsService.create(
        noteId, question.trim(), answer.trim(), metaphor.trim() || null,
      )
      const lista = [...cards, nueva]
      setCards(lista)
      onTotalCambio(lista.length)
      setQuestion('')
      setAnswer('')
      setMetaphor('')
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  /**
   * Guarda las tarjetas VÁLIDAS del lote ya revisado, una por una sobre ESTA nota.
   * DECISIÓN: se usa POST /notes/{id}/cards y no /topics/{id}/cards/lote porque el
   * endpoint de lote crea una nota contenedora NUEVA; aquí las tarjetas deben
   * colgar de la nota protagonista. Las inválidas nunca se envían.
   */
  async function guardarLote() {
    if (!loteRevision || loteRevision.cards.length === 0) return
    setError(null)
    setGuardando(true)
    let lista = cards
    try {
      for (const c of loteRevision.cards) {
        const nueva = await cardsService.create(noteId, c.question, c.answer)
        lista = [...lista, nueva]
        setCards(lista)
        onTotalCambio(lista.length)
      }
      setLoteTexto('')
      setLoteRevision(null)
      setLoteAbierto(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  /**
   * Fase 11.3: al llegar con ?card=, esa tarjeta se abre en edición, se resalta
   * un momento y se hace scroll hasta ella.
   *
   * El scroll se difiere con setTimeout y NO con requestAnimationFrame: rAF no
   * dispara en pestañas ocultas y el scroll no llegaba a ocurrir (bug #14).
   * Tolerante por diseño: si el id no está en esta nota, no pasa nada.
   */
  useEffect(() => {
    if (!cardDestacada || cards.length === 0) return
    const card = cards.find((c) => c.id === cardDestacada)
    if (!card) return

    empezarEdicion(card)
    setResaltada(card.id)
    const scroll = setTimeout(() => {
      document.getElementById(`card-${card.id}`)?.scrollIntoView({ block: 'center' })
    }, 60)
    // El resaltado es una confirmación de "es esta", no un estado permanente.
    const quitar = setTimeout(() => setResaltada(null), 2000)
    return () => {
      clearTimeout(scroll)
      clearTimeout(quitar)
    }
    // Solo al resolver la tarjeta: no debe re-dispararse mientras editas.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [cardDestacada, cards.length])

  function empezarEdicion(card: Card) {
    // Editar fuerza la respuesta visible: no se puede corregir lo que no se ve (y al guardar no vuelve a ocultarse).
    setReveladas((prev) => new Set(prev).add(card.id))
    setEditandoId(card.id)
    setEdQuestion(card.question)
    setEdAnswer(card.answer)
    // La metáfora se reenvía SIEMPRE aunque no se toque: omitirla la borraría
    // en silencio (la trampa #13).
    setEdMetaphor(card.metaphor ?? '')
  }

  /** Guarda la edición; devuelve si salió bien (para encadenar "Guardar y siguiente"). */
  async function guardarEdicion(card: Card): Promise<boolean> {
    setError(null)
    setGuardando(true)
    try {
      const actualizada = await cardsService.update(
        card.id, edQuestion.trim(), edAnswer.trim(), edMetaphor.trim() || null,
      )
      setCards((prev) => prev.map((c) => (c.id === card.id ? actualizada : c)))
      setEditandoId(null)
      return true
    } catch (err) {
      setError(getApiErrorMessage(err))
      return false
    } finally {
      setGuardando(false)
    }
  }

  async function guardarYSiguiente(card: Card) {
    if (await guardarEdicion(card)) await alGuardarYSiguiente?.(card.id)
  }

  async function borrar(card: Card) {
    setError(null)
    try {
      await cardsService.remove(card.id)
      const lista = cards.filter((c) => c.id !== card.id)
      setCards(lista)
      onTotalCambio(lista.length)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  function proximoTexto(card: Card): string {
    // change separar-practica-y-repaso-espaciado: una tarjeta EN PRÁCTICA (sin aprobar)
    // no tiene agenda de repaso que mostrar — se indica como tal, sin fecha. El próximo
    // repaso solo tiene sentido en las aprobadas.
    if (card.approvedAt == null) return 'en práctica (sin aprobar)'
    const fecha = new Date(card.nextReview)
    return fecha.getTime() <= Date.now()
      ? 'toca HOY'
      : `próximo: ${formatDate(card.nextReview)} (${card.interval} d)`
  }

  return (
    <div className="cards-editor">
      <p className="muted etiqueta-seccion"><CardsIcon className="icon" aria-hidden="true" /> Crear tarjetas (preguntas para recuperar de memoria):</p>

      {/* ACCIÓN PRINCIPAL de la vista: crear tarjetas. Va ANTES de la lista de
          existentes, que queda como estado calmo. */}
      <form className="agregar-card" onSubmit={crear}>
        <input
          value={question}
          onChange={(e) => setQuestion(e.target.value)}
          placeholder={QUESTION_HINT}
          maxLength={500}
          required
        />
        <input
          value={answer}
          onChange={(e) => setAnswer(e.target.value)}
          placeholder="Respuesta"
          maxLength={8000}
          required
        />
        {/* Fase 7.5: opcional. Se revela SOLO tras la respuesta al repasar —
            verla antes sería una pista gratis. */}
        <input
          value={metaphor}
          onChange={(e) => setMetaphor(e.target.value)}
          placeholder="Metáfora (opcional)"
          maxLength={2000}
        />
        <button type="submit" disabled={guardando || !question.trim() || !answer.trim()}>
          + Tarjeta
        </button>
      </form>

      {/* Lote: secundario respecto del formulario. Flujo pegar -> revisar -> guardar. */}
      <button type="button" className="secundario pequeno" onClick={() => setLoteAbierto(!loteAbierto)}>
        <ImportIcon className="icon" aria-hidden="true" /> Importar tarjetas
      </button>
      {loteAbierto && (
        <div className="lote-tarjetas">
          <label>
            Lote de tarjetas
            <textarea
              value={loteTexto}
              onChange={(e) => {
                setLoteTexto(e.target.value)
                setLoteRevision(null)
              }}
              rows={5}
              placeholder="pregunta :: respuesta (una por línea)"
            />
          </label>
          <button
            type="button"
            className="secundario"
            disabled={!loteTexto.trim()}
            onClick={() => setLoteRevision(parseCardLines(loteTexto))}
          >
            Revisar
          </button>
          {loteRevision && (
            <div className="lote-revision">
              <ul className="lista-cards">
                {loteRevision.cards.map((c, i) => (
                  <li key={i}>
                    <div className="card-texto">
                      <strong>{c.question}</strong>
                      <span className="muted">{c.answer}</span>
                    </div>
                  </li>
                ))}
              </ul>
              {loteRevision.invalid.map((l) => (
                <p key={l.line} className="error">
                  Línea {l.line} inválida (falta «pregunta :: respuesta»): {l.text}
                </p>
              ))}
              <button
                type="button"
                disabled={guardando || loteRevision.cards.length === 0}
                onClick={guardarLote}
              >
                {guardando
                  ? 'Guardando…'
                  : `Guardar ${loteRevision.cards.length} ${loteRevision.cards.length === 1 ? 'tarjeta' : 'tarjetas'}`}
              </button>
            </div>
          )}
        </div>
      )}

      {cards.length === 0 && (
        <span className="muted">— sin tarjetas; convierte lo esencial en pregunta/respuesta —</span>
      )}

      <ul className="lista-cards">
        {cards.map((c) => (
          <li key={c.id} id={`card-${c.id}`} className={resaltada === c.id ? 'resaltada' : ''}>
            {editandoId === c.id ? (
              /* Fase 11.3: edición en línea. Editar el contenido NO reinicia la
                 agenda SM-2 — corregir una pregunta mal formulada no debería
                 costarte el historial de repaso que ya llevas. */
              <div className="card-editando">
                <input
                  value={edQuestion}
                  onChange={(e) => setEdQuestion(e.target.value)}
                  maxLength={500}
                  placeholder={QUESTION_HINT}
                />
                <textarea
                  value={edAnswer}
                  onChange={(e) => setEdAnswer(e.target.value)}
                  maxLength={8000}
                  rows={3}
                  placeholder="Respuesta"
                />
                <input
                  value={edMetaphor}
                  onChange={(e) => setEdMetaphor(e.target.value)}
                  maxLength={500}
                  placeholder="Metáfora (opcional)"
                />
                <div className="acciones-nota">
                  <button type="button" onClick={() => guardarEdicion(c)} disabled={guardando}>
                    {guardando ? 'Guardando…' : <><SaveIcon className="icon" aria-hidden="true" /> Guardar</>}
                  </button>
                  {alGuardarYSiguiente && (
                    <button type="button" onClick={() => guardarYSiguiente(c)} disabled={guardando}>
                      Guardar y siguiente
                    </button>
                  )}
                  <button type="button" className="secundario pequeno" onClick={() => setEditandoId(null)}>
                    Cancelar
                  </button>
                </div>
              </div>
            ) : (
              <>
                <div className="card-texto">
                  <strong>{c.question}</strong>
                  {/* Fase 7.6: la respuesta puede traer bloques de código. */}
                  {hideAnswersByDefault && !reveladas.has(c.id) ? (
                    <>
                      <button
                        type="button"
                        className="secundario pequeno"
                        onClick={() => setReveladas((prev) => new Set(prev).add(c.id))}
                      >
                        Mostrar respuesta
                      </button>
                      {/* QUÉ: invitación a recordar antes de revelar (spec note-library).
                          POR QUÉ: intentar recuperar la respuesta ANTES de verla es recuerdo activo (LHTL). */}
                      <span className="muted">Intenta recordarla primero</span>
                    </>
                  ) : (
                    <>
                      <TextWithCode texto={c.answer} className="muted" />
                      {c.metaphor && <span className="muted"><MetaphorIcon className="icon" aria-hidden="true" /> {c.metaphor}</span>}
                      {/* QUÉ: vuelve a esconder la respuesta. POR QUÉ: permite reintentar el recuerdo sin recargar. */}
                      {hideAnswersByDefault && (
                        <button
                          type="button"
                          className="secundario pequeno"
                          onClick={() =>
                            setReveladas((prev) => {
                              const sig = new Set(prev)
                              sig.delete(c.id)
                              return sig
                            })
                          }
                        >
                          Ocultar
                        </button>
                      )}
                    </>
                  )}
                  <span className="muted card-meta">{proximoTexto(c)}</span>
                </div>
                <button
                  type="button"
                  className="chip-x"
                  onClick={() => empezarEdicion(c)}
                  title="Editar tarjeta"
                  aria-label="Editar tarjeta"
                >
                  <EditIcon className="icon" aria-hidden="true" />
                </button>
                <button type="button" className="chip-x danger" onClick={() => setABorrar(c)} title="Eliminar tarjeta">
                  ×
                </button>
              </>
            )}
          </li>
        ))}
      </ul>

      {error && <p className="error">{error}</p>}

      {aBorrar && (
        <ConfirmDialog
          message="¿Eliminar esta tarjeta? Se pierde su historial de repaso."
          destructive
          confirmLabel="Borrar tarjeta"
          cancelLabel="Conservarla"
          onConfirm={() => borrar(aBorrar)}
          onClose={() => setABorrar(null)}
        />
      )}
    </div>
  )
}
