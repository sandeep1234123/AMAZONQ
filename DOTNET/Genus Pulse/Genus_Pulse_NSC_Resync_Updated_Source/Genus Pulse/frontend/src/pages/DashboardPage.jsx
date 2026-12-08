import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { dashboardApi, systemApi } from '../api/client'
import { getAllowedMenus } from '../menuRegistry'
import { useAuthStore } from '../store/authStore'
import { useTheme } from '../store/themeStore'
import {
  TrendingUp, TrendingDown, Activity, CheckCircle2,
  Clock, XCircle, Package, Wrench, ArrowRight, Database, RefreshCw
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

function LifecycleCard({ metrics }) {
  const total = metrics.reduce((sum, item) => sum + (Number(item.totalCount) || 0), 0)
  if (!total) return null
  const colors = [
    { color: 'text-blue-500', bg: 'bg-blue-50' },
    { color: 'text-emerald-500', bg: 'bg-emerald-50' },
    { color: 'text-amber-500', bg: 'bg-amber-50' },
    { color: 'text-violet-500', bg: 'bg-violet-50' },
    { color: 'text-cyan-500', bg: 'bg-cyan-50' },
  ]
  return (
    <div className="card-p h-full">
      <p className="text-sm font-semibold text-gray-700 mb-4">Meter Status Distribution</p>
      <div className="space-y-3">
        {metrics.map((metric, index) => {
          const color = colors[index % colors.length]
          const value = Number(metric.totalCount) || 0
          return (
          <div key={metric.statusName} className="flex items-center gap-3">
            <div className={`w-9 h-9 ${color.bg} rounded-xl flex items-center justify-center flex-shrink-0`}>
              <span className={`text-xs font-bold ${color.color}`}>{metric.displayOrder}</span>
            </div>
            <div className="flex-1">
              <div className="flex justify-between text-xs mb-1">
                <span className="font-medium text-gray-700">{metric.statusName}</span>
                <span className="text-gray-500">{value.toLocaleString()}</span>
              </div>
              <div className="h-1.5 bg-gray-100 rounded-full overflow-hidden">
                <div className={`h-full rounded-full transition-all duration-1000 ${color.color.replace('text-', 'bg-')}`}
                  style={{ width: `${total > 0 ? (value / total) * 100 : 0}%` }} />
              </div>
            </div>
          </div>
          )
        })}
      </div>
    </div>
  )
}

function DatabaseConnectionsCard({ overview, loading, error, onRefresh }) {
  const connectionLabels = {
    Default: 'Application database',
    Consumer: 'Consumer database',
    MDMS: 'MDMS database',
  }
  const statusStyles = {
    connected: 'bg-emerald-50 text-emerald-700',
    unavailable: 'bg-red-50 text-red-700',
    notConfigured: 'bg-amber-50 text-amber-700',
  }
  const statusLabels = {
    connected: 'Connected',
    unavailable: 'Unavailable',
    notConfigured: 'Not configured',
  }

  return (
    <section className="card-p">
      <div className="flex items-start justify-between gap-4 mb-4">
        <div>
          <div className="flex items-center gap-2">
            <Database size={18} className="text-emerald-600" />
            <h2 className="text-sm font-semibold text-gray-800">Database Connections</h2>
          </div>
          <p className="text-xs text-gray-500 mt-1">
            {overview
              ? `${overview.projectName} — ${overview.targetEnvironment}`
              : 'Status for the selected project environment'}
          </p>
        </div>
        <button
          type="button"
          onClick={onRefresh}
          disabled={loading}
          className="inline-flex items-center gap-2 rounded-lg border border-gray-200 px-3 py-2 text-xs font-medium text-gray-600 hover:bg-gray-50 disabled:opacity-50"
        >
          <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
          Refresh
        </button>
      </div>

      {error && (
        <div role="alert" className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700">
          {error}
        </div>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
        {loading && !overview
          ? ['Application database', 'Consumer database', 'MDMS database'].map(label => (
            <div key={label} className="skeleton h-24 rounded-xl" />
          ))
          : (overview?.connections ?? []).map(connection => (
            <div key={connection.connectionKind} className="rounded-xl border border-gray-100 bg-gray-50/70 p-4">
              <p className="text-xs font-medium text-gray-500">
                {connectionLabels[connection.connectionKind] ?? connection.connectionKind}
              </p>
              <span className={`mt-2 inline-flex rounded-full px-2.5 py-1 text-xs font-semibold ${statusStyles[connection.status] ?? statusStyles.unavailable}`}>
                {statusLabels[connection.status] ?? 'Unavailable'}
              </span>
              <p className="mt-2 text-xs text-gray-400">
                {connection.latencyMilliseconds == null
                  ? 'No response time'
                  : `${connection.latencyMilliseconds} ms`}
              </p>
            </div>
          ))}
      </div>
    </section>
  )
}

export default function DashboardPage() {
  const { permissions, role } = useAuthStore()
  const theme = useTheme()
  const navigate = useNavigate()
  const [summary, setSummary] = useState(null)
  const [loading, setLoading] = useState(true)
  const [statusMetrics, setStatusMetrics] = useState([])
  const [statusLoading, setStatusLoading] = useState(true)
  const [error, setError] = useState('')
  const [connectionOverview, setConnectionOverview] = useState(null)
  const [connectionLoading, setConnectionLoading] = useState(false)
  const [connectionError, setConnectionError] = useState('')
  const [connectionRefresh, setConnectionRefresh] = useState(0)

  const allowedMenus = getAllowedMenus(
    role === 'Administrator'
      ? ['dashboard:read', 'metertracker:read', 'users:read', 'roles:read']
      : permissions
  ).filter(m => m.key !== 'dashboard')

  useEffect(() => {
    dashboardApi.getSummary()
      .then(setSummary)
      .catch(() => setError('Unable to load dashboard summary.'))
      .finally(() => setLoading(false))
    dashboardApi.getStatusOverview()
      .then(setStatusMetrics)
      .catch(() => setError('Unable to load meter status overview.'))
      .finally(() => setStatusLoading(false))
  }, [])

  useEffect(() => {
    if (role !== 'Administrator') return undefined

    let active = true
    setConnectionLoading(true)
    setConnectionError('')
    systemApi.getConnections()
      .then(data => {
        if (active) setConnectionOverview(data)
      })
      .catch(() => {
        if (active) setConnectionError('Unable to load database connection status.')
      })
      .finally(() => {
        if (active) setConnectionLoading(false)
      })

    return () => { active = false }
  }, [role, connectionRefresh])

  const statusTotal = statusMetrics.reduce((sum, metric) => sum + (Number(metric.totalCount) || 0), 0)
  const syncTotal = summary?.total_installations ?? 0
  const total = statusTotal || syncTotal

  const kpis = summary ? [
    { label: 'Total',  value: total,                       icon: Activity,     gradient: theme.kpi[0], total: 0 },
    { label: 'Synced', value: summary.synced_count ?? 0,   icon: CheckCircle2, gradient: theme.kpi[4], total: syncTotal },
    { label: 'Pending', value: summary.pending_count ?? 0, icon: Clock,        gradient: theme.kpi[5], total: syncTotal },
    { label: 'Failed', value: summary.failed_count ?? 0,   icon: XCircle,      gradient: theme.kpi[6], total: syncTotal },
  ] : []

  const syncHealth = syncTotal > 0
    ? Math.round(((summary?.synced_count ?? 0) / syncTotal) * 100)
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

      {error && (
        <div role="alert" className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      {role === 'Administrator' && (
        <DatabaseConnectionsCard
          overview={connectionOverview}
          loading={connectionLoading}
          error={connectionError}
          onRefresh={() => setConnectionRefresh(value => value + 1)}
        />
      )}

      {/* KPI Grid */}
      {loading ? (
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 stagger">
          {Array.from({ length: 4 }).map((_, i) => (
            <div key={i} className="skeleton h-28 rounded-2xl" />
          ))}
        </div>
      ) : kpis.length > 0 && (
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 stagger">
          {kpis.map((k, i) => (
            <KpiCard key={k.label} {...k} delay={i * 60} />
          ))}
        </div>
      )}

      {statusLoading ? (
        <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-6 gap-4">
          {Array.from({ length: 5 }).map((_, index) => (
            <div key={index} className="skeleton h-24 rounded-2xl" />
          ))}
        </div>
      ) : statusMetrics.length > 0 && (
        <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-6 gap-4">
          {statusMetrics.map((metric, index) => (
            <KpiCard
              key={metric.statusName}
              label={metric.statusName}
              value={Number(metric.totalCount) || 0}
              icon={index === 0 ? Package : index === 1 ? Wrench : Activity}
              gradient={theme.kpi[index % theme.kpi.length]}
              delay={index * 50}
              total={statusTotal}
            />
          ))}
        </div>
      )}

      {/* Charts row */}
      {(summary || statusMetrics.length > 0) && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 animate-fade-in-up" style={{ animationDelay: '300ms' }}>
          {summary && (
            <SyncDonut
              synced={summary.synced_count ?? 0}
              pending={summary.pending_count ?? 0}
              failed={summary.failed_count ?? 0}
              total={syncTotal}
            />
          )}
          {statusMetrics.length > 0 && <LifecycleCard metrics={statusMetrics} />}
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
