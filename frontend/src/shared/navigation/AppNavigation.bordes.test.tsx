// Casos borde de la hamburguesa y "Más" (pasada independiente del tester, modo B;
// change polish-header-and-vocabulary, D4).
// QUÉ: cambio de ruta con el menú abierto y Escape con "Más" abierto dentro de la hamburguesa.
// POR QUÉ: dos useDismiss comparten el mismo keydown; hay que saber (y fijar) qué pasa.
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useEffect } from 'react'
import { MemoryRouter, Route, Routes, useNavigate } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AppLayout } from './AppLayout'

vi.mock('../../features/auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'a@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))

// Navega por programa (como el botón "atrás" del navegador), sin pasar por la barra.
function Pagina({ texto }: { texto: string }) {
  const navigate = useNavigate()
  useEffect(() => {
    const ir = (e: Event) => navigate((e as CustomEvent<string>).detail)
    window.addEventListener('ir-a', ir)
    return () => window.removeEventListener('ir-a', ir)
  }, [navigate])
  return <p>{texto}</p>
}

function renderEn(ruta: string) {
  return render(
    <MemoryRouter initialEntries={[ruta]}>
      <Routes>
        <Route element={<AppLayout />}>
          <Route path="/" element={<Pagina texto="Tablero" />} />
          <Route path="/bancos" element={<Pagina texto="Pagina de bancos" />} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

const irA = (ruta: string) => act(() => { window.dispatchEvent(new CustomEvent('ir-a', { detail: ruta })) })

describe('AppNavigation — casos borde', () => {
  it('cambiar de ruta por programa con la hamburguesa abierta la cierra', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    await userEvent.click(burger)
    expect(burger).toHaveAttribute('aria-expanded', 'true')
    irA('/bancos')
    expect(screen.getByText('Pagina de bancos')).toBeInTheDocument()
    expect(burger).toHaveAttribute('aria-expanded', 'false')
  })

  // Al navegar se limpia menuOpenedAt: volver a la ruta de apertura (botón "atrás") no reabre la hamburguesa.
  it('volver a la ruta de apertura tras navegar no reabre la hamburguesa', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    await userEvent.click(burger)
    irA('/bancos')
    irA('/')
    expect(burger).toHaveAttribute('aria-expanded', 'false')
  })

  it('un clic en el botón de menú dos veces lo abre y lo cierra', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    await userEvent.click(burger)
    await userEvent.click(burger)
    expect(burger).toHaveAttribute('aria-expanded', 'false')
  })

  it('con "Más" abierto dentro de la hamburguesa, un Escape cierra AMBOS (comportamiento real)', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    const mas = screen.getByRole('button', { name: /Más/ })
    await userEvent.click(burger)
    await userEvent.click(mas)
    expect(mas).toHaveAttribute('aria-expanded', 'true')
    await userEvent.keyboard('{Escape}')
    expect(mas).toHaveAttribute('aria-expanded', 'false')
    expect(burger).toHaveAttribute('aria-expanded', 'false')
  })

  it('con "Más" abierto, un clic en la hamburguesa (dentro de la barra) cierra "Más" pero no cierra la barra', async () => {
    renderEn('/')
    const burger = screen.getByRole('button', { name: /^Menú$/ })
    const mas = screen.getByRole('button', { name: /Más/ })
    await userEvent.click(mas)
    await userEvent.click(burger)
    expect(mas).toHaveAttribute('aria-expanded', 'false')
    expect(burger).toHaveAttribute('aria-expanded', 'true')
  })

  it('un clic fuera de la barra cierra la hamburguesa y "Más" a la vez', async () => {
    renderEn('/')
    await userEvent.click(screen.getByRole('button', { name: /^Menú$/ }))
    await userEvent.click(screen.getByRole('button', { name: /Más/ }))
    await userEvent.click(screen.getByText('Tablero'))
    expect(screen.getByRole('button', { name: /^Menú$/ })).toHaveAttribute('aria-expanded', 'false')
    expect(screen.getByRole('button', { name: /Más/ })).toHaveAttribute('aria-expanded', 'false')
  })

  // Cambiar de ruta por programa (botón "atrás") también cierra "Más".
  it('cambiar de ruta por programa cierra "Más"', async () => {
    renderEn('/')
    const mas = screen.getByRole('button', { name: /Más/ })
    await userEvent.click(mas)
    irA('/bancos')
    expect(mas).toHaveAttribute('aria-expanded', 'false')
  })
})
