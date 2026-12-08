import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { useAuthStore } from './store/authStore'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import ChangePasswordPage from './pages/ChangePasswordPage'
import DashboardPage from './pages/DashboardPage'
import UsersPage from './pages/UsersPage'
import RolesPage from './pages/RolesPage'
import AccessDeniedPage from './pages/AccessDeniedPage'
import NotFoundPage from './pages/NotFoundPage'
import MiConsolePage from './pages/mi/MiConsolePage'

function RequireAuth({ children }) {
  const { token } = useAuthStore()
  return token ? children : <Navigate to="/login" replace />
}

function RequirePermission({ children, permission }) {
  const { hasPermission } = useAuthStore()
  return hasPermission(permission) ? children : <Navigate to="/access-denied" replace />
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/change-password" element={<ChangePasswordPage />} />
        <Route path="/access-denied" element={<AccessDeniedPage />} />

        <Route path="/" element={<RequireAuth><Layout /></RequireAuth>}>
          <Route index element={
            <RequirePermission permission="dashboard:read"><DashboardPage /></RequirePermission>
          } />
          <Route path="meter-tracker" element={
            <RequirePermission permission="metertracker:read"><MiConsolePage /></RequirePermission>
          } />
          <Route path="users" element={
            <RequirePermission permission="users:read"><UsersPage /></RequirePermission>
          } />
          <Route path="roles" element={
            <RequirePermission permission="roles:read"><RolesPage /></RequirePermission>
          } />
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Routes>
    </BrowserRouter>
  )
}
