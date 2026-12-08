import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuthStore } from '../store/authStore'
import {
  LayoutDashboard, FileBarChart, Activity, Clock,
  BarChart2, ClipboardList, AlertTriangle, Users,
  LogOut, ChevronRight, Zap, FileText, Gauge
} from 'lucide-react'

const NAV = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true, roles: ['Administrator','Operator','Viewer'] },
  { label: 'MI SYNC CONSOLE', type: 'section' },
  { to: '/mi-console', label: 'MI Sync Console', icon: Gauge, roles: ['Administrator','Operator','Viewer'] },
  { label: 'REPORTS', type: 'section' },
  { to: '/reports/mco', label: 'MCO Integration', icon: FileBarChart, roles: ['Administrator','Operator','Viewer'] },
  { to: '/reports/nsc', label: 'NSC Integration', icon: FileBarChart, roles: ['Administrator','Operator','Viewer'] },
  { to: '/reports/initial-master-sync', label: 'Initial Master Sync', icon: FileText, roles: ['Administrator','Operator','Viewer'] },
  { to: '/reports/attribute-change', label: 'Attribute Change', icon: FileText, roles: ['Administrator','Operator','Viewer'] },
  { label: 'MONITORING', type: 'section' },
  { to: '/health', label: 'API Health', icon: Activity, roles: ['Administrator','Operator','Viewer'] },
  { to: '/scheduler', label: 'Scheduler', icon: Clock, roles: ['Administrator','Operator','Viewer'] },
  { to: '/performance', label: 'Performance', icon: BarChart2, roles: ['Administrator','Operator','Viewer'] },
  { label: 'LOGS', type: 'section' },
  { to: '/audit', label: 'Audit Logs', icon: ClipboardList, roles: ['Administrator','Operator','Viewer'] },
  { to: '/errors', label: 'Error Logs', icon: AlertTriangle, roles: ['Administrator','Operator','Viewer'] },
  { label: 'ADMIN', type: 'section' },
  { to: '/users', label: 'User Management', icon: Users, roles: ['Administrator'] },
]

export default function Layout() {
  const { fullName, role, logout } = useAuthStore()
  const navigate = useNavigate()

  return (
    <div className="flex h-screen bg-gray-50 overflow-hidden">
      {/* Sidebar */}
      <aside className="w-60 flex-shrink-0 bg-gradient-to-b from-emerald-900 via-emerald-900 to-teal-900 flex flex-col">
        {/* Logo */}
        <div className="px-4 py-5 border-b border-white/10">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 bg-emerald-400 rounded-xl flex items-center justify-center shadow-lg shadow-emerald-400/30 flex-shrink-0">
              <Zap size={18} className="text-emerald-900" />
            </div>
            <div>
              <p className="text-white font-bold text-sm leading-tight">AssetPulse</p>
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
            if (!item.roles.includes(role)) return null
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

        {/* User */}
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
              className="text-emerald-400 hover:text-white transition-colors p-1">
              <LogOut size={14} />
            </button>
          </div>
        </div>
      </aside>

      {/* Main */}
      <div className="flex-1 flex flex-col overflow-hidden">
        {/* Topbar */}
        <header className="bg-white border-b border-gray-100 px-6 py-3 flex items-center justify-between flex-shrink-0">
          <div className="text-sm text-gray-500">
            MDMS Asset Management — Monitoring & Observability Platform
          </div>
          <div className="flex items-center gap-3">
            <span className="badge badge-success">● Live</span>
            <span className="text-xs text-gray-400">{new Date().toLocaleDateString('en-IN', { weekday: 'short', day: '2-digit', month: 'short', year: 'numeric' })}</span>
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
