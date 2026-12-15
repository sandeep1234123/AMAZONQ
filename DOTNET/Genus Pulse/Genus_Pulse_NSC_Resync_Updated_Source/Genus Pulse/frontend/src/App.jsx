import { useEffect } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { useAuthStore } from './store/authStore'
import { useThemeStore, useTheme } from './store/themeStore'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import ChangePasswordPage from './pages/ChangePasswordPage'
import DashboardPage from './pages/DashboardPage'
import UsersPage from './pages/UsersPage'
import RolesPage from './pages/RolesPage'
import AccessDeniedPage from './pages/AccessDeniedPage'
import NotFoundPage from './pages/NotFoundPage'
import MiConsolePage from './pages/mi/MiConsolePage'
import NscResyncPage from './pages/NscResyncPage'
import NscUbsPage from './pages/NscUbsPage'
import MeterInventoryPage from './pages/MeterInventoryPage'
import ConsumerExceptionReportPage from './pages/ConsumerExceptionReportPage'
import ConsumerSyncSchedulerPage from './pages/ConsumerSyncSchedulerPage'
import AuditLogPage from './pages/AuditLogPage'
import SystemLogsPage from './pages/SystemLogsPage'
import BulkUpdatePage from './pages/BulkUpdatePage'

function getAccentForeground(hex) {
  const channels = hex.match(/[0-9a-f]{2}/gi)?.map(channel => parseInt(channel, 16) / 255)
  if (!channels || channels.length !== 3) return '#ffffff'

  const luminance = channels
    .map(channel => channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4)
    .reduce((sum, channel, index) => sum + channel * [0.2126, 0.7152, 0.0722][index], 0)

  return (1.05 / (luminance + 0.05)) >= ((luminance + 0.05) / 0.05)
    ? '#ffffff'
    : '#0f172a'
}

function RequireAuth({ children }) {
  const { token } = useAuthStore()
  return token ? children : <Navigate to="/login" replace />
}

function RequirePermission({ children, permission }) {
  const { hasPermission } = useAuthStore()
  return hasPermission(permission) ? children : <Navigate to="/access-denied" replace />
}

export default function App() {
  const { themeKey, mode } = useThemeStore()
  const theme = useTheme()

  useEffect(() => {
    const root = document.documentElement
    root.dataset.colorMode = mode
    root.dataset.themeKey = themeKey
    root.style.setProperty('--app-accent', theme.primary)
    root.style.setProperty('--app-accent-hover', theme.primaryHover)
    root.style.setProperty('--app-accent-dim', theme.primaryHover)
    root.style.setProperty('--app-accent-soft', `color-mix(in srgb, ${theme.primary} 12%, transparent)`)
    root.style.setProperty('--app-accent-foreground', getAccentForeground(theme.primary))
  }, [mode, themeKey, theme.primary, theme.primaryHover])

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
          <Route path="nsc-resync" element={<RequirePermission permission="nsc:resync:read"><NscResyncPage /></RequirePermission>} />
          <Route path="users" element={
            <RequirePermission permission="users:read"><UsersPage /></RequirePermission>
          } />
          <Route path="roles" element={
            <RequirePermission permission="roles:read"><RolesPage /></RequirePermission>
          } />
          <Route
  path="nsc-ubs"
  element={
    <RequirePermission permission="nsc:ubs:read">
      <NscUbsPage />
    </RequirePermission>
  }
/>

<Route
  path="meter-inventory"
  element={
    <RequirePermission permission="meterinventory:read">
      <MeterInventoryPage />
    </RequirePermission>
  }
/>
          <Route
            path="reports/consumer-exception"
            element={
              <RequirePermission permission="reports:read">
                <ConsumerExceptionReportPage />
              </RequirePermission>
            }
          />
          <Route
            path="bulk-update"
            element={
              <RequirePermission permission="bulkupdate:read">
                <BulkUpdatePage />
              </RequirePermission>
            }
          />
          <Route
            path="consumer-sync-scheduler"
            element={
              <RequirePermission permission="reports:schedule">
                <ConsumerSyncSchedulerPage />
              </RequirePermission>
            }
          />
          <Route
            path="audit-log"
            element={
              <RequirePermission permission="audit:read">
                <AuditLogPage />
              </RequirePermission>
            }
          />
          <Route
            path="system-logs"
            element={
              <RequirePermission permission="logs:read">
                <SystemLogsPage />
              </RequirePermission>
            }
          />
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Routes>
    </BrowserRouter>
  )
}
