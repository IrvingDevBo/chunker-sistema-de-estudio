/**
 * CONCEPTO: un ÚNICO punto de verdad para mostrar fechas (spec date-display,
 * change polish-ui-and-ux, design D2). Toda pantalla formatea a través de este
 * módulo, con un solo locale y siempre en la hora LOCAL del usuario.
 *
 * POR QUÉ: antes convivían tres criterios (toLocaleDateString() local,
 * `timeZone: 'UTC'` + 'es-AR' en el tablero, y un formateo manual en el planner).
 * Como el backend enviaba los instantes sin `Z`, cada parche "corregía" el
 * corrimiento a su manera y una misma fecha podía verse con días distintos según
 * la pantalla. Ahora la API marca los instantes en UTC y aquí solo se convierte a
 * la zona local: una nota creada a las 20:30 se ve con SU día, en todas partes.
 *
 * El parámetro opcional `timeZone` existe para los tests (fijan UTC-4 sin
 * depender de la máquina); en la app se omite y vale la zona del navegador.
 */

/** Locale fijado una sola vez: español, formato día/mes/año. */
const LOCALE = 'es'

/** Fecha corta "dd/mm/aaaa" en hora local (p. ej. creación de una nota, próximo repaso). */
export function formatDate(iso: string, timeZone?: string): string {
  return new Date(iso).toLocaleDateString(LOCALE, {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone,
  })
}

/** Fecha y hora "dd/mm/aaaa, hh:mm" en hora local (p. ej. última exportación al vault). */
export function formatDateTime(iso: string, timeZone?: string): string {
  return new Date(iso).toLocaleString(LOCALE, {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZone,
  })
}

/**
 * Día del calendario en lenguaje natural para el planner: "mañana, viernes 24
 * de octubre". POR QUÉ: planificar la noche anterior (LHTL: liberar la memoria
 * de trabajo antes de dormir) se entiende de un vistazo con "mañana, viernes"; un
 * "2026-10-24" obliga a hacer la cuenta y es formato técnico, no humano.
 * Compara DÍAS locales (no instantes): las horas de `date` y `today` no importan.
 */
export function formatPlanDay(date: Date, today: Date): string {
  const weekday = date.toLocaleDateString(LOCALE, { weekday: 'long' })
  const month = date.toLocaleDateString(LOCALE, { month: 'long' })
  const label = `${weekday} ${date.getDate()} de ${month}`
  const diff = localDayNumber(date) - localDayNumber(today)
  if (diff === 0) return `hoy, ${label}`
  if (diff === 1) return `mañana, ${label}`
  return label
}

/**
 * Clave "AAAA-MM-DD" del día LOCAL de `date` (la que espera el backend para un
 * DateOnly, p. ej. el plan de mañana). POR QUÉ no `toISOString()`: trabaja en UTC
 * y, de noche en UTC-4, ya devuelve el día siguiente.
 */
export function localDateKey(date: Date): string {
  const y = date.getFullYear()
  const m = String(date.getMonth() + 1).padStart(2, '0')
  const d = String(date.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

/** Número de día local (para restar días de calendario sin que influya la hora). */
function localDayNumber(date: Date): number {
  return Math.floor(Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()) / 86_400_000)
}

/** Fecha larga en hora local, p. ej. "jueves 12 de noviembre" (pantallas que nombran un día concreto). */
export function formatDateLong(iso: string, timeZone?: string): string {
  return new Date(iso)
    .toLocaleDateString(LOCALE, { weekday: 'long', day: 'numeric', month: 'long', timeZone })
    .replace(',', '')
}
