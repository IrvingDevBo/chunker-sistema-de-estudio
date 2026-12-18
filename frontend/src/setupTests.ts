// Setup global de vitest (change ui-hub-repaso-y-mezclas, tarea 1.1): suma los
// matchers de jest-dom (p.ej. toBeInTheDocument) a `expect` para los tests que
// renderizan componentes con @testing-library/react.
import '@testing-library/jest-dom/vitest'
import { afterEach } from 'vitest'
import { cleanup } from '@testing-library/react'

// Sin esto el DOM de un test queda montado para el siguiente (no usamos
// `test.globals` de vitest, así que el auto-cleanup de Testing Library no se
// registra solo): cada test arrancaría viendo el render del anterior.
afterEach(() => cleanup())

// jsdom no implementa scrollIntoView (los navegadores reales sí). Algunos
// componentes lo llaman dentro de un setTimeout (p. ej. CardsEditor, 60 ms tras
// abrir una tarjeta): en una máquina rápida el test termina y desmonta antes de
// que dispare, pero en una lenta (CI de GitHub) dispara y Vitest lo reporta como
// error no manejado, fallando la corrida aunque todos los tests pasen.
if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => {}
}
