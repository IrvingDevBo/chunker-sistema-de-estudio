// Navegación global (spec app-navigation): la barra común de las páginas autenticadas.
// Por qué se mockea useAuth: la barra solo necesita el nombre y logout, no una sesión real.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AppLayout } from './AppLayout'

const logout = vi.fn()
vi.mock('../../features/auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout }),
}))

function renderEn(ruta: string) {
  return render(
    <MemoryRouter initialEntries={[ruta]}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/" element={<p>Tablero</p>} />
          <Route path="/bancos" element={<p>Pagina de bancos</p>} />
          <Route path="/metricas" element={<p>Pagina de metricas</p>} />
          <Route path="/biblioteca" element={<p>Pagina de biblioteca</p>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

describe('AppNavigation', () => {
  it('muestra Estudiar, Repasar, Practicar y Biblioteca en una página secundaria', () => {
    renderEn('/bancos')
    const nav = screen.getByRole('navigation', { name: /principal/i })
    for (const nombre of ['Estudiar', 'Repasar', 'Practicar', 'Biblioteca']) {
      expect(within(nav).getByRole('link', { name: new RegExp(nombre) })).toBeInTheDocument()
    }
    expect(screen.getByText('Pagina de bancos')).toBeInTheDocument()
  })

  it('el menú "Más" lleva a Métricas', async () => {
    renderEn('/bancos')
    await userEvent.click(screen.getByRole('button', { name: /Más/ }))
    await userEvent.click(screen.getByRole('link', { name: /Métricas/ }))
    expect(screen.getByText('Pagina de metricas')).toBeInTheDocument()
  })

  it('el menú "Más" ofrece todas las secciones secundarias', async () => {
    renderEn('/')
    await userEvent.click(screen.getByRole('button', { name: /Más/ }))
    for (const nombre of ['Bancos', 'Métricas', 'Planificar', 'Importar', 'Videos', 'Puente', 'Metodología', 'Ajustes']) {
      expect(screen.getByRole('link', { name: new RegExp(nombre) })).toBeInTheDocument()
    }
  })

  // D13/D14 (flujos-diarios-completos): "Más" agrupa sus secciones bajo encabezados y ya no incluye Intercalar.
  it('el menú "Más" agrupa las secciones en Contenido, Seguimiento y Sistema, sin Intercalar', async () => {
    renderEn('/')
    await userEvent.click(screen.getByRole('button', { name: /Más/ }))

    const esperado: Record<string, string[]> = {
      Contenido: ['Bancos', 'Importar', 'Videos'],
      Seguimiento: ['Planificar', 'Métricas', 'Puente'],
      Sistema: ['Metodología', 'Ajustes'],
    }
    for (const [encabezado, items] of Object.entries(esperado)) {
      const grupo = screen.getByRole('group', { name: encabezado })
      expect(within(grupo).getByText(encabezado)).toBeInTheDocument()
      expect(within(grupo).getAllByRole('link').map((l) => l.textContent)).toEqual(items)
    }
    expect(screen.queryByRole('link', { name: /Intercalar/ })).toBeNull()
    // El encabezado se ve, pero no es un enlace ni un botón.
    expect(screen.queryByRole('link', { name: 'Contenido' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Contenido' })).toBeNull()
  })

  it('marca la entrada activa (Biblioteca) sin depender solo del color', () => {
    renderEn('/biblioteca')
    expect(screen.getByRole('link', { name: /Biblioteca/ })).toHaveAttribute('aria-current', 'page')
    expect(screen.getByRole('link', { name: /Estudiar/ })).not.toHaveAttribute('aria-current')
    expect(screen.getByRole('button', { name: /Más/ })).not.toHaveAttribute('aria-current')
  })

  it('marca "Más" como activa en una sección secundaria', () => {
    renderEn('/metricas')
    expect(screen.getByRole('button', { name: /Más/ })).toHaveAttribute('aria-current', 'true')
  })

  // QUÉ: el enlace activo del desplegable lleva la clase `activa`. POR QUÉ: el CSS de la columna de
  // luz usa `.app-nav-menu a.activa`; sin esa clase (react-router pone `active` por defecto) la
  // señal visual nunca se aplicaba (hallazgo de visual-polish-post-unify).
  it('el menú "Más" marca con la clase activa solo el enlace de la sección actual', async () => {
    renderEn('/metricas')
    await userEvent.click(screen.getByRole('button', { name: /Más/ }))
    expect(screen.getByRole('link', { name: /Métricas/ })).toHaveClass('activa')
    expect(screen.getByRole('link', { name: /Bancos/ })).not.toHaveClass('activa')
  })

  it('cierra "Más" con Escape y devuelve el foco al botón "Más"', async () => {
    renderEn('/')
    const mas = screen.getByRole('button', { name: /Más/ })
    await userEvent.click(mas)
    expect(mas).toHaveAttribute('aria-expanded', 'true')
    await userEvent.keyboard('{Escape}')
    expect(mas).toHaveAttribute('aria-expanded', 'false')
    expect(screen.queryByRole('link', { name: /Métricas/ })).not.toBeInTheDocument()
    expect(mas).toHaveFocus()
  })

  it('cierra "Más" con clic fuera', async () => {
    renderEn('/')
    await userEvent.click(screen.getByRole('button', { name: /Más/ }))
    await userEvent.click(screen.getByText('Tablero'))
    expect(screen.queryByRole('link', { name: /Métricas/ })).not.toBeInTheDocument()
  })

  // Hamburguesa (D4). En jsdom no hay media query: el botón existe en el DOM y el CSS decide
  // si se ve. Se prueba el estado accesible, el contenido del panel y el cierre.
  it('el botón de menú declara aria-expanded y aria-controls hacia el panel', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    expect(burger).toHaveAttribute('aria-expanded', 'false')
    const panelId = burger.getAttribute('aria-controls')
    expect(panelId).toBeTruthy()
    const panel = document.getElementById(panelId!)!
    expect(panel).toContainElement(screen.getByRole('navigation', { name: /principal/i }))
    expect(panel).toContainElement(screen.getByRole('button', { name: /Cerrar sesión/ }))
    expect(panel).toContainElement(screen.getByRole('button', { name: /modo (claro|oscuro)/i }))
    expect(panel).toContainElement(screen.getByRole('button', { name: /Más/ }))
    await userEvent.click(burger)
    expect(burger).toHaveAttribute('aria-expanded', 'true')
    expect(panel).toHaveClass('topbar-panel--open')
  })

  it('las secciones se renderizan una sola vez (un enlace por sección)', () => {
    renderEn('/')
    expect(screen.getAllByRole('link', { name: /Biblioteca/ })).toHaveLength(1)
  })

  it('elegir una sección cierra el menú', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    await userEvent.click(burger)
    await userEvent.click(screen.getByRole('link', { name: /Biblioteca/ }))
    expect(screen.getByText('Pagina de biblioteca')).toBeInTheDocument()
    expect(burger).toHaveAttribute('aria-expanded', 'false')
  })

  it('el menú se cierra con Escape devolviendo el foco al botón de menú', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    await userEvent.click(burger)
    await userEvent.keyboard('{Escape}')
    expect(burger).toHaveAttribute('aria-expanded', 'false')
    expect(burger).toHaveFocus()
  })

  it('ofrece ir al inicio, alternar el tema y cerrar sesión', async () => {
    renderEn('/bancos')
    await userEvent.click(screen.getByRole('link', { name: /Chunker/ }))
    expect(screen.getByText('Tablero')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /modo (claro|oscuro)/i })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: /Cerrar sesión/ }))
    expect(logout).toHaveBeenCalled()
  })
})
