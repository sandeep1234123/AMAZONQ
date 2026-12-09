import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuthStore } from '../store/authStore'
import { useThemeStore, useTheme, THEMES } from '../store/themeStore'
import { getAllowedMenus } from '../menuRegistry'
import { miApi } from '../api/miClient'
import { systemApi } from '../api/client'
import { LogOut, Zap, Bell, Settings, Sun, Moon } from 'lucide-react'
import { useEffect, useState } from 'react'

export default function Layout() {
  const { fullName, role, permissions, logout } = useAuthStore()
  const { themeKey, setTheme, mode, toggleMode } = useThemeStore()
  const theme = useTheme()
  const navigate = useNavigate()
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
      'audit:read',
      'logs:read',
      'users:read',
      'roles:read'
    ]
    : permissions
  const allowedMenus = getAllowedMenus(allPerms)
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
    <div className="app-shell flex h-screen bg-slate-50 overflow-hidden">

      {/* ── Sidebar ── */}
      <aside className={`w-64 flex-shrink-0 bg-gradient-to-b ${theme.sidebar} flex flex-col shadow-2xl`}>

        {/* Logo */}
        <div className="px-4 py-4 border-b border-white/10">
          <div className="flex items-center gap-3">
            <div className={`w-10 h-10 bg-gradient-to-br ${theme.gradient} rounded-2xl flex items-center justify-center shadow-lg flex-shrink-0`}>
              <Zap size={18} className="text-white" />
            </div>
            <div>
              <p className="text-white font-bold text-base leading-tight tracking-tight">Genus Pulse</p>
              <p className="text-white/75 text-xs mt-0.5 leading-tight break-words">
                {projectName}
              </p>
            </div>
          </div>
        </div>

        {/* Nav */}
        <nav className="flex-1 px-3 py-3 overflow-y-auto sidebar-nav space-y-0.5">
          <p className="text-white/40 text-[11px] font-semibold uppercase tracking-widest px-3 mb-2">Navigation</p>
          {allowedMenus.map(item => (
            <NavLink key={item.key} to={item.route} end={item.end}
              className={({ isActive }) =>
                `sidebar-link ${isActive ? 'sidebar-link-active' : 'sidebar-link-inactive'}`
              }>
              <div className="w-7 h-7 rounded-lg flex items-center justify-center flex-shrink-0 transition-all"
                style={{ background: 'rgba(255,255,255,0.08)' }}>
                <item.icon size={14} strokeWidth={1.8} />
              </div>
              <span className="min-w-0 flex-1 whitespace-normal break-words leading-tight" title={item.label}>
                {item.label}
              </span>
            </NavLink>
          ))}
        </nav>

        {/* Theme Picker */}
        <div className="px-3 pb-2 border-t border-white/10 pt-3">
          <button
            onClick={() => setShowThemePicker(v => !v)}
            className="w-full flex items-center gap-2 px-3 py-2 rounded-xl text-white/60 hover:text-white hover:bg-white/10 transition-all text-xs font-medium">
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
        <div className="px-3 py-3 border-t border-white/10">
          <div className="flex items-center gap-2.5 px-2 py-2 rounded-xl hover:bg-white/5 transition-colors group">
            <div className={`w-9 h-9 bg-gradient-to-br ${theme.gradient} rounded-xl flex items-center justify-center flex-shrink-0 text-white text-xs font-bold shadow-md`}>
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
        <header className="bg-white/80 backdrop-blur-xl border-b border-gray-100 px-6 py-3.5 flex items-center justify-between flex-shrink-0 shadow-sm">
          <div className="flex items-center gap-3">
            <div>
              <p className="text-sm font-semibold text-gray-800">MDMS Monitoring & Observability</p>
              <p className="text-xs text-gray-400">
                {new Date().toLocaleDateString('en-IN', { weekday: 'long', day: '2-digit', month: 'long', year: 'numeric' })}
              </p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <span
              className={`text-xs px-2.5 py-1 rounded-full font-semibold flex items-center gap-1.5 text-white ${connectionColor}`}
              role="status"
              aria-live="polite"
              aria-label={`Database connection status: ${connectionLabel}`}
              title={databaseStatus === 'healthy'
                ? 'Primary database connected'
                : databaseStatus === 'checking'
                  ? 'Checking primary database connection'
                  : 'API or primary database unavailable'}
            >
              <span className="w-1.5 h-1.5 bg-white rounded-full inline-block" />
              {connectionLabel}
            </span>
            <button className="relative p-2 rounded-xl hover:bg-gray-100 transition-colors text-gray-500">
              <Bell size={16} />
              <span className="absolute top-1.5 right-1.5 w-2 h-2 bg-red-500 rounded-full" />
            </button>
            <div className={`w-8 h-8 bg-gradient-to-br ${theme.gradient} rounded-xl flex items-center justify-center text-white text-xs font-bold shadow-sm`}>
              {initials}
            </div>
          </div>
        </header>

        {/* Content */}
        <main className="flex-1 overflow-auto p-6 animate-fade-in">
          <Outlet />
        </main>
        <footer className="flex flex-wrap gap-x-4 gap-y-1 border-t border-gray-100 bg-white px-6 py-2 text-[11px] text-gray-500">
          {versionUnavailable ? (
            <span role="status">Version information unavailable</span>
          ) : (
            <>
              <span>Application Version: {versionInfo?.applicationVersion ?? 'Loading…'}</span>
              <span>Build Number: {versionInfo?.buildNumber ?? 'Not set'}</span>
              <span>Release Date: {formatReleaseDate(versionInfo?.releaseDateUtc)}</span>
              <span>Environment: {versionInfo?.environment ?? 'Loading…'}</span>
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
