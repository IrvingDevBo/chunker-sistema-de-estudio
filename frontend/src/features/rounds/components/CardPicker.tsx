import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { cardsService } from '../../cards/services/cardsService'
import type { PracticeCardState } from '../../cards/types'
import { notesService } from '../../notes/services/notesService'
import type { Note } from '../../notes/types'
import { subjectsService } from '../../subjects/services/subjectsService'
import type { Subject } from '../../subjects/types'
import { topicsService } from '../../topics/services/topicsService'
import type { Topic } from '../../topics/types'
import { CARD_LEVELS, CONSEJO_PRACTICA, EXPLICACION_NIVELES, infoDeNivel } from '../cardLevels'

interface Props {
  /** Empieza la práctica con exactamente estas tarjetas. */
  onConfirm: (cardIds: string[]) => void
  cargando?: boolean
}

/**
 * Elegir tarjetas a dedo (spec practice-card-selection, 7.4): materia → nota o tema → tarjeta. Muestra el estado de
 * cada tarjeta SIN la respuesta (elegir no es repasar) y su nivel en el mapa (D4/D5, flujos-diarios-completos): una
 * marca de forma + color por nivel, con leyenda siempre visible y un consejo para empezar por las falladas. En la
 * vista por TEMA las tarjetas se agrupan de más a menos falladas ("La recuerdas" plegado, pero elegible). La ronda se
 * arma con exactamente lo elegido; la práctica no toca la agenda.
 */
