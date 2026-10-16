import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import './index.css'
import App from './App.tsx'
import { ThemeProvider } from './shared/theme/ThemeContext.tsx'
import { AuthProvider } from './features/auth/context/AuthContext.tsx'

/**
 * Punto de entrada. El ORDEN de los providers importa:
 * - BrowserRouter habilita el enrutado por URL (history API).
 * - AuthProvider expone la sesión a TODA la app (incluidas las guardias
 *   de ruta, que necesitan saber si hay usuario).
 * - StrictMode: en desarrollo monta los componentes dos veces para detectar
 *   efectos mal escritos; no existe en producción.
 */
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <ThemeProvider>
        <AuthProvider>
          <App />
        </AuthProvider>
      </ThemeProvider>
    </BrowserRouter>
  </StrictMode>,
)
