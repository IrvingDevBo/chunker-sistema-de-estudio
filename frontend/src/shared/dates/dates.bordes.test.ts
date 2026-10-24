import { describe, expect, it } from 'vitest'
import { formatDate, formatDateTime, formatPlanDay, localDateKey } from './dates'

// Casos borde de shared/dates (change polish-ui-and-ux, tarea 1.6). Zona inyectada: nunca se
// depende de la máquina. 'Etc/GMT+4' = UTC-4 fijo; 'Etc/GMT-10' = UTC+10 fijo.
const UTC_MENOS_4 = 'Etc/GMT+4'
const UTC_MAS_10 = 'Etc/GMT-10'

describe('formatDate: bordes', () => {
  it('fin de mes: 1-nov 02:00Z en UTC-4 sigue siendo 31/10', () => {
    expect(formatDate('2026-11-01T02:00:00Z', UTC_MENOS_4)).toBe('31/10/2026')
  })

  it('fin de año: 1-ene 01:00Z en UTC-4 es 31/12 del año anterior', () => {
    expect(formatDate('2027-01-01T01:00:00Z', UTC_MENOS_4)).toBe('31/12/2026')
  })

  it('al este de UTC el día avanza: 23-oct 20:00Z en UTC+10 es 24/10', () => {
    expect(formatDate('2026-10-23T20:00:00Z', UTC_MAS_10)).toBe('24/10/2026')
  })

  it('día bisiesto: 29-feb 01:00Z en UTC-4 es 28/02', () => {
    expect(formatDate('2028-02-29T01:00:00Z', UTC_MENOS_4)).toBe('28/02/2028')
  })

  it('acepta ISO con milisegundos', () => {
    expect(formatDate('2026-10-24T00:30:00.123Z', UTC_MENOS_4)).toBe('23/10/2026')
  })

  it('acepta las 7 cifras decimales que emite .NET', () => {
    expect(formatDate('2026-10-24T00:30:00.1234567Z', UTC_MENOS_4)).toBe('23/10/2026')
  })

  it('acepta un offset explícito en lugar de Z', () => {
    expect(formatDate('2026-10-23T20:30:00-04:00', 'UTC')).toBe('24/10/2026')
  })

  it('medianoche exacta UTC en UTC-4 cae a las 20:00 del día anterior', () => {
    expect(formatDateTime('2026-10-24T00:00:00Z', UTC_MENOS_4)).toMatch(/23\/10\/2026.*20:00/)
  })

  it('un ISO inválido no lanza: devuelve el texto "Invalid Date" del motor (caracterización)', () => {
    expect(() => formatDate('no-es-fecha', 'UTC')).not.toThrow()
    expect(formatDate('no-es-fecha', 'UTC')).toMatch(/invalid/i)
  })
})

describe('formatPlanDay: bordes', () => {
  const hoy = new Date(2025, 9, 23, 23, 59) // jueves 23-oct, casi medianoche

  it('mañana aunque "hoy" sea 23:59 y "mañana" las 00:00', () => {
    expect(formatPlanDay(new Date(2025, 9, 24, 0, 0), hoy)).toBe('mañana, viernes 24 de octubre')
  })

  it('hoy aunque las horas difieran en el extremo del día', () => {
    expect(formatPlanDay(new Date(2025, 9, 23, 0, 0), hoy)).toBe('hoy, jueves 23 de octubre')
  })

  it('pasado mañana no recibe prefijo', () => {
    expect(formatPlanDay(new Date(2025, 9, 25), hoy)).toBe('sábado 25 de octubre')
  })

  it('ayer no recibe prefijo ni dice "mañana"', () => {
    expect(formatPlanDay(new Date(2025, 9, 22), hoy)).toBe('miércoles 22 de octubre')
  })

  it('cruce de mes: 31-oct -> "mañana, sábado 1 de noviembre"', () => {
    expect(formatPlanDay(new Date(2025, 10, 1), new Date(2025, 9, 31, 22, 0))).toBe('mañana, sábado 1 de noviembre')
  })

  it('cruce de año: 31-dic -> "mañana, jueves 1 de enero"', () => {
    expect(formatPlanDay(new Date(2026, 0, 1), new Date(2025, 11, 31, 22, 0))).toBe('mañana, jueves 1 de enero')
  })

  it('otra fecha lejana (otro año) muestra solo el día en lenguaje natural', () => {
    expect(formatPlanDay(new Date(2026, 5, 15), hoy)).toBe('lunes 15 de junio')
  })

  it('no se confunde por el cambio de horario: marzo 8 -> 9 es "mañana"', () => {
    expect(formatPlanDay(new Date(2025, 2, 9), new Date(2025, 2, 8, 23, 0))).toBe('mañana, domingo 9 de marzo')
  })
})

describe('localDateKey: bordes', () => {
  it('rellena con ceros mes y día', () => {
    expect(localDateKey(new Date(2026, 2, 3))).toBe('2026-03-03')
  })

  it('usa el día LOCAL aunque toISOString() diga otro (23:59 local)', () => {
    const d = new Date(2026, 11, 31, 23, 59)
    expect(localDateKey(d)).toBe('2026-12-31')
  })

  it('1 de enero a las 00:00 local', () => {
    expect(localDateKey(new Date(2027, 0, 1, 0, 0))).toBe('2027-01-01')
  })
})