export function CardPicker({ onConfirm, cargando }: Props) {
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [subjectId, setSubjectId] = useState('')
  const [notes, setNotes] = useState<Note[]>([])
  const [topics, setTopics] = useState<Topic[]>([])
  const [noteId, setNoteId] = useState('')
  const [topicId, setTopicId] = useState('')
  const [estados, setEstados] = useState<PracticeCardState[]>([])
  // Selección ACUMULADA entre notas y temas (id → marcada).
  const [seleccion, setSeleccion] = useState<Set<string>>(new Set())
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    subjectsService.getAll().then(setSubjects).catch((e) => setError(getApiErrorMessage(e)))
  }, [])

  async function elegirMateria(id: string) {
    setSubjectId(id)
    setNoteId('')
    setTopicId('')
    setEstados([])
    if (!id) { setNotes([]); setTopics([]); return }
    try {
      setNotes(await notesService.getBySubject(id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
    // Los temas habilitan la vista por tema; si fallan, la selección por nota sigue funcionando.
    topicsService.getBySubject(id).then(setTopics).catch(() => setTopics([]))
  }

  async function elegirNota(id: string) {
    setNoteId(id)
    setTopicId('')
    if (!id) { setEstados([]); return }
    try {
      setEstados(await cardsService.getPracticeState(id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function elegirTema(id: string) {
    setTopicId(id)
    setNoteId('')
    if (!id) { setEstados([]); return }
    try {
      setEstados(await cardsService.getPracticeStateByTopic(id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  function alternar(cardId: string) {
    setSeleccion((prev) => {
      const sig = new Set(prev)
      if (sig.has(cardId)) sig.delete(cardId)
      else sig.add(cardId)
      return sig
    })
  }

  function todaLaNota() {
    setSeleccion((prev) => {
      const sig = new Set(prev)
      estados.forEach((e) => sig.add(e.cardId))
      return sig
    })
  }

  function soloFalladas() {
    setSeleccion((prev) => {
      const sig = new Set(prev)
      estados.filter((e) => e.failsSinceEdit > 0).forEach((e) => sig.add(e.cardId))
      return sig
    })
  }

  function limpiar() {
    setSeleccion(new Set())
  }

  /** Una fila: casilla + pregunta + marca de nivel (con su explicación) + etiqueta + los estados de siempre. */
  function renderFila(e: PracticeCardState) {
    const nivel = infoDeNivel(e.level)
    return (
      <li key={e.cardId}>
        <label>
          <input type="checkbox" checked={seleccion.has(e.cardId)} onChange={() => alternar(e.cardId)} />{' '}
          {e.question}
        </label>
        <div className="estados-tarjeta">
          <span className={`marca-nivel ${nivel.tone}`} title={nivel.explanation}>{nivel.mark}</span>{' '}
          <span className="etiqueta-nivel">{nivel.label}</span>{' '}
          <span className="chip">{e.approved ? 'aprobada' : 'en práctica'}</span>{' '}
          {e.failsSinceEdit > 0 && <span className="chip">fallada {e.failsSinceEdit} {e.failsSinceEdit === 1 ? 'vez' : 'veces'}</span>}{' '}
          {e.reviewRequested && <span className="chip">marcada para revisar</span>}{' '}
          {e.reported && <span className="chip">reportada</span>}
        </div>
      </li>
    )
  }

  const hayEstados = estados.length > 0

  return (
    <div className="elegir-tarjetas">
      {/* Consejo y leyenda: siempre visibles al elegir (D4). */}
      <p className="microtexto-pedagogico">{CONSEJO_PRACTICA}</p>
      <div className="leyenda-niveles" role="group" aria-label="Leyenda de niveles">
        {CARD_LEVELS.map((n) => (
          <span key={n.level} title={n.explanation} className="leyenda-nivel">
            <span className={`marca-nivel ${n.tone}`}>{n.mark}</span> {n.label}
          </span>
        ))}
      </div>
      <details className="que-significan">
        <summary>¿Qué significan?</summary>
        <p className="muted">
          {EXPLICACION_NIVELES}{' '}
          <Link to="/metodologia#estados-tarjeta">Ver en Metodología</Link>
        </p>
      </details>

      <div className="selectores">
        <label>
          Materia
          <select value={subjectId} onChange={(e) => elegirMateria(e.target.value)}>
            <option value="">— elige una materia —</option>
            {subjects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
          </select>
        </label>
        <label>
          Tema
          <select value={topicId} onChange={(e) => elegirTema(e.target.value)} disabled={!subjectId}>
            <option value="">— todo un tema —</option>
            {topics.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
          </select>
        </label>
        <label>
          Nota
          <select value={noteId} onChange={(e) => elegirNota(e.target.value)} disabled={!subjectId}>
            <option value="">— elige una nota —</option>
            {notes.map((n) => <option key={n.id} value={n.id}>{n.title}</option>)}
          </select>
        </label>
      </div>

      {(noteId || topicId) && (
        <div className="atajos acciones-nota">
          <button type="button" className="secundario pequeno" onClick={soloFalladas}>Solo falladas</button>
          <button type="button" className="secundario pequeno" onClick={todaLaNota}>{topicId ? 'Todo el tema' : 'Toda la nota'}</button>
          <button type="button" className="secundario pequeno" onClick={limpiar}>Limpiar</button>
        </div>
      )}

      {/* Vista por NOTA: lista plana, como siempre (con la marca de nivel en cada fila). */}
      {noteId && (
        <ul className="elegir-tarjetas-lista">
          {estados.map(renderFila)}
        </ul>
      )}

      {/* Vista por TEMA: grupos de más a menos falladas; "La recuerdas" plegado pero elegible. */}
      {topicId && hayEstados && (
        <div className="elegir-tarjetas-grupos">
          {CARD_LEVELS.map((n) => {
            const delGrupo = estados.filter((e) => infoDeNivel(e.level).level === n.level)
            if (delGrupo.length === 0) return null
            const titulo = `${n.label} (${delGrupo.length})`
            if (n.level === 'Remembered') {
              return (
                <details key={n.level} className="grupo-nivel">
                  <summary>{titulo}</summary>
                  <ul className="elegir-tarjetas-lista">{delGrupo.map(renderFila)}</ul>
                </details>
              )
            }
            return (
              <section key={n.level} className="grupo-nivel">
                <h3>{titulo}</h3>
                <ul className="elegir-tarjetas-lista">{delGrupo.map(renderFila)}</ul>
              </section>
            )
          })}
        </div>
      )}

      {error && <p className="error">{error}</p>}

      <button type="button" onClick={() => onConfirm([...seleccion])} disabled={cargando || seleccion.size === 0}>
        Empezar ({seleccion.size} {seleccion.size === 1 ? 'tarjeta' : 'tarjetas'})
      </button>
    </div>
  )
}
