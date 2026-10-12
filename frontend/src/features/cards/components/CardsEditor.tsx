import { useEffect, useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { TextoConCodigo } from '../../../shared/components/TextoConCodigo'
import { cardsService } from '../services/cardsService'
import type { Card } from '../types'

interface Props {
  noteId: string
  /** Notifica el nuevo total (para el contador de la lista de notas). */
  onTotalCambio: (total: number) => void
  /**
   * Fase 11.3: id de la tarjeta a la que se llegó por enlace profundo
   * (?card=). Se abre en edición, se resalta y se hace scroll hasta ella.
   */
  cardDestacada?: string | null
}

/**
 * Tarjetas de una nota (PRD §5.4): una nota puede generar varias tarjetas
 * pregunta/respuesta, y puedes AGREGAR MÁS en cualquier momento sin perder
 * el historial de las existentes (cada una tiene su propia agenda SM-2).
 */
export function CardsEditor({ noteId, onTotalCambio, cardDestacada }: Props) {
  const [cards, setCards] = useState<Card[]>([])
  // --- Fase 11.3: edición en línea de una tarjeta existente.
  const [editandoId, setEditandoId] = useState<string | null>(null)
  const [edPregunta, setEdPregunta] = useState('')
  const [edRespuesta, setEdRespuesta] = useState('')
  const [edMetafora, setEdMetafora] = useState('')
  const [resaltada, setResaltada] = useState<string | null>(null)
  const [pregunta, setPregunta] = useState('')
  const [respuesta, setRespuesta] = useState('')
  // Fase 7.5: metáfora opcional (se muestra al repasar, tras revelar).
  const [metafora, setMetafora] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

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
        noteId, pregunta.trim(), respuesta.trim(), metafora.trim() || null,
      )
      const lista = [...cards, nueva]
      setCards(lista)
      onTotalCambio(lista.length)
      setPregunta('')
      setRespuesta('')
      setMetafora('')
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
    setEditandoId(card.id)
    setEdPregunta(card.pregunta)
    setEdRespuesta(card.respuesta)
    // La metáfora se reenvía SIEMPRE aunque no se toque: omitirla la borraría
    // en silencio (la trampa #13).
    setEdMetafora(card.metafora ?? '')
  }

  async function guardarEdicion(card: Card) {
    setError(null)
    setGuardando(true)
    try {
      const actualizada = await cardsService.update(
        card.id, edPregunta.trim(), edRespuesta.trim(), edMetafora.trim() || null,
      )
      setCards((prev) => prev.map((c) => (c.id === card.id ? actualizada : c)))
      setEditandoId(null)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  async function borrar(card: Card) {
    if (!window.confirm('¿Eliminar esta tarjeta? Se pierde su historial de repaso.')) return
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
    const fecha = new Date(card.proximoRepaso)
    return fecha.getTime() <= Date.now()
      ? 'toca HOY'
      : `próximo: ${fecha.toLocaleDateString()} (${card.intervalo} d)`
  }

  return (
    <div className="cards-editor">
      <p className="muted etiqueta-seccion">🃏 Tarjetas de repaso:</p>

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
                  value={edPregunta}
                  onChange={(e) => setEdPregunta(e.target.value)}
                  maxLength={500}
                  placeholder="Pregunta (sin '::')"
                />
                <textarea
                  value={edRespuesta}
                  onChange={(e) => setEdRespuesta(e.target.value)}
                  maxLength={8000}
                  rows={3}
                  placeholder="Respuesta"
                />
                <input
                  value={edMetafora}
                  onChange={(e) => setEdMetafora(e.target.value)}
                  maxLength={500}
                  placeholder="💡 Metáfora (opcional)"
                />
                <div className="acciones-nota">
                  <button type="button" onClick={() => guardarEdicion(c)} disabled={guardando}>
                    {guardando ? 'Guardando…' : '💾 Guardar'}
                  </button>
                  <button type="button" className="ghost pequeno" onClick={() => setEditandoId(null)}>
                    Cancelar
                  </button>
                </div>
              </div>
            ) : (
              <>
                <div className="card-texto">
                  <strong>{c.pregunta}</strong>
                  {/* Fase 7.6: la respuesta puede traer bloques de código. */}
                  <TextoConCodigo texto={c.respuesta} className="muted" />
                  {c.metafora && <span className="muted">💡 {c.metafora}</span>}
                  <span className="muted card-meta">{proximoTexto(c)}</span>
                </div>
                <button
                  type="button"
                  className="chip-x"
                  onClick={() => empezarEdicion(c)}
                  title="Editar tarjeta"
                >
                  ✏️
                </button>
                <button type="button" className="chip-x" onClick={() => borrar(c)} title="Eliminar tarjeta">
                  ×
                </button>
              </>
            )}
          </li>
        ))}
      </ul>

      <form className="agregar-card" onSubmit={crear}>
        <input
          value={pregunta}
          onChange={(e) => setPregunta(e.target.value)}
          placeholder="Pregunta (sin '::')"
          maxLength={500}
          required
        />
        <input
          value={respuesta}
          onChange={(e) => setRespuesta(e.target.value)}
          placeholder="Respuesta"
          maxLength={8000}
          required
        />
        {/* Fase 7.5: opcional. Se revela SOLO tras la respuesta al repasar —
            verla antes sería una pista gratis. */}
        <input
          value={metafora}
          onChange={(e) => setMetafora(e.target.value)}
          placeholder="💡 Metáfora (opcional)"
          maxLength={2000}
        />
        <button type="submit" className="ghost" disabled={guardando || !pregunta.trim() || !respuesta.trim()}>
          + Tarjeta
        </button>
      </form>
      {error && <p className="error">{error}</p>}
    </div>
  )
}
