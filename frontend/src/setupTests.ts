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
