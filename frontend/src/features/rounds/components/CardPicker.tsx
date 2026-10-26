import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { cardsService } from '../../cards/services/cardsService'
import type { PracticeCardState } from '../../cards/types'
import { notesService } from '../../notes/services/notesService'
import type { Note } from '../../notes/types'
import { subjectsService } from '../../subjects/services/subjectsService'
import type { Subject } from '../../subjects/types'

interface Props {
  /** Empieza la práctica con exactamente estas tarjetas. */
  onConfirm: (cardIds: string[]) => void
  cargando?: boolean
}

/**
 * Elegir tarjetas a dedo (spec practice-card-selection, 7.4): materia → nota → tarjeta. Atajos "solo
 * falladas", "toda la nota" y "limpiar". Muestra el estado de cada tarjeta SIN la respuesta (elegir no
 * es repasar). La ronda se arma con exactamente lo elegido; la práctica no toca la agenda.
 */
export function CardPicker({ onConfirm, cargando }: Props) {
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [subjectId, setSubjectId] = useState('')
  const [notes, setNotes] = useState<Note[]>([])
  const [noteId, setNoteId] = useState('')
  const [estados, setEstados] = useState<PracticeCardState[]>([])
  // Selección ACUMULADA entre notas (id → marcada).
  const [seleccion, setSeleccion] = useState<Set<string>>(new Set())
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    subjectsService.getAll().then(setSubjects).catch((e) => setError(getApiErrorMessage(e)))
  }, [])

  async function elegirMateria(id: string) {
    setSubjectId(id)
    setNoteId('')
    setEstados([])
    if (!id) { setNotes([]); return }
    try {
      setNotes(await notesService.getBySubject(id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function elegirNota(id: string) {
    setNoteId(id)
    if (!id) { setEstados([]); return }
    try {
      setEstados(await cardsService.getPracticeState(id))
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

  return (
    <div className="elegir-tarjetas">
      <div className="selectores">
        <label>
          Materia
          <select value={subjectId} onChange={(e) => elegirMateria(e.target.value)}>
            <option value="">— elige una materia —</option>
            {subjects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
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

      {noteId && (
        <div className="atajos acciones-nota">
          <button type="button" className="secundario pequeno" onClick={soloFalladas}>Solo falladas</button>
          <button type="button" className="secundario pequeno" onClick={todaLaNota}>Toda la nota</button>
          <button type="button" className="secundario pequeno" onClick={limpiar}>Limpiar</button>
        </div>
      )}

      <ul className="elegir-tarjetas-lista">
        {estados.map((e) => (
          <li key={e.cardId}>
            <label>
              <input type="checkbox" checked={seleccion.has(e.cardId)} onChange={() => alternar(e.cardId)} />{' '}
              {e.question}
            </label>
            <div className="estados-tarjeta">
              <span className="chip">{e.approved ? 'aprobada' : 'en práctica'}</span>{' '}
              {e.failsSinceEdit > 0 && <span className="chip">fallada {e.failsSinceEdit} {e.failsSinceEdit === 1 ? 'vez' : 'veces'}</span>}{' '}
              {e.reviewRequested && <span className="chip">marcada para revisar</span>}{' '}
              {e.reported && <span className="chip">reportada</span>}
            </div>
          </li>
        ))}
      </ul>

      {error && <p className="error">{error}</p>}

      <button type="button" onClick={() => onConfirm([...seleccion])} disabled={cargando || seleccion.size === 0}>
        Empezar ({seleccion.size} {seleccion.size === 1 ? 'tarjeta' : 'tarjetas'})
      </button>
    </div>
  )
}
