import { useTheme } from './ThemeContext'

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
      {aClaro ? '☀️' : '🌙'}
    </button>
  )
}
