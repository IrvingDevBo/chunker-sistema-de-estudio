import { useTheme } from './ThemeContext'
import { ThemeDarkIcon, ThemeLightIcon } from '../icons'

// Botón alternador de tema, reutilizable en cabeceras.
// QUÉ: cambia entre claro y oscuro. POR QUÉ: la preferencia es del usuario (luz de
// la sala, fatiga visual) y debe poder cambiarse desde cualquier pantalla.
export function ThemeToggle() {
  const { theme, toggleTheme } = useTheme()
  const aClaro = theme === 'dark'
  return (
    <button
      type="button"
      className="ghost theme-toggle"
      onClick={toggleTheme}
      aria-label={aClaro ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro'}
      title={aClaro ? 'Modo claro' : 'Modo oscuro'}
    >
      {/* Decorativo: el botón ya tiene aria-label. */}
      {aClaro ? <ThemeLightIcon className="icon" aria-hidden="true" /> : <ThemeDarkIcon className="icon" aria-hidden="true" />}
    </button>
  )
}
