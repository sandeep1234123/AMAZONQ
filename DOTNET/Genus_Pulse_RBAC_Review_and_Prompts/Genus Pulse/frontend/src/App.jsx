import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { useAuthStore } from './store/authStore'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import ChangePasswordPage from './pages/ChangePasswordPage'
import DashboardPage from './pages/DashboardPage'
import ReportPage from './pages/ReportPage'
import HealthPage from './pages/HealthPage'
import LogPage from './pages/LogPage'
import UsersPage from './pages/UsersPage'
import SchedulerPage from './pages/SchedulerPage'
import PerformancePage from './pages/PerformancePage'
import MiConsolePage from './pages/mi/MiConsolePage'
import MeterTrackerPage from './pages/MeterTrackerPage'
import ConsumerSearchPage from './pages/ConsumerSearchPage'

function RequireAuth({ children }) {
  const { token } = useAuthStore()
  return token ? children : <Navigate to="/login" replace />
}

function RequireRole({ children, roles }) {
  const { role } = useAuthStore()
  return roles.includes(role) ? children : <Navigate to="/" replace />
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/change-password" element={<ChangePasswordPage />} />
        <Route path="/" element={<RequireAuth><Layout /></RequireAuth>}>
          <Route index element={<DashboardPage />} />
          <Route path="reports/mco" element={<ReportPage type="mco" title="MCO Integration Report" />} />
          <Route path="reports/nsc" element={<ReportPage type="nsc" title="NSC Integration Report" />} />
          <Route path="reports/initial-master-sync" element={<ReportPage type="initial-master-sync" title="Initial Master Sync Report" />} />
          <Route path="reports/attribute-change" element={<ReportPage type="attribute-change" title="Attribute Change Report" />} />
          <Route path="health" element={<HealthPage />} />
          <Route path="scheduler" element={<SchedulerPage />} />
          <Route path="performance" element={<PerformancePage />} />
          <Route path="audit" element={<LogPage type="audit" title="Audit Logs" />} />
          <Route path="errors" element={<LogPage type="error" title="Error Logs" />} />
          <Route path="users" element={<RequireRole roles={['Administrator']}><UsersPage /></RequireRole>} />
          {/* Phase 3 — Tracker modules */}
          <Route path="meter-tracker" element={<MeterTrackerPage />} />
          <Route path="consumer-search" element={<ConsumerSearchPage />} />
        </Route>
        <Route path="/mi-console" element={<RequireAuth><MiConsolePage /></RequireAuth>} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  )
}
