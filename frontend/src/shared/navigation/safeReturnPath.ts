/**
 * QUÉ: valida el parámetro `returnTo` (D10, flujos-diarios-completos): devuelve la ruta SOLO si es una ruta interna
 * de la app; en cualquier otro caso (ausente, vacía, URL externa, protocolo relativo, `javascript:`) devuelve el tablero.
 * POR QUÉ: `returnTo` viene de la URL, que cualquiera puede armar; navegar a ciegas a lo que diga permitiría sacar al
 * usuario de la app (redirección abierta). Dos comprobaciones independientes: la forma del texto y el origen resuelto.
 */
export function safeReturnPath(raw: string | null | undefined): string {
  const TABLERO = '/'
  if (typeof raw !== 'string') return TABLERO
  // Debe empezar con una sola barra: "//dominio" es una URL sin esquema y "\" algunos navegadores lo tratan como "/".
  if (!raw.startsWith('/') || raw.startsWith('//') || raw.includes('\\')) return TABLERO
  // Saltos de línea y tabuladores se eliminan al resolver una URL y podrían esconder un "//".
  if ([...raw].some((c) => c.charCodeAt(0) < 32 || c.charCodeAt(0) === 127)) return TABLERO
  try {
    const base = 'http://chunker.local'
    if (new URL(raw, base).origin !== base) return TABLERO
  } catch {
    return TABLERO
  }
  return raw
}
