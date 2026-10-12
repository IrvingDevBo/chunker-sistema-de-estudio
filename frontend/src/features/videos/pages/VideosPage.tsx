import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { videosService } from '../services/videosService'
import type { Video } from '../types'

/**
 * Referencias de video (PRD §5.5): URL + transcripción pegada A MANO
 * (no-objetivo v1: sin scraping ni descargas). Desde la Biblioteca se
 * asocian a notas y viajan en el .md exportado.
 */
export function VideosPage() {
  const [videos, setVideos] = useState<Video[]>([])
  const [url, setUrl] = useState('')
  const [titulo, setTitulo] = useState('')
  const [plataforma, setPlataforma] = useState('')
  const [transcripcion, setTranscripcion] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)
  const [abierto, setAbierto] = useState<string | null>(null)

  useEffect(() => {
    videosService
      .getAll()
      .then(setVideos)
      .catch((err) => setError(getApiErrorMessage(err)))
  }, [])

  async function crear(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    try {
      const nuevo = await videosService.create({
        url: url.trim(),
        titulo: titulo.trim(),
        plataforma: plataforma.trim() || null,
        transcripcion: transcripcion.trim() || null,
      })
      setVideos((prev) => [nuevo, ...prev])
      setUrl('')
      setTitulo('')
      setPlataforma('')
      setTranscripcion('')
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  async function borrar(video: Video) {
    if (!window.confirm(`¿Eliminar el video "${video.titulo}"?`)) return
    setError(null)
    try {
      await videosService.remove(video.id)
      setVideos((prev) => prev.filter((v) => v.id !== video.id))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">🎬 Videos</span>
      </header>

      <main className="content">
        <section className="card">
          <h2>🎬 Nueva referencia de video</h2>
          <p className="muted">
            Guarda la URL y pega la transcripción (se busca a mano por ahora;
            la asociación con notas se hace desde la 📚 Biblioteca).
          </p>
          <form className="form-nota" onSubmit={crear}>
            <label>
              URL *
              <input value={url} onChange={(e) => setUrl(e.target.value)}
                placeholder="https://youtu.be/…" required maxLength={500} />
            </label>
            <label>
              Título *
              <input value={titulo} onChange={(e) => setTitulo(e.target.value)}
                placeholder="Título del video" required maxLength={200} />
            </label>
            <label>
              Plataforma (opcional)
              <input value={plataforma} onChange={(e) => setPlataforma(e.target.value)}
                placeholder="YouTube, Platzi…" maxLength={50} />
            </label>
            <label>
              Transcripción (opcional, pegada a mano)
              <textarea value={transcripcion} onChange={(e) => setTranscripcion(e.target.value)}
                rows={4} placeholder="Pega aquí el script/transcripción…" />
            </label>
            {error && <p className="error">{error}</p>}
            <button type="submit" disabled={guardando}>
              {guardando ? 'Guardando…' : 'Guardar video'}
            </button>
          </form>
        </section>

        <section className="card">
          <h2>Mis videos ({videos.length})</h2>
          <ul className="lista-notas">
            {videos.map((v) => (
              <li key={v.id} className="subject-item video-item">
                <div className="subject-text">
                  <strong>
                    <a href={v.url} target="_blank" rel="noreferrer">{v.titulo}</a>
                  </strong>
                  <span className="muted">
                    {v.plataforma && `${v.plataforma} · `}
                    {v.notasAsociadas} nota(s) asociada(s)
                    {v.transcripcion && (
                      <>
                        {' · '}
                        <button type="button" className="link-boton"
                          onClick={() => setAbierto(abierto === v.id ? null : v.id)}>
                          {abierto === v.id ? 'ocultar transcripción' : 'ver transcripción'}
                        </button>
                      </>
                    )}
                  </span>
                  {abierto === v.id && v.transcripcion && (
                    <p className="transcripcion muted">{v.transcripcion}</p>
                  )}
                </div>
                <button className="ghost danger" onClick={() => borrar(v)}>
                  Eliminar
                </button>
              </li>
            ))}
          </ul>
          {videos.length === 0 && <p className="muted">Aún no hay videos guardados.</p>}
        </section>
      </main>
    </div>
  )
}
