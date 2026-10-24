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
    for (const nombre of ['Bancos', 'Métricas', 'Planificar', 'Intercalar', 'Importar', 'Videos', 'Puente', 'Metodología', 'Ajustes']) {
      expect(screen.getByRole('link', { name: new RegExp(nombre) })).toBeInTheDocument()
    }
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

  it('ofrece ir al inicio, alternar el tema y cerrar sesión', async () => {
    renderEn('/bancos')
    await userEvent.click(screen.getByRole('link', { name: /Chunker/ }))
    expect(screen.getByText('Tablero')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /modo (claro|oscuro)/i })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: /Cerrar sesión/ }))
    expect(logout).toHaveBeenCalled()
  })
})
