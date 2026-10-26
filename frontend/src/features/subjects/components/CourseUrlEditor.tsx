import { useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../services/subjectsService'
import type { Subject } from '../types'

interface Props {
  materia: Subject
  onCambio: (materiaActualizada: Subject) => void
}

/**
 * Editor de la URL del curso de una materia (Puente al Second Brain, change add-vault-export).
 *
 * CONCEPTO: el PUT de materia reenvía TODOS sus campos (nombre, descripción, color, tipo) además de la
 * URL. POR QUÉ: aunque el backend conserva la URL si no se manda, aquí el usuario edita solo la URL y
 * no debe perder el resto por un envío incompleto. Vaciar el campo manda "" → el backend borra la URL.
 */
export function CourseUrlEditor({ materia, onCambio }: Props) {
  const [url, setUrl] = useState(materia.courseUrl ?? '')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    try {
      const actualizada = await subjectsService.update(materia.id, {
        name: materia.name,
        description: materia.description,
        color: materia.color,
        type: materia.type,
        courseUrl: url.trim(),
      })
      onCambio(actualizada)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <form className="curso-url" onSubmit={guardar}>
      <label>
        URL del curso{' '}
        <input
          type="url"
          value={url}
          onChange={(e) => setUrl(e.target.value)}
          placeholder="https://…"
          maxLength={500}
        />
      </label>{' '}
      <button type="submit" className="secundario pequeno" disabled={guardando}>
        Guardar URL del curso
      </button>
      {error && <p className="error">{error}</p>}
    </form>
  )
}
