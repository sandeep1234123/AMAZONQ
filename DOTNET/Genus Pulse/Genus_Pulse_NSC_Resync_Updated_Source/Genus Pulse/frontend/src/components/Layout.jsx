import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuthStore } from '../store/authStore'
import { useThemeStore, useTheme, THEMES } from '../store/themeStore'
import { getAllowedMenuSections, MENU_REGISTRY } from '../menuRegistry'
import { miApi } from '../api/miClient'
import { systemApi } from '../api/client'
import {
  LogOut, Zap, Bell, Settings, Sun, Moon, ChevronRight, Sparkles,
  Layers3, GitBranch, CalendarDays, Server
} from 'lucide-react'
import { useEffect, useState } from 'react'

const menuIconColors = {
  dashboard: '#c4b5fd',
  metertracker: '#67e8f9',
  nscresync: '#fbbf24',
  nscubs: '#fb923c',
  meterinventory: '#4ade80',
  reports: '#f472b6',
  bulkupdate: '#67e8f9',
  consumerscheduler: '#a5b4fc',
  users: '#7dd3fc',
  roles: '#f0abfc',
  audit: '#fde047',
  logs: '#86efac'
}

export default function Layout() {
  const { fullName, role, permissions, selectedProfile, logout } = useAuthStore()
  const { themeKey, setTheme, mode, toggleMode } = useThemeStore()
  const theme = useTheme()
  const navigate = useNavigate()
  const location = useLocation()
  const [showThemePicker, setShowThemePicker] = useState(false)
  const [projectName, setProjectName] = useState('MDMS Monitoring')
  const [databaseStatus, setDatabaseStatus] = useState('checking')
  const [versionInfo, setVersionInfo] = useState(null)
  const [versionUnavailable, setVersionUnavailable] = useState(false)

  const allPerms = role === 'Administrator'
    ? [
      'dashboard:read',
      'metertracker:read',
      'nsc:resync:read',
      'nsc:ubs:read',
      'meterinventory:read',
      'reports:read',
      'reports:schedule',
      'bulkupdate:read',
      'audit:read',
      'logs:read',
      'users:read',
      'roles:read'
    ]
    : permissions
  const menuSections = getAllowedMenuSections(allPerms)
  const activeMenu = MENU_REGISTRY
    .filter(item => item.route === '/'
      ? location.pathname === '/'
      : location.pathname.startsWith(item.route))
    .sort((left, right) => right.route.length - left.route.length)[0]
  const activeSection = activeMenu?.section ?? 'Workspace'
  const canReadProjectName = allPerms.includes('metertracker:read')

  useEffect(() => {
    if (!canReadProjectName) return

    let active = true
    miApi.getProjectName()
      .then(name => {
        if (active) setProjectName(name || 'Project name unavailable')
      })
      .catch(() => {
        if (active) setProjectName('Project name unavailable')
      })

    return () => {
      active = false
    }
  }, [canReadProjectName])

  useEffect(() => {
    let active = true
    let timeoutId

    const checkDatabase = async () => {
      try {
        await systemApi.getHealth()
        if (active) setDatabaseStatus('healthy')
      } catch {
        if (active) setDatabaseStatus('unavailable')
      } finally {
        if (active) timeoutId = window.setTimeout(checkDatabase, 30000)
      }
    }

    checkDatabase()
    return () => {
      active = false
      window.clearTimeout(timeoutId)
    }
  }, [])

  useEffect(() => {
    let active = true
    systemApi.getVersion()
      .then(info => {
        if (active) setVersionInfo(info)
      })
      .catch(() => {
        if (active) setVersionUnavailable(true)
      })

    return () => {
      active = false
    }
  }, [])

  const initials = fullName?.split(' ').map(w => w[0]).join('').slice(0, 2).toUpperCase() ?? 'U'
  const connectionLabel = databaseStatus === 'healthy'
    ? 'Live'
    : databaseStatus === 'checking'
      ? 'Checking'
      : 'Offline'
  const connectionColor = databaseStatus === 'healthy'
    ? 'bg-emerald-500'
    : databaseStatus === 'checking'
      ? 'bg-amber-500'
      : 'bg-red-500'

  return (
    <div className="app-shell flex h-screen overflow-hidden" style={{ backgroundColor: 'var(--app-bg)' }}>

      {/* ── Sidebar ── */}
      <aside
        className={`w-64 flex-shrink-0 bg-gradient-to-b ${theme.sidebar} flex flex-col shadow-2xl`}
        style={{ '--nav-accent': theme.primary }}
      >

        {/* Logo */}
        <div className="border-b border-white/10 px-3 py-2.5">
          <div className="flex items-center gap-2.5">
            <div className={`flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-xl bg-gradient-to-br ${theme.gradient} shadow-lg`}>
              <Zap size={17} className="text-white" />
            </div>
            <div>
              <p className="text-white font-bold text-sm leading-tight tracking-tight">Genus Pulse</p>
              <p className="text-white/75 text-[11px] mt-0.5 leading-tight break-words">
                {formatWorkspaceProfile(projectName, selectedProfile)}
              </p>
            </div>
          </div>
        </div>

        {/* Nav */}
        <nav className="sidebar-nav flex flex-1 flex-col gap-2 overflow-y-auto px-2.5 py-3">
          <p className="px-2.5 pb-0.5 text-[9px] font-semibold uppercase tracking-[0.18em] text-white/40">Navigation</p>
          {menuSections.map(section => (
            <section key={section.label} className="sidebar-section">
              <p className="px-2.5 pb-0.5 pt-1 text-[9px] font-semibold uppercase tracking-[0.16em] text-white/45">
                <span className="mr-1.5 inline-block h-1 w-1 rounded-full" style={{ backgroundColor: theme.primary }} />
                {section.label}
              </p>
              <div className="space-y-px">
                {section.items.map(item => (
                  <NavLink key={item.key} to={item.route} end={item.end}
                    title={item.label}
                    className={({ isActive }) =>
                      `sidebar-link ${isActive ? 'sidebar-link-active' : 'sidebar-link-inactive'}`
                    }>
                    <div
                      className="sidebar-icon flex h-6 w-6 flex-shrink-0 items-center justify-center rounded-lg"
                      style={{
                        '--menu-icon-color': menuIconColors[item.key] ?? '#cbd5e1',
                        '--menu-icon-bg': `color-mix(in srgb, ${menuIconColors[item.key] ?? '#cbd5e1'} 15%, transparent)`
                      }}
                    >
                      <item.icon size={13} strokeWidth={2} />
                    </div>
                    <span className="min-w-0 flex-1 whitespace-normal break-words leading-tight" title={item.label}>
                      {item.label}
                    </span>
                  </NavLink>
                ))}
              </div>
            </section>
          ))}
        </nav>

        {/* Theme Picker */}
        <div className="border-t border-white/10 px-2.5 py-1">
          <button
            onClick={() => setShowThemePicker(v => !v)}
            className="w-full flex items-center gap-2 rounded-lg px-2.5 py-1.5 text-[11px] font-medium text-white/65 transition-colors hover:bg-white/10 hover:text-white">
            <Settings size={14} />
            <span>Theme</span>
            <div className="ml-auto flex gap-1">
              {Object.entries(THEMES).slice(0, 3).map(([k, t]) => (
                <div key={k} className={`w-3 h-3 rounded-full bg-gradient-to-br ${t.gradient} ${k === themeKey ? 'ring-1 ring-white' : ''}`} />
              ))}
            </div>
          </button>
          {showThemePicker && (
            <div className="mt-2 p-3 bg-white/10 rounded-xl animate-scale-in">
              <p className="text-white/50 text-xs mb-2 font-medium">Choose theme</p>
              <div className="grid grid-cols-4 gap-2">
                {Object.entries(THEMES).map(([k, t]) => (
                  <button key={k} onClick={() => { setTheme(k); setShowThemePicker(false) }}
                    title={t.name}
                    aria-label={`Use ${t.name} theme`}
                    className={`w-8 h-8 rounded-xl bg-gradient-to-br ${t.gradient} transition-all hover:scale-110 ${k === themeKey ? 'ring-2 ring-white scale-110' : 'opacity-70'}`} />
                ))}
              </div>
              <button
                type="button"
                onClick={toggleMode}
                className="mt-3 w-full flex items-center justify-between gap-2 px-3 py-2 rounded-lg text-white/80 hover:bg-white/10 text-xs"
                aria-label={`Switch to ${mode === 'dark' ? 'light' : 'dark'} mode`}
              >
                <span className="flex items-center gap-2">
                  {mode === 'dark' ? <Sun size={14} /> : <Moon size={14} />}
                  {mode === 'dark' ? 'Light mode' : 'Dark mode'}
                </span>
                <span>{mode === 'dark' ? 'On' : 'Off'}</span>
              </button>
            </div>
          )}
        </div>

        {/* User */}
        <div className="border-t border-white/10 px-2.5 py-1.5">
          <div className="group flex items-center gap-2 rounded-xl px-1.5 py-1 transition-colors hover:bg-white/5">
            <div className={`flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-lg bg-gradient-to-br ${theme.gradient} text-[11px] font-bold text-white shadow-md`}>
              {initials}
            </div>
            <div className="flex-1 min-w-0">
              <p className="text-white text-xs font-semibold truncate">{fullName}</p>
              <p className="text-white/50 text-xs truncate">{role}</p>
            </div>
            <button onClick={() => { logout(); navigate('/login') }}
              className="text-white/40 hover:text-white transition-colors p-1 rounded-lg hover:bg-white/10">
              <LogOut size={14} />
            </button>
          </div>
        </div>
      </aside>

      {/* ── Main ── */}
      <div className="flex-1 flex flex-col overflow-hidden">

        {/* Header */}
        <header className="app-topbar flex flex-shrink-0 items-center justify-between gap-4 px-5 py-3 sm:px-7">
          <div className="flex min-w-0 items-center gap-3">
            <div className="app-topbar-mark hidden h-10 w-10 flex-shrink-0 items-center justify-center rounded-xl text-white sm:flex"
              style={{ background: `linear-gradient(145deg, ${theme.primary}, color-mix(in srgb, ${theme.primary} 66%, #4f46e5))` }}>
              <Sparkles size={18} />
            </div>
            <div className="min-w-0">
              <p className="truncate text-[10px] font-bold uppercase tracking-[0.17em] text-slate-400">
                MDMS Monitoring & Observability
              </p>
              <nav aria-label="Breadcrumb" className="mt-0.5 flex min-w-0 items-center gap-1.5 text-sm">
                <span className="breadcrumb-chip breadcrumb-chip-home">
                  <Layers3 size={11} />
                  Workspace
                </span>
                <ChevronRight size={13} className="shrink-0 text-slate-300" />
                <span
                  className="breadcrumb-chip breadcrumb-chip-section"
                  style={{
                    color: theme.primary,
                    backgroundColor: `color-mix(in srgb, ${theme.primary} 9%, white)`,
                    borderColor: `color-mix(in srgb, ${theme.primary} 18%, white)`
                  }}
                >
                  {activeSection}
                </span>
                <ChevronRight size={13} className="shrink-0 text-slate-300" />
                <span
                  className="breadcrumb-chip breadcrumb-chip-current truncate"
                  style={{
                    color: theme.primary,
                    backgroundColor: `color-mix(in srgb, ${theme.primary} 14%, white)`,
                    borderColor: `color-mix(in srgb, ${theme.primary} 26%, white)`
                  }}
                >
                  <Sparkles size={11} className="shrink-0" />
                  {activeMenu?.label ?? 'Dashboard'}
                </span>
              </nav>
              <p className="mt-0.5 hidden text-[10px] text-slate-400 sm:block">
                {new Date().toLocaleDateString('en-IN', { weekday: 'long', day: '2-digit', month: 'long', year: 'numeric' })}
              </p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <span
              className={`app-health-pill text-xs px-3 py-1.5 rounded-full font-semibold flex items-center gap-1.5 ${databaseStatus === 'unavailable' ? 'app-health-pill-offline' : ''}`}
              style={databaseStatus === 'healthy' ? {
                color: theme.primary,
                backgroundColor: `color-mix(in srgb, ${theme.primary} 10%, white)`,
                borderColor: `color-mix(in srgb, ${theme.primary} 24%, white)`
              } : undefined}
              role="status"
              aria-live="polite"
              aria-label={`Database connection status: ${connectionLabel}`}
              title={databaseStatus === 'healthy'
                ? 'Primary database connected'
                : databaseStatus === 'checking'
                  ? 'Checking primary database connection'
                  : 'API or primary database unavailable'}
            >
              <span className={`w-1.5 h-1.5 rounded-full inline-block ${connectionColor}`} />
              {connectionLabel}
            </span>
            <button aria-label="Notifications" className="relative rounded-xl p-2 text-slate-500 transition hover:bg-slate-100 hover:text-slate-800">
              <Bell size={16} />
              <span className="absolute right-1.5 top-1.5 h-2 w-2 rounded-full bg-rose-500 ring-2 ring-white" />
            </button>
            <div className={`w-8 h-8 bg-gradient-to-br ${theme.gradient} rounded-xl flex items-center justify-center text-white text-xs font-bold shadow-sm`}>
              {initials}
            </div>
          </div>
        </header>

        {/* Content */}
        <main className="app-main flex-1 overflow-auto p-4 animate-fade-in sm:p-6">
          <Outlet context={{ projectName, selectedProfile }} />
        </main>
        <footer className="app-footer flex flex-shrink-0 flex-wrap items-center gap-x-2 gap-y-1.5 px-4 py-2 sm:px-6">
          {versionUnavailable ? (
            <span role="status" className="build-chip build-chip-muted">Version information unavailable</span>
          ) : (
            <>
              <span className="build-chip build-chip-version" aria-label={`Application Version ${versionInfo?.applicationVersion ?? 'Loading'}`}>
                <Layers3 size={11} /> v{versionInfo?.applicationVersion ?? 'Loading…'}
              </span>
              <span className="build-chip build-chip-build" aria-label={`Build Number ${versionInfo?.buildNumber ?? 'Not set'}`}>
                <GitBranch size={11} /> Build {versionInfo?.buildNumber ?? 'Not set'}
              </span>
              <span className="build-chip build-chip-date" aria-label={`Release Date ${formatReleaseDate(versionInfo?.releaseDateUtc)}`}>
                <CalendarDays size={11} /> Released {formatReleaseDate(versionInfo?.releaseDateUtc)}
              </span>
              <span className="build-chip build-chip-environment" aria-label={`Environment ${versionInfo?.environment ?? 'Loading'}`}>
                <Server size={11} /> {versionInfo?.environment ?? 'Loading…'}
              </span>
            </>
          )}
        </footer>
      </div>
    </div>
  )
}

function formatReleaseDate(value) {
  if (!value) return 'Not set'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return 'Not set'
  return new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    timeZone: 'UTC'
  }).format(date)
}

function formatWorkspaceProfile(workspaceName, profile) {
  const profileName = profile?.projectName
  const environment = profile?.targetEnvironment
  const context = [profileName, environment].filter(Boolean).join(' · ')
  return context ? `${workspaceName} (${context})` : workspaceName
}
