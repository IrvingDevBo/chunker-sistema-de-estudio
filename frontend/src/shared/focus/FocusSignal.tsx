import { FocusIcon } from '../icons'

/**
 * QUÉ: señal de enfoque ("energizar"): cabecera teal ESTÁTICA con el microtexto
 * "Recupera de memoria". Se monta SOLO mientras dura la recuperación activa.
 * POR QUÉ: Learning How to Learn (testing effect + atención): marca el momento
 * en que hay que sacar la respuesta de memoria, sin estímulo sostenido ni
 * animación (una señal fija evita la habituación y no distrae). Quien la usa
 * decide cuándo renderizarla; al revelar la respuesta deja de montarse y la
 * pantalla vuelve al tema calmo.
 */
export function FocusSignal() {
  return (
    <div className="focus-signal" role="note">
      <FocusIcon className="icon" aria-hidden="true" /> Recupera de memoria
    </div>
  )
}
