// Casos borde de la visibilidad de la barra global (change polish-ui-and-ux, grupo 4, D1).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { Link, MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AppLayout } from './AppLayout'
import { useHideAppNavigation } from './NavigationVisibilityContext'

vi.mock('../../features/auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))

function PaginaQueOculta() {
  useHideAppNavigation(true)
  return (
    <div>
      <p>Pagina enfocada</p>
      <Link to="/otra">ir a otra</Link>
    </div>
  )
}

function PaginaConInterruptor() {
  const [oculta, setOculta] = useState(false)
  useHideAppNavigation(oculta)
  return <button onClick={() => setOculta((o) => !o)}>alternar</button>
}

function renderEn(ruta: string) {
  return render(
    <MemoryRouter initialEntries={[ruta]}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/enfoque" element={<PaginaQueOculta />} />
          <Route path="/interruptor" element={<PaginaConInterruptor />} />
          <Route path="/otra" element={<p>Pagina normal</p>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

const barra = () => screen.queryByRole('navigation', { name: /principal/i })

describe('visibilidad de la barra global', () => {
  it('se oculta mientras la página lo pide y reaparece al navegar a otra ruta (desmontaje)', async () => {
    renderEn('/enfoque')
    expect(barra()).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('link', { name: /ir a otra/ }))
    expect(screen.getByText('Pagina normal')).toBeInTheDocument()
    expect(barra()).toBeInTheDocument()
  })

  it('alternar el valor del hook oculta y vuelve a mostrar la barra', async () => {
    renderEn('/interruptor')
    expect(barra()).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'alternar' }))
    expect(barra()).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'alternar' }))
    expect(barra()).toBeInTheDocument()
  })

  it('una página que pide ocultar sin AppLayout (test suelto) no lanza', () => {
    function Suelta() {
      useHideAppNavigation(true)
      return <p>suelta</p>
    }
    expect(() => render(<Suelta />)).not.toThrow()
  })
})
