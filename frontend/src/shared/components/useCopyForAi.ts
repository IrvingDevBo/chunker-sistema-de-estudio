import { useState } from 'react'
import { getApiErrorMessage } from '../api/axiosClient'
import { copiarAlPortapapeles } from '../utils/clipboard'

/**
 * QUÉ: la lógica de "copiar para la IA" (D12, flujos-diarios-completos): arma el texto, lo copia y recuerda lo copiado.
 * Si copiar falla, `copiado` queda en null y se avisa; no hay pasos que mostrar. Se separa para que una pantalla con su
 * propio botón principal (el final del repaso) pueda reutilizarla sin el botón de `CopyForAiGuide`.
 */
export function useCopyForAi(buildText: () => Promise<string> | string) {
  const [copiado, setCopiado] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  async function copiar() {
    setError(null)
    try {
      const texto = await buildText()
      if (!(await copiarAlPortapapeles(texto))) {
        setCopiado(null)
        setError('No se pudo copiar al portapapeles.')
        return
      }
      setCopiado(texto)
    } catch (err) {
      setCopiado(null)
      setError(getApiErrorMessage(err))
    }
  }

  return { copiado, error, copiar }
}
