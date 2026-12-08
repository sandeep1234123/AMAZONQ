import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { dashboardApi } from '../api/client'
import { getAllowedMenus } from '../menuRegistry'
import { useAuthStore } from '../store/authStore'
import { useTheme } from '../store/themeStore'
import {
  TrendingUp, TrendingDown, Activity, CheckCircle2,
  Clock, XCircle, Package, Wrench, RefreshCw, ArrowRight
} from 'lucide-react'

function KpiCard({ label, value, icon: Icon, gradient, delay = 0, total }) {
  const [displayed, setDisplayed] = useState(0)
  const pct = total > 0 ? Math.round((value / total) * 100) : 0

  useEffect(() => {
    if (!value) return
    let start = 0
    const step = Math.ceil(value / 30)
    const timer = setInterval(() => {
      start += step
      if (start >= value) { setDisplayed(value); clearInterval(timer) }
      else setDisplayed(start)
    }, 30)
    return () => clearInterval(timer)
  }, [value])

  return (
    <div className={`kpi-card bg-gradient-to-br ${gradient} animate-fade-in-up`}
      style={{ animationDelay: `${delay}ms` }}>
      {/* decorative circle */}
      <div className="absolute -right-4 -top-4 w-24 h-24 bg-white/10 rounded-full" />
      <div className="absolute -right-2 -bottom-6 w-16 h-16 bg-white/5 rounded-full" />

      <div className="kpi-card-inner">
        <div className="flex items-start justify-between mb-3">
          <div className="w-10 h-10 bg-white/20 rounded-xl flex items-center justify-center backdrop-blur-sm">
            <Icon size={18} className="text-white" />
          </div>
          {total > 0 && (
            <span className="text-white/70 text-xs font-medium bg-white/10 px-2 py-0.5 rounded-full">
              {pct}%
            </span>
          )}
        </div>
        <p className="text-3xl font-bold text-white tracking-tight">{displayed.toLocaleString()}</p>
        <p className="text-white/70 text-xs font-medium mt-1 uppercase tracking-wide">{label}</p>
        {total > 0 && (
          <div className="mt-3 h-1 bg-white/20 rounded-full overflow-hidden">
            <div className="h-full bg-white/60 rounded-full transition-all duration-1000"
              style={{ width: `${pct}%` }} />
          </div>
        )}
      </div>
    </div>
  )
}

function QuickCard({ item, theme, delay }) {
  const navigate = useNavigate()
  return (
    <button onClick={() => navigate(item.route)}
      className={`group card-p text-left hover:shadow-md transition-all duration-200 ${theme.border} hover:-translate-y-0.5 animate-fade-in-up`}
      style={{ animationDelay: `${delay}ms` }}>
      <div className={`w-11 h-11 ${theme.iconBg} rounded-xl flex items-center justify-center mb-4 transition-all duration-200`}>
        <item.icon size={20} className={theme.icon} />
      </div>
      <p className="font-semibold text-gray-800 text-sm">{item.label}</p>
      <p className="text-xs text-gray-400 mt-1">View details</p>
      <div className={`mt-3 flex items-center gap-1 text-xs font-medium ${theme.icon} opacity-0 group-hover:opacity-100 transition-opacity`}>
        Open <ArrowRight size={12} />
      </div>
    </button>
  )
}

function SyncDonut({ synced, pending, failed, total }) {
  if (!total) return null
  const syncedPct  = (synced  / total) * 100
  const pendingPct = (pending / total) * 100
  const failedPct  = (failed  / total) * 100

  const bars = [
    { label: 'Synced',  value: synced,  pct: syncedPct,  color: 'bg-emerald-500' },
    { label: 'Pending', value: pending, pct: pendingPct, color: 'bg-amber-400' },
    { label: 'Failed',  value: failed,  pct: failedPct,  color: 'bg-red-500' },
  ]

  return (
    <div className="card-p h-full">
      <p className="text-sm font-semibold text-gray-700 mb-4">Sync Status Breakdown</p>
      <div className="space-y-4">
        {bars.map(b => (
          <div key={b.label}>
            <div className="flex justify-between text-xs text-gray-500 mb-1.5">
              <span className="font-medium">{b.label}</span>
              <span className="font-semibold text-gray-700">{b.value.toLocaleString()} <span className="text-gray-400 font-normal">({Math.round(b.pct)}%)</span></span>
            </div>
            <div className="h-2.5 bg-gray-100 rounded-full overflow-hidden">
              <div className={`h-full ${b.color} rounded-full transition-all duration-1000`}
                style={{ width: `${b.pct}%` }} />
            </div>
          </div>
        ))}
      </div>
      <div className="mt-6 pt-4 border-t border-gray-100 grid grid-cols-3 gap-2 text-center">
        {bars.map(b => (
          <div key={b.label}>
            <div className={`w-2 h-2 ${b.color} rounded-full mx-auto mb-1`} />
            <p className="text-xs text-gray-400">{b.label}</p>
          </div>
        ))}
      </div>
    </div>
  )
}

