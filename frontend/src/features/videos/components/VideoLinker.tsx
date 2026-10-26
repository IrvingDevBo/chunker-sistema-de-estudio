import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { videosService } from '../services/videosService'
import type { Video } from '../types'
import { VideoIcon } from '../../../shared/icons'

interface Props {
  noteId: string
  vinculados: { id: string; title: string; url: string }[]
  onCambio: () => void
}

/** Asocia videos existentes a la nota (se crean en la página Videos). */
export function VideoLinker({ noteId, vinculados, onCambio }: Props) {
  const [videos, setVideos] = useState<Video[]>([])
  const [seleccion, setSeleccion] = useState('')
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    videosService
      .getAll()
      .then(setVideos)
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [])

  async function vincular() {
    if (!seleccion) return
    setError(null)
    try {
      await videosService.linkToNote(noteId, seleccion)
      setSeleccion('')
      onCambio()
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function desvincular(videoId: string) {
    setError(null)
    try {
      await videosService.unlinkFromNote(noteId, videoId)
      onCambio()
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  const disponibles = videos.filter((v) => !vinculados.some((x) => x.id === v.id))

  return (
    <div className="enlaces-editor">
      <p className="muted etiqueta-seccion"><VideoIcon className="icon" aria-hidden="true" /> Videos de referencia:</p>
      {vinculados.length === 0 && <span className="muted">— sin videos asociados —</span>}
      <ul className="lista-enlaces">
        {vinculados.map((v) => (
          <li key={v.id}>
            <a href={v.url} target="_blank" rel="noreferrer">{v.title}</a>
            <button type="button" className="chip-x" onClick={() => desvincular(v.id)} title="Quitar video">
              ×
            </button>
          </li>
        ))}
      </ul>
      <div className="agregar-enlace">
        <select value={seleccion} onChange={(e) => setSeleccion(e.target.value)}>
          <option value="">— asociar video… —</option>
          {disponibles.map((v) => (
            <option key={v.id} value={v.id}>{v.title}</option>
          ))}
        </select>
        <button type="button" className="secundario" onClick={vincular} disabled={!seleccion}>
          Asociar
        </button>
      </div>
      {error && <p className="error">{error}</p>}
    </div>
  )
}
