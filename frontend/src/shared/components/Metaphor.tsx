import { useId, useState } from 'react'
import { TextWithCode } from './TextWithCode'
import { MetaphorIcon } from '../icons'

interface Props {
  /** Texto de la metáfora. Si viene vacío/null, el componente no renderiza nada. */
  texto: string | null | undefined
}

/**
 * CONCEPTO (Fase 7.5): metáfora de la tarjeta, COLAPSADA.
 *
 * FUNDAMENTO PEDAGÓGICO: la analogía ancla una idea nueva a estructuras que ya
 * tienes — es una de las herramientas del curso, y `Note.Metafora` ya la usaba
 * a nivel de nota. Aquí baja a la tarjeta.
 *
 * OJO. Por qué OCULTA tras un clic y solo DESPUÉS de revelar la respuesta: una
 * metáfora visible junto a la pregunta es una PISTA GRATIS. Verla antes de
 * intentar recordar convierte el recuerdo activo en reconocimiento, que es
 * justo lo que el sistema existe para evitar. El componente no decide *cuándo*
 * se monta (eso lo hace cada página, tras revelar): solo garantiza que, aun
 * entonces, siga cerrada hasta que la pidas.
 *
 * Mismo patrón de acordeón accesible que <WhyBox> (useId + aria-expanded).
 */
export function Metaphor({ texto }: Props) {
  const [abierta, setAbierta] = useState(false)
  const panelId = useId()

  if (!texto || texto.trim() === '') return null

  return (
    <div className="metafora">
      <button
        type="button"
        className="metafora-trigger"
        aria-expanded={abierta}
        aria-controls={panelId}
        onClick={() => setAbierta((v) => !v)}
      >
        <MetaphorIcon className="icon" aria-hidden="true" /> {abierta ? 'Ocultar metáfora' : 'Ver metáfora'}
      </button>
      {abierta && (
        <div id={panelId} className="metafora-panel" role="note">
          <TextWithCode texto={texto} />
        </div>
      )}
    </div>
  )
}
