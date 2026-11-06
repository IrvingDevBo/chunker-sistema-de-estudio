import { Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { ProtectedRoute } from './features/auth/components/ProtectedRoute'
import { AppLayout } from './shared/navigation/AppLayout'
import { LoginPage } from './features/auth/pages/LoginPage'
import { RegisterPage } from './features/auth/pages/RegisterPage'
import { ReviewPage } from './features/cards/pages/ReviewPage'
import { ReviewLaunchPage } from './features/review-mixes/pages/ReviewLaunchPage'
import { ImportPage } from './features/import/pages/ImportPage'
import { BanksPage } from './features/banks/pages/BanksPage'
import { MethodologyPage } from './features/methodology/pages/MethodologyPage'
import { BridgePage } from './features/bridge/pages/BridgePage'
import { MetricsPage } from './features/metrics/pages/MetricsPage'
import { LibraryPage } from './features/notes/pages/LibraryPage'
import { PlanPage } from './features/plans/pages/PlanPage'
import { RoundsPage } from './features/rounds/pages/RoundsPage'
import { StudyPage } from './features/pomodoro/pages/StudyPage'
import { SettingsPage } from './features/reminders/pages/SettingsPage'
import { VideosPage } from './features/videos/pages/VideosPage'
import { DashboardPage } from './features/subjects/pages/DashboardPage'
import { SubjectPage } from './features/subjects/pages/SubjectPage'

/**
 * Redirige una ruta que la app usó antes de renombrarse a la que hoy cumple esa
 * función, CONSERVANDO la query (un <Navigate to> estático perdería `?subject=`).
 */
function LegacyRedirect({ to }: { to: string }) {
  const { search } = useLocation()
  return <Navigate to={`${to}${search}`} replace />
}

/**
 * Mapa de rutas de la aplicación. Las públicas (login/register) van sueltas;
 * todo lo privado cuelga de <ProtectedRoute>, que exige sesión activa.
 */
export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />

      <Route element={<ProtectedRoute />}>
        {/* AppLayout: barra de navegación común (app-navigation). Las páginas ya no dibujan cabecera. */}
        <Route element={<AppLayout />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/estudiar" element={<StudyPage />} />
          <Route path="/biblioteca" element={<LibraryPage />} />
          <Route path="/repaso-espaciado" element={<ReviewPage />} />
          <Route path="/mezclas" element={<ReviewLaunchPage />} />
          <Route path="/videos" element={<VideosPage />} />
          <Route path="/importar" element={<ImportPage />} />
          <Route path="/planificar" element={<PlanPage />} />
          <Route path="/ajustes" element={<SettingsPage />} />
          <Route path="/practicar" element={<RoundsPage />} />
          <Route path="/bancos" element={<BanksPage />} />
          <Route path="/metricas" element={<MetricsPage />} />
          <Route path="/metodologia" element={<MethodologyPage />} />
          <Route path="/puente" element={<BridgePage />} />
          <Route path="/materia/:id" element={<SubjectPage />} />
        </Route>
      </Route>

      {/* Rutas renombradas: antes caían en el tablero por el comodín. */}
      <Route path="/repaso" element={<LegacyRedirect to="/mezclas" />} />
      <Route path="/rondas" element={<LegacyRedirect to="/practicar" />} />
      {/* D13: Intercalar se retiró; /practicar ya mezcla 2-3 temas y tiene Turbo. */}
      <Route path="/intercalar" element={<LegacyRedirect to="/practicar" />} />

      {/* Cualquier ruta desconocida vuelve al inicio. */}
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