function LifecycleCard({ inventory, installed, replaced, total }) {
  if (!total) return null
  const items = [
    { label: 'Inventory', value: inventory, icon: Package,    color: 'text-blue-500',   bg: 'bg-blue-50' },
    { label: 'Installed', value: installed, icon: Wrench,     color: 'text-emerald-500', bg: 'bg-emerald-50' },
    { label: 'Replaced',  value: replaced,  icon: RefreshCw,  color: 'text-amber-500',  bg: 'bg-amber-50' },
  ]
  return (
    <div className="card-p h-full">
      <p className="text-sm font-semibold text-gray-700 mb-4">Lifecycle Distribution</p>
      <div className="space-y-3">
        {items.map(it => (
          <div key={it.label} className="flex items-center gap-3">
            <div className={`w-9 h-9 ${it.bg} rounded-xl flex items-center justify-center flex-shrink-0`}>
              <it.icon size={16} className={it.color} />
            </div>
            <div className="flex-1">
              <div className="flex justify-between text-xs mb-1">
                <span className="font-medium text-gray-700">{it.label}</span>
                <span className="text-gray-500">{it.value?.toLocaleString()}</span>
              </div>
              <div className="h-1.5 bg-gray-100 rounded-full overflow-hidden">
                <div className={`h-full rounded-full transition-all duration-1000 ${it.color.replace('text-', 'bg-')}`}
                  style={{ width: `${total > 0 ? (it.value / total) * 100 : 0}%` }} />
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}

export default function DashboardPage() {
  const { permissions, role } = useAuthStore()
  const theme = useTheme()
  const navigate = useNavigate()
  const [summary, setSummary] = useState(null)
  const [loading, setLoading] = useState(true)

  const allowedMenus = getAllowedMenus(
    role === 'Administrator'
      ? ['dashboard:read', 'metertracker:read', 'users:read', 'roles:read']
      : permissions
  ).filter(m => m.key !== 'dashboard')

  useEffect(() => {
    dashboardApi.getSummary()
      .then(setSummary)
      .catch(() => {})
      .finally(() => setLoading(false))
  }, [])

  const total = summary?.total_installations ?? 0

  const kpis = summary ? [
    { label: 'Total',     value: total,                          icon: Activity,      gradient: theme.kpi[0], total: 0 },
    { label: 'Inventory', value: summary.inventory_count ?? 0,  icon: Package,       gradient: theme.kpi[1], total },
    { label: 'Installed', value: summary.installed_count ?? 0,  icon: Wrench,        gradient: theme.kpi[2], total },
    { label: 'Replaced',  value: summary.replaced_count  ?? 0,  icon: RefreshCw,     gradient: theme.kpi[3], total },
    { label: 'Synced',    value: summary.synced_count    ?? 0,  icon: CheckCircle2,  gradient: theme.kpi[4], total },
    { label: 'Pending',   value: summary.pending_count   ?? 0,  icon: Clock,         gradient: theme.kpi[5], total },
    { label: 'Failed',    value: summary.failed_count    ?? 0,  icon: XCircle,       gradient: theme.kpi[6], total },
  ] : []

  const syncHealth = total > 0
    ? Math.round(((summary?.synced_count ?? 0) / total) * 100)
    : 0

  return (
    <div className="space-y-6 animate-fade-in">

      {/* Page header */}
      <div className="flex items-start justify-between">
        <div>
          <h1 className="page-title">Dashboard</h1>
          <p className="page-subtitle">MDMS Meter Installation Overview</p>
        </div>
        <div className="flex items-center gap-2">
          {syncHealth > 0 && (
            <div className="card-p py-2 px-4 flex items-center gap-2">
              {syncHealth >= 70
                ? <TrendingUp size={16} className="text-emerald-500" />
                : <TrendingDown size={16} className="text-red-500" />}
              <span className="text-sm font-semibold text-gray-700">{syncHealth}% Sync Health</span>
            </div>
          )}
        </div>
      </div>

      {/* KPI Grid */}
      {loading ? (
        <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-7 gap-4 stagger">
          {Array.from({ length: 7 }).map((_, i) => (
            <div key={i} className="skeleton h-28 rounded-2xl" />
          ))}
        </div>
      ) : kpis.length > 0 && (
        <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-7 gap-4 stagger">
          {kpis.map((k, i) => (
            <KpiCard key={k.label} {...k} delay={i * 60} />
          ))}
        </div>
      )}

      {/* Charts row */}
      {summary && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 animate-fade-in-up" style={{ animationDelay: '300ms' }}>
          <SyncDonut
            synced={summary.synced_count ?? 0}
            pending={summary.pending_count ?? 0}
            failed={summary.failed_count ?? 0}
            total={total}
          />
          <LifecycleCard
            inventory={summary.inventory_count ?? 0}
            installed={summary.installed_count ?? 0}
            replaced={summary.replaced_count ?? 0}
            total={total}
          />
        </div>
      )}

      {/* Quick Access */}
      {allowedMenus.length > 0 && (
        <div>
          <p className="text-xs font-semibold text-gray-400 uppercase tracking-widest mb-3">Quick Access</p>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 stagger">
            {allowedMenus.map((item, i) => (
              <QuickCard key={item.key} item={item} theme={theme} delay={i * 80} />
            ))}
          </div>
        </div>
      )}
    </div>
  )
}
