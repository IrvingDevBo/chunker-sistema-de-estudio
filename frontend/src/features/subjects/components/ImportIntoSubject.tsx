import { useState, type ChangeEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { importService, type CourseImportSummary } from '../../import/services/importService'

/**
 * QUÉ: importar notas y tarjetas DESDE una materia (formato de FORMATO-CARGA-IA.md:
 * temas > notas > tarjetas `pregunta :: respuesta`). Todo queda en LA MATERIA ACTUAL:
 * se manda su id y el backend ignora el nombre `materia:` del encabezado.
 * POR QUÉ: estando dentro de una materia no tiene sentido que el archivo apunte a
 * otra; reusa la vía de carga en bloque (parser + backdating de fecha-estudio) en vez
 * de duplicarla. Si el formato es inválido se muestra el motivo y no se crea nada.
 */
export function ImportIntoSubject({ subjectId, onImported }: { subjectId: string; onImported?: () => void }) {
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const [attachedFile, setAttachedFile] = useState<{ name: string; content: string } | null>(null)
  const [summary, setSummary] = useState<CourseImportSummary | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  async function readFile(e: ChangeEvent<HTMLInputElement>) {
    setError(null)
    const file = e.target.files?.[0]
    // File.text() lee local; al backend viaja solo el CONTENIDO.
    setAttachedFile(file ? { name: file.name, content: await file.text() } : null)
  }

  async function importNotes() {
    const content = attachedFile?.content ?? text
    if (!content.trim()) {
      setError('Pegá el contenido o elegí un archivo .md.')
      return
    }
    setError(null)
    setSummary(null)
    setLoading(true)
    try {
      // El backend responde 200 aun si rechaza: se distingue por `accepted`.
      const r = await importService.importCourse(content, subjectId)
      setSummary(r)
      if (r.accepted) onImported?.()
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="materia-accesos importar-en-materia">
      <button type="button" className="ghost pequeno" onClick={() => setOpen(!open)}>
        📥 Importar notas y tarjetas
      </button>
      {open && (
        <div className="lote-tarjetas">
          <p className="muted">
            Formato de <code>FORMATO-CARGA-IA.md</code>. Todo se agrega a esta materia, sin
            importar el nombre <code>materia:</code> del archivo.
          </p>
          <label>
            Pegá el contenido del .md
            <textarea
              value={text}
              onChange={(e) => setText(e.target.value)}
              rows={6}
              disabled={attachedFile !== null}
              placeholder={'---\nmateria: …\ntipo: Estudio\nfecha-estudio: 2026-10-13\n---\n\n## Tema: …'}
            />
          </label>
          <label>
            …o elegí un archivo .md
            <input type="file" accept=".md,text/markdown" onChange={readFile} />
          </label>
          {attachedFile && (
            <p className="muted">
              Archivo listo: {attachedFile.name}{' '}
              <button type="button" className="link-boton" onClick={() => setAttachedFile(null)}>
                quitar
              </button>
            </p>
          )}
          {error && <p className="error">{error}</p>}
          <button type="button" onClick={importNotes} disabled={loading}>
            {loading ? 'Importando…' : 'Importar'}
          </button>
          {summary &&
            (summary.accepted ? (
              <p>
                🗂️ {summary.topicsCreated} tema(s) · 📝 {summary.notesCreated} nota(s) · 🃏{' '}
                {summary.cardsCreated} tarjeta(s) agregadas a esta materia
              </p>
            ) : (
              <>
                <p className="error">{summary.rejectionReason}</p>
                <p className="muted">No se creó nada.</p>
              </>
            ))}
        </div>
      )}
    </div>
  )
}
