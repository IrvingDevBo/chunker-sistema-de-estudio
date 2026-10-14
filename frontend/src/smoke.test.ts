// Smoke test de infraestructura (tarea 0.1).
// Concepto: Vitest descubre archivos *.test.ts y, si no encuentra ninguno,
// sale con código 1. Este test trivial existe solo para que `npm test`
// termine bien mientras no hay tests de features. Lo reemplazan los tests
// de la fase 1 (escritos por el tester).
// Por qué importamos de 'vitest' explícito: el build (tsc -b) no conoce los
// globals de test (describe/it/expect) si no se declaran tipos; el import
// explícito mantiene el tipado limpio.
import { expect, it } from 'vitest'

it('la infraestructura de tests funciona', () => {
  expect(1 + 1).toBe(2)
})
