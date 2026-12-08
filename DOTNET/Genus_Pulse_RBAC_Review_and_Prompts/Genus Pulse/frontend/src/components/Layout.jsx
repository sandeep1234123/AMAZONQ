import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuthStore } from '../store/authStore'
import {
  LayoutDashboard, FileBarChart, Activity, Clock,
  BarChart2, ClipboardList, AlertTriangle, Users,
  LogOut, ChevronRight, Zap, FileText, Gauge,
  Hash, Lock
} from 'lucide-react'

// ── Navigation definition ────────────────────────────────────
// disabled: true  → grayed out, not clickable (other menus per prompt)
// disabled: false → fully active
const NAV = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true, disabled: true },

  { label: 'MI SYNC CONSOLE', type: 'section' },
  { to: '/mi-console', label: 'MI Sync Console', icon: Gauge, disabled: true },

  { label: 'REPORTS', type: 'section' },
  { to: '/reports/mco',                label: 'MCO Integration',    icon: FileBarChart, disabled: true },
  { to: '/reports/nsc',                label: 'NSC Integration',    icon: FileBarChart, disabled: true },
  { to: '/reports/initial-master-sync',label: 'Initial Master Sync',icon: FileText,     disabled: true },
  { to: '/reports/attribute-change',   label: 'Attribute Change',   icon: FileText,     disabled: true },

  { label: 'MONITORING', type: 'section' },
  { to: '/health',      label: 'API Health',  icon: Activity,  disabled: true },
  { to: '/scheduler',   label: 'Scheduler',   icon: Clock,     disabled: true },
  { to: '/performance', label: 'Performance', icon: BarChart2, disabled: true },

  { label: 'LOGS', type: 'section' },
  { to: '/audit',  label: 'Audit Logs', icon: ClipboardList,  disabled: true },
  { to: '/errors', label: 'Error Logs', icon: AlertTriangle,  disabled: true },

  { label: 'ADMIN', type: 'section' },
  { to: '/users', label: 'User Management', icon: Users, disabled: true },

  { label: 'TRACKER', type: 'section' },
  { to: '/meter-tracker',   label: 'Meter Number Tracker',   icon: Hash,  disabled: false },
  { to: '/consumer-search', label: 'Consumer Number Search', icon: Users, disabled: false },
]

export default function Layout() {
  const { fullName, role, logout } = useAuthStore()
  const navigate = useNavigate()

  return (
    <div className="flex h-screen bg-gray-50 overflow-hidden">
      {/* ── Sidebar ─────────────────────────────────────────── */}
      <aside className="w-64 flex-shrink-0 bg-gradient-to-b from-emerald-900 via-emerald-900 to-teal-900 flex flex-col">

        {/* Logo */}
        <div className="px-4 py-5 border-b border-white/10">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 bg-emerald-400 rounded-xl flex items-center justify-center shadow-lg shadow-emerald-400/30 flex-shrink-0">
              <Zap size={18} className="text-emerald-900" />
            </div>
            <div>
              <p className="text-white font-bold text-sm leading-tight">Genus Pulse</p>
              <p className="text-emerald-400 text-xs">MDMS Monitoring</p>
            </div>
          </div>
        </div>

        {/* Nav */}
        <nav className="flex-1 px-3 py-3 overflow-y-auto sidebar-nav space-y-0.5">
          {NAV.map((item, i) => {
            if (item.type === 'section') {
              return (
                <p key={i} className="text-emerald-500 text-xs font-semibold uppercase tracking-widest px-3 pt-4 pb-1.5 first:pt-1">
                  {item.label}
                </p>
              )
            }

            // ── Disabled (other menus) ──────────────────────
            if (item.disabled) {
              return (
                <div key={item.to}
                  className="sidebar-link opacity-35 cursor-not-allowed select-none"
                  title="This module is not active in the current phase">
                  <item.icon size={15} className="flex-shrink-0 text-emerald-300" />
                  <span className="flex-1 truncate text-emerald-200 text-sm">{item.label}</span>
                  <Lock size={11} className="opacity-60 flex-shrink-0 text-emerald-400" />
                </div>
              )
            }

            // ── Active nav link ─────────────────────────────
            return (
              <NavLink key={item.to} to={item.to} end={item.end}
                className={({ isActive }) =>
                  `sidebar-link ${isActive ? 'sidebar-link-active' : 'sidebar-link-inactive'}`
                }>
                <item.icon size={15} className="flex-shrink-0" />
                <span className="flex-1 truncate">{item.label}</span>
                <ChevronRight size={13} className="opacity-30 flex-shrink-0" />
              </NavLink>
            )
          })}
        </nav>

        {/* User footer */}
        <div className="px-3 py-3 border-t border-white/10">
          <div className="flex items-center gap-2.5 px-2 py-2 rounded-xl hover:bg-white/5 transition-colors">
            <div className="w-8 h-8 bg-emerald-500 rounded-full flex items-center justify-center flex-shrink-0 text-white text-xs font-bold">
              {fullName?.[0]?.toUpperCase() ?? 'U'}
            </div>
            <div className="flex-1 min-w-0">
              <p className="text-white text-xs font-semibold truncate">{fullName}</p>
              <p className="text-emerald-400 text-xs truncate">{role}</p>
            </div>
            <button onClick={() => { logout(); navigate('/login') }}
              className="text-emerald-400 hover:text-white transition-colors p-1" title="Sign out">
              <LogOut size={14} />
            </button>
          </div>
        </div>
      </aside>

      {/* ── Main content ─────────────────────────────────────── */}
      <div className="flex-1 flex flex-col overflow-hidden">

        {/* Topbar */}
        <header className="bg-white border-b border-gray-100 px-6 py-3 flex items-center justify-between flex-shrink-0">
          <div className="text-sm text-gray-500 font-medium">
            MDMS Genus Pulse — Monitoring &amp; Observability Platform
          </div>
          <div className="flex items-center gap-3">
            <span className="badge badge-success">● Live</span>
            <span className="text-xs text-gray-400">
              {new Date().toLocaleDateString('en-IN', { weekday: 'short', day: '2-digit', month: 'short', year: 'numeric' })}
            </span>
          </div>
        </header>

        {/* Page content */}
        <main className="flex-1 overflow-auto p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
