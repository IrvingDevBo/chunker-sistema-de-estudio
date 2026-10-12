import { useState, type ChangeEvent } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { importService, type ImportSummary } from '../services/importService'

/**
 * Round-trip Obsidian → app (PRD §5.9): pega un .md editado en Obsidian o
 * sube varios archivos. La app reconoce la nota por el `id` del frontmatter
 * y cada tarjeta por su marcador ^xxxxxxxx: las tarjetas conservan su
 * progreso de repaso. Política MVP (PRD §5.9): si el contenido difiere,
 * GANA EL .MD — por eso esta pantalla pide confirmación antes de importar.
 */
export function ImportarPage() {
  const [texto, setTexto] = useState('')
  const [archivos, setArchivos] = useState<{ nombre: string; contenido: string }[]>([])
  const [resumen, setResumen] = useState<ImportSummary | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [importando, setImportando] = useState(false)

  async function leerArchivos(e: ChangeEvent<HTMLInputElement>) {
    setError(null)
    const files = Array.from(e.target.files ?? [])
    // FileReader vía File.text(): el navegador lee los .md localmente;
    // al backend solo viaja el CONTENIDO (no hay acceso al vault).
    const leidos = await Promise.all(
      files.map(async (f) => ({ nombre: f.name, contenido: await f.text() })),
    )
    setArchivos(leidos)
  }

  async function importar() {
    const payload = archivos.length > 0
      ? archivos
      : texto.trim()
        ? [{ nombre: 'pegado.md', contenido: texto }]
        : []

    if (payload.length === 0) {
      setError('Pega un .md o selecciona archivos.')
      return
    }

    // Confirmación exigida por la política "gana el .md" (PRD §5.9 MVP).
    if (!window.confirm(
      `Se importarán ${payload.length} archivo(s). Si una nota difiere, ` +
      'la versión del .md REEMPLAZARÁ a la de la app. ¿Continuar?')) return

    setError(null)
    setImportando(true)
    setResumen(null)
    try {
      setResumen(await importService.importMarkdown(payload))
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setImportando(false)
    }
  }

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">📥 Importar desde Obsidian</span>
      </header>

      <main className="content">
        <section className="card">
          <h2>📥 Reimportar notas editadas en Obsidian</h2>
          <p className="muted">
            La nota se reconoce por el <code>id</code> del frontmatter y cada tarjeta por su
            marcador <code>^xxxxxxxx</code> — el progreso de repaso <strong>se conserva</strong>.
            Las tarjetas sin marcador se crean nuevas.
          </p>

          <label>
            Pega aquí el contenido de un .md…
            <textarea
              value={texto}
              onChange={(e) => setTexto(e.target.value)}
              rows={8}
              placeholder={'---\nid: 8f3a1c22-…\ntitulo: "…"\n---\n\n# …'}
              disabled={archivos.length > 0}
            />
          </label>

          <p className="muted centrado-texto">— o —</p>

          <label>
            …o selecciona uno o varios archivos .md
            <input type="file" accept=".md,text/markdown" multiple onChange={leerArchivos} />
          </label>
          {archivos.length > 0 && (
            <p className="muted">
              {archivos.length} archivo(s) listos: {archivos.map((a) => a.nombre).join(', ')}{' '}
              <button type="button" className="link-boton" onClick={() => setArchivos([])}>
                quitar
              </button>
            </p>
          )}

          {error && <p className="error">{error}</p>}

          <button onClick={importar} disabled={importando}>
            {importando ? 'Importando…' : 'Importar'}
          </button>
        </section>

        {resumen && (
          <section className="card">
            <h2>Resultado</h2>
            <p>
              ✍️ {resumen.notasActualizadas} nota(s) actualizada(s) · ➕ {resumen.tarjetasAgregadas}{' '}
              tarjeta(s) nueva(s) · 🔁 {resumen.tarjetasActualizadas} tarjeta(s) actualizada(s)
            </p>
            <ul className="lista-import">
              {resumen.archivos.map((a) => (
                <li key={a.nombre} className={`import-fila estado-${a.estado}`}>
                  <strong>{a.nombre}</strong> — {a.estado}
                  {a.detalle && <span className="muted"> · {a.detalle}</span>}
                  {(a.tarjetasAgregadas > 0 || a.tarjetasActualizadas > 0) && (
                    <span className="muted">
                      {' '}· tarjetas: +{a.tarjetasAgregadas} / ~{a.tarjetasActualizadas}
                    </span>
                  )}
                </li>
              ))}
            </ul>
          </section>
        )}
      </main>
    </div>
  )
}
