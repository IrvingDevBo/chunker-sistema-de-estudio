import { useEffect, useRef, type ReactNode } from 'react'

interface Props {
  /** Qué se pregunta (puede llevar énfasis, por eso ReactNode y no solo string). */
  message: ReactNode
  /**
   * Texto del botón que EJECUTA la acción. OBLIGATORIO (spec confirmation-dialog, design D7):
   * sin valor por defecto, TypeScript obliga a nombrar la acción en cada uso y nadie vuelve a
   * un "Confirmar" genérico sin darse cuenta. POR QUÉ: "Confirmar"/"Cancelar" se leen al
   * revés ante "¿Cancelar la sesión?". Regla: el botón seguro NUNCA repite el verbo de la pregunta.
   */
  confirmLabel: string
  /** Texto del botón SEGURO (no ejecuta la acción). Obligatorio por la misma razón. */
  cancelLabel: string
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
  confirmLabel,
  cancelLabel,
  destructive = false,
  onConfirm,
  onClose,
}: Props) {
  const cancelRef = useRef<HTMLButtonElement>(null)

  // Foco inicial en el botón SEGURO (cancelLabel), no en el de confirmar: si el usuario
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
          <button type="button" ref={cancelRef} className="secundario" onClick={onClose}>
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
