import { useRef, useState } from 'react'
import { Link, NavLink, matchPath, useLocation } from 'react-router-dom'
import { useAuth } from '../../features/auth/hooks/useAuth'
import { ThemeToggle } from '../theme/ThemeToggle'
import { useDismiss } from './useDismiss'
import { BrandIcon, LibraryIcon, MoreIcon, PracticeIcon, ReviewIcon, StudyIcon } from '../icons'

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

// D14 (flujos-diarios-completos): "Más" agrupa sus secciones bajo encabezados que se ven pero no son enlaces.
const MORE_GROUPS = [
  { heading: 'Contenido', items: [{ to: '/bancos', label: 'Bancos' }, { to: '/importar', label: 'Importar' }, { to: '/videos', label: 'Videos' }] },
  { heading: 'Seguimiento', items: [{ to: '/planificar', label: 'Planificar' }, { to: '/metricas', label: 'Métricas' }, { to: '/puente', label: 'Puente' }] },
  { heading: 'Sistema', items: [{ to: '/metodologia', label: 'Metodología' }, { to: '/ajustes', label: 'Ajustes' }] },
]
const MORE_SECTIONS = MORE_GROUPS.flatMap((g) => g.items)

export function AppNavigation() {
  const { user, logout } = useAuth()
  const { pathname } = useLocation()
  const [moreOpen, setMoreOpen] = useState(false)
  // QUÉ: ruta en la que se abrió "Más". POR QUÉ: permite cerrar el desplegable cuando la ruta
  // cambia (ver el ajuste durante el render más abajo), igual que la hamburguesa.
  const [moreOpenedAt, setMoreOpenedAt] = useState<string | null>(null)
  // Hamburguesa (design D4). QUÉ: guarda la ruta en la que se abrió el menú; está abierto solo
  // mientras la ruta siga siendo esa. POR QUÉ: así cambiar de pathname lo cierra sin un efecto
  // que haga setState (menos renders y sin estados desincronizados).
  const [menuOpenedAt, setMenuOpenedAt] = useState<string | null>(null)
  const menuOpen = menuOpenedAt === pathname
  // QUÉ: patrón "ajustar estado durante el render": si la ruta cambió, se limpian la hamburguesa y
  // "Más". POR QUÉ: sin limpiar menuOpenedAt, volver con "atrás" a la ruta de apertura reabría el
  // menú solo; y cerrar "Más" al cambiar de ruta por programa evita un desplegable huérfano.
  if ((menuOpenedAt !== null && menuOpenedAt !== pathname) || (moreOpen && moreOpenedAt !== pathname)) {
    if (menuOpenedAt !== null && menuOpenedAt !== pathname) setMenuOpenedAt(null)
    if (moreOpen && moreOpenedAt !== pathname) setMoreOpen(false)
  }
  const closeMenu = () => setMenuOpenedAt(null)
  const headerRef = useRef<HTMLElement>(null)
  const moreRef = useRef<HTMLDivElement>(null)
  // F6: el botón que abrió cada menú se pasa explícito, porque Safari no le da foco al hacer clic.
  const burgerRef = useRef<HTMLButtonElement>(null)
  const masRef = useRef<HTMLButtonElement>(null)
  // QUÉ: Escape y clic fuera cierran "Más" y la hamburguesa; Escape devuelve el foco al botón.
  // POR QUÉ: spec "Los menús de la barra se cierran sin elegir" (accesibilidad de teclado).
  useDismiss(moreRef, moreOpen, () => setMoreOpen(false), { triggerRef: masRef })
  useDismiss(headerRef, menuOpen, closeMenu, { triggerRef: burgerRef })

  // "Más" se marca activa cuando la sección actual vive dentro de su menú.
  const moreActive = MORE_SECTIONS.some((s) => matchPath(s.to, pathname))

  return (
    <header className="topbar" ref={headerRef}>
      <Link to="/" className="brand sin-subrayado"><BrandIcon className="brand-icon" aria-hidden="true" /> Chunker</Link>

      {/* Botón de menú: solo visible bajo 768 px (CSS). */}
      <button
        ref={burgerRef}
        type="button"
        className="ghost topbar-burger"
        aria-label="Menú"
        aria-expanded={menuOpen}
        aria-controls="topbar-panel"
        onClick={() => setMenuOpenedAt(menuOpen ? null : pathname)}
      >
        <span aria-hidden="true">☰</span>
      </button>

      {/* QUÉ: contenedor único de secciones + tema + sesión. POR QUÉ: en pantalla ancha CSS lo
          vuelve transparente (display: contents) y en angosta lo reubica como panel; así no se
          duplican enlaces (design D4). */}
      <div id="topbar-panel" className={`topbar-panel${menuOpen ? ' topbar-panel--open' : ''}`}>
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

        <div className="app-nav-mas" ref={moreRef}>
          <button
            ref={masRef}
            type="button"
            className={`ghost${moreActive ? ' activa' : ''}`}
            aria-haspopup="true"
            aria-expanded={moreOpen}
            aria-current={moreActive ? 'true' : undefined}
            onClick={() => { setMoreOpenedAt(pathname); setMoreOpen((o) => !o) }}
          >
            Más <MoreIcon className="icon" aria-hidden="true" />
          </button>
          {moreOpen && (
            <div className="app-nav-menu">
              {MORE_GROUPS.map((g) => (
                <div key={g.heading} role="group" aria-label={g.heading} className="menu-grupo">
                  <p className="menu-grupo-titulo">{g.heading}</p>
                  <ul>
                    {g.items.map((s) => (
                      <li key={s.to}>
                        <NavLink
                          to={s.to}
                          // react-router pondría `active`; el CSS de la columna de luz usa `activa`.
                          className={({ isActive }) => (isActive ? 'activa' : undefined)}
                          onClick={() => setMoreOpen(false)}
                        >
                          {s.label}
                        </NavLink>
                      </li>
                    ))}
                  </ul>
                </div>
              ))}
            </div>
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
      </div>
    </header>
  )
}
