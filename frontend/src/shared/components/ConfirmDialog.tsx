import { useEffect, useRef, type ReactNode } from 'react'

interface Props {
  /** Qué se pregunta (puede llevar énfasis, por eso ReactNode y no solo string). */
  message: ReactNode
  confirmLabel?: string
  cancelLabel?: string
  /** La acción borra datos de forma irreversible (spec: distinción visual). */
  destructive?: boolean
  onConfirm: () => void
  /** Se dispara al cancelar, al pulsar Escape y al hacer clic afuera. */
  onClose: () => void
}

/**
 * CONCEPTO (confirmacion-feedback-y-pausa-pomodoro, grupo 1): modal de confirmación
 * IN-APP que reemplaza al `window.confirm` nativo del navegador.
 *
 * POR QUÉ: el diálogo nativo no se puede estilizar (no distingue una acción
 * destructiva de una inocua) ni controlar su foco inicial — ambas cosas son
 * justo lo que evita una confirmación accidental. Reusa el patrón visual ya
 * existente de SubjectPeekModal (backdrop + modal + Escape) en vez de inventar
 * uno nuevo: mismas clases `.peek-backdrop`/`.peek-modal` (design.md, D8).
 */
export function ConfirmDialog({
  message,
  confirmLabel = 'Confirmar',
  cancelLabel = 'Cancelar',
  destructive = false,
  onConfirm,
  onClose,
}: Props) {
  const cancelRef = useRef<HTMLButtonElement>(null)

  // Foco inicial en el botón SEGURO (Cancelar), no en Confirmar: si el usuario
  // confirma por reflejo (Enter/Espacio) sin leer, el reflejo cancela.
  useEffect(() => {
    cancelRef.current?.focus()
  }, [])

  // Escape cierra sin confirmar (mismo patrón que SubjectPeekModal).
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onClose])

  function confirmar() {
    onConfirm()
    onClose()
  }

  return (
    <div className="peek-backdrop" onClick={onClose}>
      <div className="peek-modal" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
        <p>{message}</p>
        <div className="acciones-nota">
          <button type="button" ref={cancelRef} className="ghost" onClick={onClose}>
            {cancelLabel}
          </button>
          {/* Rojo PERSISTENTE (no solo en :hover) cuando la acción borra datos:
              es justo el defecto de `button.ghost.danger` que esta feature corrige. */}
          <button
            type="button"
            className={destructive ? 'boton-destructivo' : undefined}
            onClick={confirmar}
          >
            {confirmLabel}
          </button>
        </div>
      </div>
    </div>
  )
}
