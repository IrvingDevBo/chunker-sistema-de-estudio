import { useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { CardUpdateImport } from '../../import/components/CardUpdateImport'
import { tutorReviewService } from '../../import/services/tutorReviewService'
import { CopyIcon, DoneIcon } from '../../../shared/icons'

interface Props {
  subjectId: string
  /** Temas elegidos: con temas, conexión entre ellos; vacío, búsqueda profunda de la materia. */
  topicIds: string[]
}

/**
 * "Crear preguntas de conexión con IA" (spec connection-questions, 8.4): copia el prompt según la
 * selección (conexión entre los temas elegidos, o búsqueda profunda de la materia entera) y monta el
 * importador con contexto connection para pegar el resultado, que crea una nota en el tema de conexiones.
 */
export function ConnectionPrompt({ subjectId, topicIds }: Props) {
  const [copiado, setCopiado] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const deep = topicIds.length === 0

  async function copiar() {
    setError(null)
    try {
      const { prompt } = await tutorReviewService.connectionPrompt(subjectId, deep ? null : topicIds)
      const ok = await copiarAlPortapapeles(prompt)
      if (!ok) {
        setError('No se pudo copiar al portapapeles.')
        return
      }
      setCopiado(true)
      setTimeout(() => setCopiado(false), 2000)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  return (
    <section className="crear-conexiones">
      <button type="button" className="secundario" onClick={copiar}>
        {copiado ? <><DoneIcon className="icon" aria-hidden="true" /> ¡Copiado!</> : <><CopyIcon className="icon" aria-hidden="true" /> Crear preguntas de conexión con IA</>}
      </button>
      <p className="muted">
        {deep
          ? 'Materia entera: búsqueda profunda de escenarios reales con fuentes.'
          : 'Conexión entre los temas elegidos.'}
      </p>
      {error && <p className="error">{error}</p>}

      {/* El resultado se pega aquí: crea una nota nueva en "Conexiones y escenarios". */}
      <CardUpdateImport context={{ kind: 'connection', subjectId, deep }} />
    </section>
  )
}
