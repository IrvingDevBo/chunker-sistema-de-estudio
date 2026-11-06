// Spec app-navigation: las rutas renombradas (/repaso, /rondas) redirigen a su
// destino actual conservando la query; una ruta desconocida sigue yendo al tablero.
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Outlet, useLocation } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import App from './App'

// Cada página se reemplaza por un marcador que muestra la ruta + query donde aterrizó.
function Aterrizaje({ nombre }: { nombre: string }) {
  const { pathname, search } = useLocation()
  return <p>{`${nombre}:${pathname}${search}`}</p>
}
function stub(nombre: string) {
  return () => <Aterrizaje nombre={nombre} />
}

vi.mock('./features/auth/components/ProtectedRoute', () => ({ ProtectedRoute: () => <Outlet /> }))
vi.mock('./shared/navigation/AppLayout', () => ({ AppLayout: () => <Outlet /> }))
vi.mock('./features/auth/pages/LoginPage', () => ({ LoginPage: stub('login') }))
vi.mock('./features/auth/pages/RegisterPage', () => ({ RegisterPage: stub('register') }))
vi.mock('./features/cards/pages/ReviewPage', () => ({ ReviewPage: stub('repaso-espaciado') }))
vi.mock('./features/review-mixes/pages/ReviewLaunchPage', () => ({ ReviewLaunchPage: stub('mezclas') }))
vi.mock('./features/import/pages/ImportPage', () => ({ ImportPage: stub('importar') }))
vi.mock('./features/banks/pages/BanksPage', () => ({ BanksPage: stub('bancos') }))
vi.mock('./features/methodology/pages/MethodologyPage', () => ({ MethodologyPage: stub('metodologia') }))
vi.mock('./features/bridge/pages/BridgePage', () => ({ BridgePage: stub('puente') }))
vi.mock('./features/metrics/pages/MetricsPage', () => ({ MetricsPage: stub('metricas') }))
vi.mock('./features/notes/pages/LibraryPage', () => ({ LibraryPage: stub('biblioteca') }))
vi.mock('./features/plans/pages/PlanPage', () => ({ PlanPage: stub('planificar') }))
vi.mock('./features/rounds/pages/RoundsPage', () => ({ RoundsPage: stub('practicar') }))
vi.mock('./features/pomodoro/pages/StudyPage', () => ({ StudyPage: stub('estudiar') }))
vi.mock('./features/reminders/pages/SettingsPage', () => ({ SettingsPage: stub('ajustes') }))
vi.mock('./features/videos/pages/VideosPage', () => ({ VideosPage: stub('videos') }))
vi.mock('./features/subjects/pages/DashboardPage', () => ({ DashboardPage: stub('tablero') }))
vi.mock('./features/subjects/pages/SubjectPage', () => ({ SubjectPage: stub('materia') }))

function abrir(ruta: string) {
  return render(
    <MemoryRouter initialEntries={[ruta]}>
      <App />
    </MemoryRouter>,
  )
}

describe('App — rutas viejas redirigen', () => {
  it('/repaso muestra /mezclas, no el tablero', () => {
    abrir('/repaso')
    expect(screen.getByText('mezclas:/mezclas')).toBeInTheDocument()
  })

  it('/rondas?subject=abc muestra /practicar?subject=abc', () => {
    abrir('/rondas?subject=abc')
    expect(screen.getByText('practicar:/practicar?subject=abc')).toBeInTheDocument()
  })

  // D13 (flujos-diarios-completos): /intercalar se practica en /practicar, que ya mezcla 2-3 temas y tiene Turbo.
  it('/intercalar?x=1 muestra /practicar?x=1', () => {
    abrir('/intercalar?x=1')
    expect(screen.getByText('practicar:/practicar?x=1')).toBeInTheDocument()
  })

  it('una ruta inexistente sigue yendo al tablero', () => {
    abrir('/nunca-existio')
    expect(screen.getByText('tablero:/')).toBeInTheDocument()
  })
})
