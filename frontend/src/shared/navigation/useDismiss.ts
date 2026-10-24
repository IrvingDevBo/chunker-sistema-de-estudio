import { useEffect, type RefObject } from 'react'

// QUÉ: hook que cierra un menú abierto con Escape o con un pointerdown fuera de `ref`, y
// al cerrar con Escape devuelve el foco al elemento que lo tenía al abrir (el botón).
// POR QUÉ: patrón de accesibilidad de menús desplegables (WAI-ARIA): el teclado no debe
// quedar "perdido" tras cerrar. Un hook compartido evita repetir esto en "Más" y en la
// hamburguesa (design D4). Con clic fuera NO se devuelve el foco: el usuario ya lo movió a
// propósito al elemento que pulsó.
// F6 (spec app-navigation): en Safari un clic NO da foco al botón, así que el "elemento enfocado al
// abrir" sería el body. Por eso el botón que abrió se pasa por `triggerRef`; sin él se cae al
// elemento enfocado, como antes.
export function useDismiss(
  ref: RefObject<HTMLElement | null>,
  open: boolean,
  onClose: () => void,
  opciones: { triggerRef?: RefObject<HTMLElement | null> } = {},
) {
  const { triggerRef } = opciones
  useEffect(() => {
    if (!open) return
    // El botón que abrió: el ref explícito, o el elemento enfocado en el momento de abrir.
    const opener =
      triggerRef?.current ?? (document.activeElement instanceof HTMLElement ? document.activeElement : null)

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key !== 'Escape') return
      onClose()
      opener?.focus()
    }
    const onPointerDown = (e: PointerEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) onClose()
    }

    document.addEventListener('keydown', onKeyDown)
    document.addEventListener('pointerdown', onPointerDown)
    return () => {
      document.removeEventListener('keydown', onKeyDown)
      document.removeEventListener('pointerdown', onPointerDown)
    }
    // onClose suele ser una flecha nueva por render; el efecto solo debe depender de open/ref.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, ref, triggerRef])
}
