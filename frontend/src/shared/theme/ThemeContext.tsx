import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { resolveInitialTheme, THEME_STORAGE_KEY, type Theme } from './theme'

// Contexto de tema.
// QUÉ: expone el tema actual y un alternador a toda la app, y lo refleja en
// <html data-theme>. POR QUÉ: el script de index.html ya fijó el atributo antes del
// render (anti-flash); acá solo lo leemos/actualizamos y persistimos la elección.

interface ThemeContextValue {
  theme: Theme
  toggleTheme: () => void
}

// Valor por defecto inerte (oscuro, sin efecto): así un componente con <ThemeToggle/> se
// puede renderizar suelto (p. ej. en tests de páginas) sin envolverlo en el provider.
const ThemeContext = createContext<ThemeContextValue>({ theme: 'dark', toggleTheme: () => {} })

function readInitialTheme(): Theme {
  let stored: string | null = null
  try {
    stored = localStorage.getItem(THEME_STORAGE_KEY)
  } catch {
    // localStorage bloqueado (modo privado): se cae al sistema.
  }
  const systemPrefersLight = window.matchMedia?.('(prefers-color-scheme: light)').matches ?? false
  return resolveInitialTheme(stored, systemPrefersLight)
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setTheme] = useState<Theme>(readInitialTheme)

  // Sincroniza el atributo que usa el CSS con el estado de React.
  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme)
  }, [theme])

  const toggleTheme = useCallback(() => {
    setTheme((actual) => {
      const siguiente: Theme = actual === 'light' ? 'dark' : 'light'
      try {
        localStorage.setItem(THEME_STORAGE_KEY, siguiente)
      } catch {
        // Sin persistencia: el cambio vale solo para esta sesión.
      }
      return siguiente
    })
  }, [])

  return <ThemeContext.Provider value={{ theme, toggleTheme }}>{children}</ThemeContext.Provider>
}

export function useTheme(): ThemeContextValue {
  return useContext(ThemeContext)
}
