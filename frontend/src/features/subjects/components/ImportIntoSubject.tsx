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
  const [abierto, setAbierto] = useState(false)
  const [texto, setTexto] = useState('')
  const [archivo, setArchivo] = useState<{ name: string; content: string } | null>(null)
  const [resumen, setResumen] = useState<CourseImportSummary | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  async function leerArchivo(e: ChangeEvent<HTMLInputElement>) {
    setError(null)
    const file = e.target.files?.[0]
    // File.text() lee local; al backend viaja solo el CONTENIDO.
    setArchivo(file ? { name: file.name, content: await file.text() } : null)
  }

  async function importar() {
    const content = archivo?.content ?? texto
    if (!content.trim()) {
      setError('Pegá el contenido o elegí un archivo .md.')
      return
    }
    setError(null)
    setResumen(null)
    setCargando(true)
    try {
      // El backend responde 200 aun si rechaza: se distingue por `accepted`.
      const r = await importService.importCourse(content, subjectId)
      setResumen(r)
      if (r.accepted) onImported?.()
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setCargando(false)
    }
  }

  return (
    <div className="materia-accesos importar-en-materia">
      <button type="button" className="ghost pequeno" onClick={() => setAbierto(!abierto)}>
        📥 Importar notas y tarjetas
      </button>
      {abierto && (
        <div className="lote-tarjetas">
          <p className="muted">
            Formato de <code>FORMATO-CARGA-IA.md</code>. Todo se agrega a esta materia, sin
            importar el nombre <code>materia:</code> del archivo.
          </p>
          <label>
            Pegá el contenido del .md
            <textarea
              value={texto}
              onChange={(e) => setTexto(e.target.value)}
              rows={6}
              disabled={archivo !== null}
              placeholder={'---\nmateria: …\ntipo: Estudio\nfecha-estudio: 2026-10-13\n---\n\n## Tema: …'}
            />
          </label>
          <label>
            …o elegí un archivo .md
            <input type="file" accept=".md,text/markdown" onChange={leerArchivo} />
          </label>
          {archivo && (
            <p className="muted">
              Archivo listo: {archivo.name}{' '}
              <button type="button" className="link-boton" onClick={() => setArchivo(null)}>
                quitar
              </button>
            </p>
          )}
          {error && <p className="error">{error}</p>}
          <button type="button" onClick={importar} disabled={cargando}>
            {cargando ? 'Importando…' : 'Importar'}
          </button>
          {resumen &&
            (resumen.accepted ? (
              <p>
                🗂️ {resumen.topicsCreated} tema(s) · 📝 {resumen.notesCreated} nota(s) · 🃏{' '}
                {resumen.cardsCreated} tarjeta(s) agregadas a esta materia
              </p>
            ) : (
              <>
                <p className="error">{resumen.rejectionReason}</p>
                <p className="muted">No se creó nada.</p>
              </>
            ))}
        </div>
      )}
    </div>
  )
}
