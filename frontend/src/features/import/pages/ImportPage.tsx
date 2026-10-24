import { useState, type ChangeEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import {
  importService,
  type ImportSummary,
  type CourseImportSummary,
} from '../services/importService'
import { AddedIcon, CardsIcon, ImportIcon, NoteIcon, SubjectIcon, TopicsIcon, UpdatedIcon } from '../../../shared/icons'

/**
 * Round-trip Obsidian → app (PRD §5.9): pega un .md editado en Obsidian o
 * sube varios archivos. La app reconoce la nota por el `id` del frontmatter
 * y cada tarjeta por su marcador ^xxxxxxxx: las tarjetas conservan su
 * progreso de repaso. Política MVP (PRD §5.9): si el contenido difiere,
 * GANA EL .MD — por eso esta pantalla pide confirmación antes de importar.
 */
export function ImportPage() {
  const [texto, setTexto] = useState('')
  const [archivos, setArchivos] = useState<{ name: string; content: string }[]>([])
  const [resumen, setResumen] = useState<ImportSummary | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [importando, setImportando] = useState(false)
  // Confirmación in-app antes de importar (política "gana el .md": reemplaza window.confirm).
  const [confirmandoImport, setConfirmandoImport] = useState(false)

  // QUÉ: estado PROPIO de la carga en bloque de un curso, separado del round-trip.
  // POR QUÉ: son dos semánticas distintas (reconciliar notas existentes vs. crear una
  // jerarquía nueva con backdating); mezclar sus estados confundiría al usuario y al
  // render. Cada sección tiene su texto, su archivo, su resumen y su error.
  const [cursoTexto, setCursoTexto] = useState('')
  const [cursoArchivo, setCursoArchivo] = useState<{ name: string; content: string } | null>(null)
  const [cursoResumen, setCursoResumen] = useState<CourseImportSummary | null>(null)
  const [cursoError, setCursoError] = useState<string | null>(null)
  const [cargandoCurso, setCargandoCurso] = useState(false)

  async function leerArchivos(e: ChangeEvent<HTMLInputElement>) {
    setError(null)
    const files = Array.from(e.target.files ?? [])
    // FileReader vía File.text(): el navegador lee los .md localmente;
    // al backend solo viaja el CONTENIDO (no hay acceso al vault).
    const leidos = await Promise.all(
      files.map(async (f) => ({ name: f.name, content: await f.text() })),
    )
    setArchivos(leidos)
  }

  // Cantidad de archivos que se importarán con el contenido actual (se usa
  // tanto para validar como para el texto del ConfirmDialog).
  const payloadCount = archivos.length > 0 ? archivos.length : texto.trim() ? 1 : 0

  function pedirImportar() {
    if (payloadCount === 0) {
      setError('Pega un .md o selecciona archivos.')
      return
    }

    // Confirmación exigida por la política "gana el .md" (PRD §5.9 MVP).
    setConfirmandoImport(true)
  }

  async function importar() {
    const payload = archivos.length > 0
      ? archivos
      : [{ name: 'pegado.md', content: texto }]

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

  async function leerArchivoCurso(e: ChangeEvent<HTMLInputElement>) {
    setCursoError(null)
    const file = e.target.files?.[0]
    // Un solo archivo de curso (un .md = una materia). File.text() lee local;
    // al backend viaja solo el CONTENIDO.
    setCursoArchivo(file ? { name: file.name, content: await file.text() } : null)
  }

  async function cargarCurso() {
    const content = cursoArchivo?.content ?? cursoTexto
    if (!content.trim()) {
      setCursoError('Pega el .md del curso o selecciona un archivo.')
      return
    }

    setCursoError(null)
    setCargandoCurso(true)
    setCursoResumen(null)
    try {
      // El backend SIEMPRE responde 200: un curso rechazado llega como resumen con
      // rejectionReason, no como error HTTP. Por eso guardamos el resumen igual y
      // dejamos que el render distinga por `accepted`.
      setCursoResumen(await importService.importCourse(content))
    } catch (err) {
      setCursoError(getApiErrorMessage(err))
    } finally {
      setCargandoCurso(false)
    }
  }

  return (
    <div className="page">

      <main className="content width-wide">
        <section className="card">
          <h2><ImportIcon className="icon" aria-hidden="true" /> Reimportar notas editadas en Obsidian</h2>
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
              {archivos.length} archivo(s) listos: {archivos.map((a) => a.name).join(', ')}{' '}
              <button type="button" className="link-boton" onClick={() => setArchivos([])}>
                quitar
              </button>
            </p>
          )}

          {error && <p className="error">{error}</p>}

          <button onClick={pedirImportar} disabled={importando}>
            {importando ? 'Importando…' : 'Importar'}
          </button>

          {confirmandoImport && (
            <ConfirmDialog
              message={
                `Se importarán ${payloadCount} archivo(s). Si una nota difiere, ` +
                'la versión del .md REEMPLAZARÁ a la de la app. ¿Continuar?'
              }
              confirmLabel="Importar y reemplazar"
              cancelLabel="Revisar antes"
              onConfirm={importar}
              onClose={() => setConfirmandoImport(false)}
            />
          )}
        </section>

        {resumen && (
          <section className="card">
            <h2>Resultado</h2>
            <p>
              <NoteIcon className="icon" aria-hidden="true" /> {resumen.notesUpdated} nota(s) actualizada(s) · <AddedIcon className="icon" aria-hidden="true" /> {resumen.cardsAdded}{' '}
              tarjeta(s) nueva(s) · <UpdatedIcon className="icon" aria-hidden="true" /> {resumen.cardsUpdated} tarjeta(s) actualizada(s)
            </p>
            <ul className="lista-import">
              {resumen.files.map((a) => (
                <li key={a.name} className={`import-fila estado-${a.status}`}>
                  <strong>{a.name}</strong> — {a.status}
                  {a.detail && <span className="muted"> · {a.detail}</span>}
                  {(a.cardsAdded > 0 || a.cardsUpdated > 0) && (
                    <span className="muted">
                      {' '}· tarjetas: +{a.cardsAdded} / ~{a.cardsUpdated}
                    </span>
                  )}
                </li>
              ))}
            </ul>
          </section>
        )}

        {/*
          QUÉ: vía de CARGA EN BLOQUE de un curso estudiado offline (backdating).
          POR QUÉ: sección aparte del round-trip porque crea la jerarquía completa
          (materia → tema → nota → tarjeta) a partir de un .md jerárquico y ancla el
          primer repaso a la fecha de estudio; no reconcilia notas existentes.
        */}
        <section className="card">
          <h2><SubjectIcon className="icon" aria-hidden="true" /> Cargar un curso estudiado offline</h2>
          <p className="muted">
            Sube o pega <strong>un</strong> archivo <code>.md</code> con una materia completa
            (temas, notas y tarjetas) siguiendo el formato de <code>FORMATO-CARGA-IA.md</code>.
            Se crea la jerarquía y, si es de tipo <strong>Estudio</strong>, el primer repaso
            queda anclado a la <strong>fecha de estudio</strong> del archivo.
          </p>

          <label>
            Pega aquí el contenido del .md del curso…
            <textarea
              value={cursoTexto}
              onChange={(e) => setCursoTexto(e.target.value)}
              rows={8}
              placeholder={'---\nmateria: …\ntipo: Estudio\nfecha-estudio: 2026-10-13\n---\n\n## Tema: …'}
              disabled={cursoArchivo !== null}
            />
          </label>

          <p className="muted centrado-texto">— o —</p>

          <label>
            …o selecciona un archivo .md
            <input type="file" accept=".md,text/markdown" onChange={leerArchivoCurso} />
          </label>
          {cursoArchivo && (
            <p className="muted">
              Archivo listo: {cursoArchivo.name}{' '}
              <button type="button" className="link-boton" onClick={() => setCursoArchivo(null)}>
                quitar
              </button>
            </p>
          )}

          {cursoError && <p className="error">{cursoError}</p>}

          <button onClick={cargarCurso} disabled={cargandoCurso}>
            {cargandoCurso ? 'Cargando…' : 'Cargar curso'}
          </button>
        </section>

        {cursoResumen && (
          cursoResumen.accepted ? (
            <section className="card">
              <h2>Curso cargado</h2>
              <p>
                <SubjectIcon className="icon" aria-hidden="true" /> Materia <strong>{cursoResumen.subjectName}</strong>{' '}
                ({cursoResumen.subjectReused ? 'materia reutilizada' : 'materia nueva'})
              </p>
              <p>
                <TopicsIcon className="icon" aria-hidden="true" /> {cursoResumen.topicsCreated} tema(s) · <NoteIcon className="icon" aria-hidden="true" /> {cursoResumen.notesCreated} nota(s)
                {' '}· <CardsIcon className="icon" aria-hidden="true" /> {cursoResumen.cardsCreated} tarjeta(s) creadas
              </p>
            </section>
          ) : (
            <section className="card">
              <h2>No se cargó el curso</h2>
              {/* Rechazo: el archivo no se procesó, no se creó NADA. */}
              <p className="error">{cursoResumen.rejectionReason}</p>
              <p className="muted">No se creó ninguna materia, tema, nota ni tarjeta.</p>
            </section>
          )
        )}
      </main>
    </div>
  )
}
