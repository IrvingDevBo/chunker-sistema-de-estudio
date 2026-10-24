import { useEffect } from 'react'
import type { Grade } from './types'

/** Tecla -> calificación (spec review-session): 1 Otra vez, 2 Difícil, 3 Bien, 4 Fácil. */
const GRADE_BY_KEY: Record<string, Grade> = {
  '1': 'otraVez',
  '2': 'dificil',
  '3': 'bien',
  '4': 'facil',
}

interface Options {
  revealed: boolean
  onReveal: () => void
  onGrade: (grade: Grade) => void
}

/**
 * QUÉ: atajos de teclado del repaso: Espacio/Enter revelan la respuesta y 1–4
 * califican, solo con la respuesta ya revelada (design D5).
 * POR QUÉ: un repaso de muchas tarjetas se hace sin soltar el teclado; y exigir
 * revelar antes de calificar protege el recuerdo activo (LHTL: primero intentas
 * recordar, luego te autoevalúas), igual que los botones.
 * Se ignora el evento con el foco en un campo de texto (para no robar la
 * escritura) y con Ctrl/Alt/Meta (para no pisar atajos del navegador).
 */
export function useReviewShortcuts({ revealed, onReveal, onGrade }: Options) {
  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      // QUÉ: ignora la repetición automática de una tecla mantenida (D9, spec review-session).
      // POR QUÉ: sin esto, mantener "3" calificaría la tarjeta siguiente sola, sin recordarla.
      if (event.repeat) return
      if (event.ctrlKey || event.altKey || event.metaKey) return

      const target = event.target as HTMLElement | null
      const tag = target?.tagName
      if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || target?.isContentEditable) return

      // QUÉ: con el foco en un enlace/botón (o role=button/link), Enter y Espacio son de ESE
      // elemento: el navegador ya los activa de forma nativa.
      // POR QUÉ: si los interceptáramos, un usuario de teclado no podría navegar (p. ej. el
      // enlace "Biblioteca" de la barra global). Con "Mostrar respuesta" enfocado no se pierde
      // función: su propio click lo revela una sola vez (el hook no lo duplica).
      const role = target?.getAttribute?.('role')
      if (tag === 'A' || tag === 'BUTTON' || tag === 'SUMMARY' || role === 'button' || role === 'link') return

      if (!revealed) {
        if (event.key === ' ' || event.key === 'Enter') {
          // preventDefault: que Espacio no haga scroll ni active el botón enfocado dos veces.
          event.preventDefault()
          onReveal()
        }
        return
      }

      const grade = GRADE_BY_KEY[event.key]
      if (grade) onGrade(grade)
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [revealed, onReveal, onGrade])
}
