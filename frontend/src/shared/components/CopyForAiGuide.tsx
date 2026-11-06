import type { ReactNode } from 'react'
import { useCopyForAi } from './useCopyForAi'
import { CopyIcon, DoneIcon } from '../icons'

/**
 * Lo que se muestra DESPUÉS de copiar: los 4 pasos en orden, el área de pegado de la pantalla (`children`, que se ve
 * siempre) y un desplegable cerrado con el texto exacto copiado. Antes de copiar solo se ven `children` y el error.
 */
export function AiGuideBody({ copiado, error, children }: { copiado: string | null; error: string | null; children?: ReactNode }) {
  return (
    <>
      {error && <p className="error" role="alert">{error}</p>}
      {copiado !== null && (
        <ol className="pasos-ia">
          <li>Abre claude.ai y pega el texto (Ctrl+V).</li>
          <li>Estudia con Claude las tarjetas y escribe tú las respuestas; Claude las verifica.</li>
          <li>Al final, Claude te arma el bloque de tarjetas. Cópialo.</li>
          <li>Pégalo aquí abajo y revisa la vista previa antes de guardar.</li>
        </ol>
      )}
      {children}
      {copiado !== null && (
        <details className="lo-copiado">
          <summary>Ver lo que se copió ({copiado.length} caracteres)</summary>
          <pre>{copiado}</pre>
        </details>
      )}
    </>
  )
}

interface Props {
  /** Arma el texto a copiar (puede pedirlo al servidor). */
  buildText: () => Promise<string> | string
  /** Texto del botón antes de copiar. */
  buttonLabel?: ReactNode
  /** El área propia de la pantalla para pegar el resultado (p. ej. "Actualizar preguntas"). */
  children?: ReactNode
  disabled?: boolean
}

/**
 * Botón "copiar para la IA" + la guía de lo que sigue (D12). Tras copiar con éxito muestra "Copiado ✓", los pasos, el
 * área de pegado y el texto copiado. Se usa en "Revisar con IA" de la ronda, de la nota y del panel de reportadas.
 */
export function CopyForAiGuide({ buildText, buttonLabel = 'Revisar con IA', children, disabled }: Props) {
  const { copiado, error, copiar } = useCopyForAi(buildText)
  return (
    <div className="copiar-para-ia">
      <div className="acciones-nota">
        <button type="button" onClick={copiar} disabled={disabled}>
          {copiado !== null
            ? <><DoneIcon className="icon" aria-hidden="true" /> Copiado ✓</>
            : <><CopyIcon className="icon" aria-hidden="true" /> {buttonLabel}</>}
        </button>
      </div>
      <AiGuideBody copiado={copiado} error={error}>{children}</AiGuideBody>
    </div>
  )
}
