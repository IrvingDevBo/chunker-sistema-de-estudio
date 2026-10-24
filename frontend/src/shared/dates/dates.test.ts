import { describe, expect, it } from 'vitest'
import { formatDate, formatDateTime, formatPlanDay, localDateKey } from './dates'

// Spec date-display (change polish-ui-and-ux, design D2): toda fecha se muestra en
// la hora LOCAL del usuario con un único criterio. Los tests fijan la zona con el
// parámetro `timeZone` para no depender de la máquina que corre la suite.
// 'Etc/GMT+4' es UTC-4 fijo (el signo de las zonas Etc va invertido por convención POSIX).
const UTC_MENOS_4 = 'Etc/GMT+4'

describe('formatDate', () => {
  it('un instante de las 00:30 UTC se muestra con el día ANTERIOR en UTC-4', () => {
    // 24-oct 00:30 UTC = 23-oct 20:30 en UTC-4: la nota se creó el 23 (escenario "Nota creada de noche").
    expect(formatDate('2026-10-24T00:30:00Z', UTC_MENOS_4)).toBe('23/10/2026')
  })

  it('el mismo instante en UTC conserva su día', () => {
    expect(formatDate('2026-10-24T00:30:00Z', 'UTC')).toBe('24/10/2026')
  })
})

describe('formatDateTime', () => {
  it('muestra fecha y hora locales', () => {
    expect(formatDateTime('2026-10-24T00:30:00Z', UTC_MENOS_4)).toMatch(/23\/10\/2026.*20:30/)
  })
})

// Año 2025: el escenario de la spec (jueves 23 de octubre) corresponde a ese calendario.
describe('formatPlanDay', () => {
  it('planificando el día siguiente al jueves 23 de octubre dice "mañana, viernes 24 de octubre"', () => {
    const hoy = new Date(2025, 9, 23, 21, 0)
    const manana = new Date(2025, 9, 24)
    expect(formatPlanDay(manana, hoy)).toBe('mañana, viernes 24 de octubre')
  })

  it('el mismo día dice "hoy, …"', () => {
    const hoy = new Date(2025, 9, 23, 9, 0)
    expect(formatPlanDay(new Date(2025, 9, 23), hoy)).toBe('hoy, jueves 23 de octubre')
  })

  it('otro día muestra solo el día en lenguaje natural', () => {
    const hoy = new Date(2025, 9, 23)
    expect(formatPlanDay(new Date(2025, 9, 27), hoy)).toBe('lunes 27 de octubre')
  })
})

describe('localDateKey', () => {
  it('devuelve AAAA-MM-DD del día LOCAL (no el de toISOString, que es UTC)', () => {
    expect(localDateKey(new Date(2026, 9, 23, 23, 59))).toBe('2026-10-23')
    expect(localDateKey(new Date(2026, 0, 5))).toBe('2026-01-05')
  })
})
