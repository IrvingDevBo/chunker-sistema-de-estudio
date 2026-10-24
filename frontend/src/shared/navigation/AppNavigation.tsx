import { useState } from 'react'
import { Link, NavLink, matchPath, useLocation } from 'react-router-dom'
import { useAuth } from '../../features/auth/hooks/useAuth'
import { ThemeToggle } from '../theme/ThemeToggle'
import { LibraryIcon, MoreIcon, PracticeIcon, ReviewIcon, StudyIcon } from '../icons'

// Barra de navegación global (spec app-navigation).
// QUÉ: acceso directo a las 4 secciones principales + menú "Más" con las secundarias,
// alternador de tema y cerrar sesión. POR QUÉ: reduce la navegación a un lugar único y
// predecible; las secciones raras no ocupan primer nivel (menos carga visual).

const MAIN_SECTIONS = [
  { to: '/estudiar', Icon: StudyIcon, label: 'Estudiar', also: [] as string[] },
  // "Repasar" es la entrada de la cola de repaso; la sesión en sí vive en /repaso-espaciado.
  { to: '/mezclas', Icon: ReviewIcon, label: 'Repasar', also: ['/repaso-espaciado'] },
  { to: '/practicar', Icon: PracticeIcon, label: 'Practicar', also: [] as string[] },
  { to: '/biblioteca', Icon: LibraryIcon, label: 'Biblioteca', also: [] as string[] },
]

const MORE_SECTIONS = [
  { to: '/bancos', label: 'Bancos' },
  { to: '/metricas', label: 'Métricas' },
  { to: '/planificar', label: 'Planificar' },
  { to: '/intercalar', label: 'Intercalar' },
  { to: '/importar', label: 'Importar' },
  { to: '/videos', label: 'Videos' },
  { to: '/puente', label: 'Puente' },
  { to: '/metodologia', label: 'Metodología' },
  { to: '/ajustes', label: 'Ajustes' },
]

export function AppNavigation() {
  const { user, logout } = useAuth()
  const { pathname } = useLocation()
  const [moreOpen, setMoreOpen] = useState(false)

  // "Más" se marca activa cuando la sección actual vive dentro de su menú.
  const moreActive = MORE_SECTIONS.some((s) => matchPath(s.to, pathname))

  return (
    <header className="topbar">
      <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>

      <nav className="app-nav" aria-label="Navegación principal">
        {MAIN_SECTIONS.map((s) => (
          <NavLink
            key={s.to}
            to={s.to}
            // Activa también en rutas hermanas (p. ej. la sesión de repaso). aria-current
            // + subrayado en CSS: el estado no depende solo del color.
            className={({ isActive }) => (isActive || s.also.some((p) => pathname === p) ? 'activa' : undefined)}
            aria-current={s.also.some((p) => pathname === p) ? 'page' : undefined}
          >
            <s.Icon className="icon" aria-hidden="true" /> {s.label}
          </NavLink>
        ))}

        <div className="app-nav-mas">
          <button
            type="button"
            className={`ghost${moreActive ? ' activa' : ''}`}
            aria-haspopup="true"
            aria-expanded={moreOpen}
            aria-current={moreActive ? 'true' : undefined}
            onClick={() => setMoreOpen((o) => !o)}
          >
            Más <MoreIcon className="icon" aria-hidden="true" />
          </button>
          {moreOpen && (
            <ul className="app-nav-menu">
              {MORE_SECTIONS.map((s) => (
                <li key={s.to}>
                  <NavLink to={s.to} onClick={() => setMoreOpen(false)}>
                    {s.label}
                  </NavLink>
                </li>
              ))}
            </ul>
          )}
        </div>
      </nav>

      <div className="topbar-right">
        <ThemeToggle />
        {user && <span className="muted">Hola, {user.name}</span>}
        <button type="button" className="ghost" onClick={logout}>
          Cerrar sesión
        </button>
      </div>
    </header>
  )
}
