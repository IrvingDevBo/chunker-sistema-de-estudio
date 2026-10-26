import { useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { notesService } from '../services/notesService'
import type { Note } from '../types'

/**
 * "+ Nueva nota" directo en un tema (POST /notes), sin pasar por un pomodoro.
 * POR QUÉ: quien estudió offline (o importa apuntes) necesita notas a mano que
 * queden listas para crear sus tarjetas. Colapsado por defecto: acción secundaria.
 */
export function NewNoteForm({ topicId, onCreada }: { topicId: string; onCreada: (n: Note) => void }) {
  const [abierto, setAbierto] = useState(false)
  const [title, setTitle] = useState('')
  const [body, setBody] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function crear(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    try {
      const nota = await notesService.create({ topicId, title: title.trim(), body: body.trim() })
      onCreada(nota)
      setTitle('')
      setBody('')
      setAbierto(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  if (!abierto) {
    return (
      <button type="button" className="secundario" onClick={() => setAbierto(true)}>
        + Nueva nota
      </button>
    )
  }
  return (
    <form className="form-nota" onSubmit={crear}>
      <label>
        Título
        <input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={200} required />
      </label>
      <label>
        Texto
        <textarea value={body} onChange={(e) => setBody(e.target.value)} rows={5} required />
      </label>
      <div className="acciones-nota">
        <button type="submit" disabled={guardando || !title.trim() || !body.trim()}>Crear nota</button>
        <button type="button" className="secundario" onClick={() => setAbierto(false)}>Cancelar</button>
      </div>
      {error && <p className="error">{error}</p>}
    </form>
  )
}
