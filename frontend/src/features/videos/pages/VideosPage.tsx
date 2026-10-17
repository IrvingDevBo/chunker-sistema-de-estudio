import { useEffect, useState, type FormEvent } from 'react'
import { ThemeToggle } from '../../../shared/theme/ThemeToggle'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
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
  const [title, setTitle] = useState('')
  const [platform, setPlatform] = useState('')
  const [transcript, setTranscript] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)
  const [abierto, setAbierto] = useState<string | null>(null)
  // Confirmación in-app de "Eliminar video" (reemplaza window.confirm).
  const [aBorrar, setABorrar] = useState<Video | null>(null)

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
        title: title.trim(),
        platform: platform.trim() || null,
        transcript: transcript.trim() || null,
      })
      setVideos((prev) => [nuevo, ...prev])
      setUrl('')
      setTitle('')
      setPlatform('')
      setTranscript('')
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  async function borrar(video: Video) {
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
        <ThemeToggle />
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
              <input value={title} onChange={(e) => setTitle(e.target.value)}
                placeholder="Título del video" required maxLength={200} />
            </label>
            <label>
              Plataforma (opcional)
              <input value={platform} onChange={(e) => setPlatform(e.target.value)}
                placeholder="YouTube, Platzi…" maxLength={50} />
            </label>
            <label>
              Transcripción (opcional, pegada a mano)
              <textarea value={transcript} onChange={(e) => setTranscript(e.target.value)}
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
                    <a href={v.url} target="_blank" rel="noreferrer">{v.title}</a>
                  </strong>
                  <span className="muted">
                    {v.platform && `${v.platform} · `}
                    {v.linkedNotes} nota(s) asociada(s)
                    {v.transcript && (
                      <>
                        {' · '}
                        <button type="button" className="link-boton"
                          onClick={() => setAbierto(abierto === v.id ? null : v.id)}>
                          {abierto === v.id ? 'ocultar transcripción' : 'ver transcripción'}
                        </button>
                      </>
                    )}
                  </span>
                  {abierto === v.id && v.transcript && (
                    <p className="transcripcion muted">{v.transcript}</p>
                  )}
                </div>
                <button className="ghost danger" onClick={() => setABorrar(v)}>
                  Eliminar
                </button>
              </li>
            ))}
          </ul>
          {videos.length === 0 && <p className="muted">Aún no hay videos guardados.</p>}
        </section>

        {aBorrar && (
          <ConfirmDialog
            message={`¿Eliminar el video "${aBorrar.title}"?`}
            destructive
            onConfirm={() => borrar(aBorrar)}
            onClose={() => setABorrar(null)}
          />
        )}
      </main>
    </div>
  )
}
