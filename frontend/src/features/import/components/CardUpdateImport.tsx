import { useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import {
  cardUpdatesService,
  type CardUpdateContext,
  type CardUpdatePreview,
} from '../services/cardUpdatesService'

interface Props {
  /** Desde dónde se importa: decide qué pasa con las tarjetas sin marcador. */
  context: CardUpdateContext
  /** Texto inicial (p. ej. al volver de "Revisar con IA" ya pegado). */
  initialText?: string
  /** Se llama tras un guardado exitoso, con el resumen aplicado. */
  onApplied?: (preview: CardUpdatePreview) => void
}

/**
 * Importador "Actualizar preguntas" (spec card-update-import, 5.4): se pega el texto de la revisión
 * con la IA, se ve una vista previa ("N se actualizan, M se crean, K sin cambios" + errores) y, si no
 * hay errores, se confirma. Todo el criterio (marcador global, todo-o-nada) vive en el backend; este
 * componente solo muestra la vista previa y confirma.
 */
export function CardUpdateImport({ context, initialText = '', onApplied }: Props) {
  const [text, setText] = useState(initialText)
  const [preview, setPreview] = useState<CardUpdatePreview | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [trabajando, setTrabajando] = useState(false)

  // Cada cambio del texto invalida la vista previa anterior: no se confirma algo que ya no se ve.
  function cambiarTexto(valor: string) {
    setText(valor)
    setPreview(null)
  }

  async function verVistaPrevia() {
    setError(null)
    setTrabajando(true)
    try {
      setPreview(await cardUpdatesService.preview(text, context))
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setTrabajando(false)
    }
  }

  async function confirmar() {
    setError(null)
    setTrabajando(true)
    try {
      const resultado = await cardUpdatesService.apply(text, context)
      setPreview(resultado)
      if (resultado.errors.length === 0) {
        setText('')
        onApplied?.(resultado)
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setTrabajando(false)
    }
  }

  const hayErrores = (preview?.errors.length ?? 0) > 0

  return (
    <section className="actualizar-preguntas">
      <label>
        Actualizar preguntas
        <textarea
          value={text}
          onChange={(e) => cambiarTexto(e.target.value)}
          rows={8}
          placeholder="Pega aquí el texto que te devolvió la IA (formato ---/=== con su ^marcador)."
        />
      </label>

      <div className="acciones-nota">
        <button type="button" className="secundario" onClick={verVistaPrevia} disabled={trabajando || text.trim().length === 0}>
          Vista previa
        </button>
        <button
          type="button"
          onClick={confirmar}
          disabled={trabajando || preview === null || hayErrores}
          title={hayErrores ? 'Corrige los errores antes de confirmar' : undefined}
        >
          Confirmar
        </button>
      </div>

      {preview && (
        <div className="vista-previa">
          <p>
            {preview.updates} se actualizan, {preview.creates} se crean, {preview.unchanged} sin cambios
          </p>
          {hayErrores && (
            <ul className="error">
              {preview.errors.map((e, i) => (
                <li key={i}>{e}</li>
              ))}
            </ul>
          )}
        </div>
      )}

      {error && <p className="error">{error}</p>}
    </section>
  )
}
