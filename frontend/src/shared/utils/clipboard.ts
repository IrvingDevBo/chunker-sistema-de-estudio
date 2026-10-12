/**
 * CONCEPTO: Clipboard API con fallback.
 * navigator.clipboard.writeText es la vía moderna (asíncrona y segura), pero
 * requiere contexto seguro (https o localhost) y a veces permisos. El
 * fallback clásico — textarea oculto + execCommand('copy') — cubre los
 * navegadores/contextos donde falla. El flujo "copiar markdown → pegar en
 * Obsidian" es EL puente del sistema al second brain (PRD §5.6), así que
 * debe funcionar siempre.
 */
export async function copiarAlPortapapeles(texto: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(texto)
    return true
  } catch {
    try {
      const ta = document.createElement('textarea')
      ta.value = texto
      ta.style.position = 'fixed' // sin scroll-jump
      ta.style.opacity = '0'
      document.body.appendChild(ta)
      ta.select()
      const ok = document.execCommand('copy')
      document.body.removeChild(ta)
      return ok
    } catch {
      return false
    }
  }
}
