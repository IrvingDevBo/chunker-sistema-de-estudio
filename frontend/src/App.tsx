import { Navigate, Route, Routes } from 'react-router-dom'
import { ProtectedRoute } from './features/auth/components/ProtectedRoute'
import { LoginPage } from './features/auth/pages/LoginPage'
import { RegisterPage } from './features/auth/pages/RegisterPage'
import { RepasoPage } from './features/cards/pages/RepasoPage'
import { ImportarPage } from './features/importar/pages/ImportarPage'
import { BancosPage } from './features/bancos/pages/BancosPage'
import { MetodologiaPage } from './features/metodologia/pages/MetodologiaPage'
import { PuentePage } from './features/puente/pages/PuentePage'
import { MetricasPage } from './features/metricas/pages/MetricasPage'
import { BibliotecaPage } from './features/notes/pages/BibliotecaPage'
import { PlanificarPage } from './features/plans/pages/PlanificarPage'
import { RondasPage } from './features/rondas/pages/RondasPage'
import { EstudiarPage } from './features/pomodoro/pages/EstudiarPage'
import { AjustesPage } from './features/reminders/pages/AjustesPage'
import { IntercalarPage } from './features/study/pages/IntercalarPage'
import { VideosPage } from './features/videos/pages/VideosPage'
import { DashboardPage } from './features/subjects/pages/DashboardPage'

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
        <Route path="/" element={<DashboardPage />} />
        <Route path="/estudiar" element={<EstudiarPage />} />
        <Route path="/biblioteca" element={<BibliotecaPage />} />
        <Route path="/repaso" element={<RepasoPage />} />
        <Route path="/videos" element={<VideosPage />} />
        <Route path="/importar" element={<ImportarPage />} />
        <Route path="/planificar" element={<PlanificarPage />} />
        <Route path="/ajustes" element={<AjustesPage />} />
        <Route path="/intercalar" element={<IntercalarPage />} />
        <Route path="/rondas" element={<RondasPage />} />
        <Route path="/bancos" element={<BancosPage />} />
        <Route path="/metricas" element={<MetricasPage />} />
        <Route path="/metodologia" element={<MetodologiaPage />} />
        <Route path="/puente" element={<PuentePage />} />
      </Route>

      {/* Cualquier ruta desconocida vuelve al inicio. */}
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
