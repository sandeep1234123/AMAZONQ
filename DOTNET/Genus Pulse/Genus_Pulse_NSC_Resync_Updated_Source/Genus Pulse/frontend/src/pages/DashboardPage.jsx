import { useEffect, useState } from 'react'
import { useNavigate, useOutletContext } from 'react-router-dom'
import {
  Activity,
  ArrowRight,
  Database,
  RefreshCw,
} from 'lucide-react'
import { dashboardApi, systemApi } from '../api/client'
import { getAllowedMenus } from '../menuRegistry'
import { useAuthStore } from '../store/authStore'
import { useTheme } from '../store/themeStore'

const numberFormat = new Intl.NumberFormat()
const lifecycleColors = [
  { stroke: '#10b981', text: 'text-emerald-700', dot: 'bg-emerald-500' },
  { stroke: '#3b82f6', text: 'text-blue-700', dot: 'bg-blue-500' },
  { stroke: '#8b5cf6', text: 'text-violet-700', dot: 'bg-violet-500' },
  { stroke: '#f59e0b', text: 'text-amber-700', dot: 'bg-amber-500' },
  { stroke: '#f43f5e', text: 'text-rose-700', dot: 'bg-rose-500' },
  { stroke: '#06b6d4', text: 'text-cyan-700', dot: 'bg-cyan-500' }
]

function formatStatusLabel(value) {
  return String(value ?? '')
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[_-]+/g, ' ')
    .replace(/\s+/g, ' ')
    .trim()
}

function DatabaseConnectionsCard({ overview, displayName, loading, error, onRefresh }) {
  const connectionLabels = {
    Default: 'Application',
    Consumer: 'Consumer',
    MDMS: 'MDMS'
  }
  const statusStyles = {
    connected: 'bg-emerald-50 text-emerald-700',
    unavailable: 'bg-rose-50 text-rose-700',
    notConfigured: 'bg-amber-50 text-amber-700'
  }
  const statusLabels = {
    connected: 'Connected',
    unavailable: 'Unavailable',
    notConfigured: 'Not configured'
  }

  return (
    <section className="dashboard-panel px-4 py-3">
      <div className="mb-2 flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-2">
          <Database size={15} className="shrink-0" style={{ color: 'var(--app-accent)' }} />
          <h2 className="truncate text-xs font-semibold text-slate-700">Database connections</h2>
          <span className="database-profile-chip hidden truncate sm:inline">
            {displayName || 'Selected environment'}
          </span>
        </div>
        <button
          type="button"
          onClick={onRefresh}
          disabled={loading}
          aria-label="Refresh database connection status"
          className="rounded-lg p-1.5 text-slate-500 transition hover:bg-slate-100 hover:text-slate-800 disabled:opacity-50"
        >
          <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
        </button>
      </div>

      {error && <p role="alert" className="mb-2 text-xs text-rose-700">{error}</p>}

      <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
        {loading && !overview
          ? ['Application', 'Consumer', 'MDMS'].map(label => (
            <div key={label} className="h-10 animate-pulse rounded-lg bg-slate-100" />
          ))
          : (overview?.connections ?? []).map(connection => (
            <div key={connection.connectionKind} className="flex min-w-0 items-center justify-between gap-2 rounded-lg bg-slate-50/80 px-3 py-2">
              <span className="truncate text-xs font-medium text-slate-600">
                {connectionLabels[connection.connectionKind] ?? connection.connectionKind}
              </span>
              <span className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold ${statusStyles[connection.status] ?? statusStyles.unavailable}`}>
                {statusLabels[connection.status] ?? 'Unavailable'}
                {connection.latencyMilliseconds != null ? ` · ${connection.latencyMilliseconds} ms` : ''}
              </span>
            </div>
          ))}
      </div>
    </section>
  )
}

function LifecycleOverview({ items, total, loading, accentColor }) {
  if (loading) {
    return (
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
        {Array.from({ length: 6 }, (_, index) => (
          <div key={index} className="h-[76px] animate-pulse rounded-xl bg-slate-100" />
        ))}
      </div>
    )
  }

  const overviewItems = [
    { label: 'Total', value: total, isTotal: true },
    ...items
  ]

  return (
    <section aria-label="Meter lifecycle overview">
      <div className="mb-2 flex items-center justify-between">
        <div>
          <h2 className="text-sm font-semibold text-slate-800">Meter lifecycle</h2>
          <p className="text-xs text-slate-500">Current asset position by status</p>
        </div>
        <span className="hidden items-center gap-1.5 text-[11px] font-medium text-slate-400 sm:inline-flex">
          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500" />
          Live totals
        </span>
      </div>
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
        {overviewItems.map((item, index) => {
          const colorIndex = item.isTotal ? 0 : (index - 1) % lifecycleColors.length
          const color = lifecycleColors[colorIndex]
          const share = total > 0 ? Math.round((item.value / total) * 100) : 0
          const accentItem = item.isTotal || colorIndex === 0
          return (
            <article
              key={item.label}
              className={`dashboard-lifecycle-tile min-w-0 rounded-xl border px-3 py-2.5 ${
                item.isTotal
                  ? 'bg-white'
                  : 'border-slate-200/80 bg-white'
              }`}
              style={item.isTotal ? {
                borderColor: `color-mix(in srgb, ${accentColor} 28%, white)`,
                backgroundColor: `color-mix(in srgb, ${accentColor} 8%, white)`
              } : undefined}
            >
              <div className="flex items-center justify-between gap-2">
                <p className="truncate text-[11px] font-medium text-slate-500" title={item.label}>
                  {item.label}
                </p>
                <span
                  className={`h-1.5 w-1.5 shrink-0 rounded-full ${accentItem ? '' : color.dot}`}
                  style={accentItem ? { backgroundColor: accentColor } : undefined}
                />
              </div>
              <p className={`mt-1 text-xl font-bold tracking-tight ${item.isTotal ? '' : 'text-slate-800'}`}
                style={item.isTotal ? { color: accentColor } : undefined}>
                {numberFormat.format(item.value)}
              </p>
              <p className="mt-0.5 text-[10px] text-slate-400">{item.isTotal ? 'All meters' : `${share}% of total`}</p>
            </article>
          )
        })}
      </div>
    </section>
  )
}

function LifecycleDistribution({ items, total, accentColor }) {
  const chartItems = items.filter(item => item.value > 0)
  const circumference = 2 * Math.PI * 37
  let offset = 0

  return (
    <section className="dashboard-panel p-4">
      <div className="mb-3">
        <h2 className="text-sm font-semibold text-slate-800">Lifecycle distribution</h2>
        <p className="text-xs text-slate-500">Share of assets by current status</p>
      </div>
      {total > 0 && chartItems.length > 0 ? (
        <div className="flex items-center gap-5">
          <div className="relative h-32 w-32 shrink-0">
            <svg viewBox="0 0 100 100" className="h-full w-full -rotate-90" role="img" aria-label="Meter lifecycle distribution chart">
              <circle cx="50" cy="50" r="37" fill="none" stroke="#e2e8f0" strokeWidth="9" />
              {chartItems.map((item, index) => {
                const length = (item.value / total) * circumference
                const segmentOffset = offset
                offset += length
                return (
                  <circle
                    key={item.label}
                    cx="50"
                    cy="50"
                    r="37"
                    fill="none"
                    stroke={index === 0 ? accentColor : lifecycleColors[index % lifecycleColors.length].stroke}
                    strokeWidth="9"
                    strokeDasharray={`${Math.max(0, length - 1.5)} ${circumference}`}
                    strokeDashoffset={-segmentOffset}
                  />
                )
              })}
            </svg>
            <div className="absolute inset-0 flex flex-col items-center justify-center">
              <span
                className={`whitespace-nowrap font-bold leading-none tracking-tight text-slate-800 ${
                  total >= 1000000 ? 'text-[11px] sm:text-xs' : total >= 100000 ? 'text-xs sm:text-sm' : 'text-sm'
                }`}
                title={`${numberFormat.format(total)} meters`}
              >
                {numberFormat.format(total)}
              </span>
              <span className="text-[10px] uppercase tracking-wide text-slate-400">Meters</span>
            </div>
          </div>
          <div className="grid min-w-0 flex-1 grid-cols-1 gap-x-4 gap-y-2 sm:grid-cols-2">
            {items.map((item, index) => (
              <div key={item.label} className="flex min-w-0 items-center gap-2">
                <span
                  className={`h-2 w-2 shrink-0 rounded-full ${index === 0 ? '' : lifecycleColors[index % lifecycleColors.length].dot}`}
                  style={index === 0 ? { backgroundColor: accentColor } : undefined}
                />
                <span className="min-w-0 flex-1 truncate text-xs text-slate-600" title={item.label}>{item.label}</span>
                <span className="text-xs font-semibold tabular-nums text-slate-800">{numberFormat.format(item.value)}</span>
              </div>
            ))}
          </div>
        </div>
      ) : (
        <div className="flex h-32 items-center justify-center text-sm text-slate-400">No lifecycle data available.</div>
      )}
    </section>
  )
}

function SyncStatusSummary({ summary, total }) {
  const values = [
    { label: 'Synced', value: Number(summary?.synced_count) || 0, color: 'bg-emerald-500', text: 'text-emerald-700' },
    { label: 'Pending', value: Number(summary?.pending_count) || 0, color: 'bg-amber-400', text: 'text-amber-700' },
    { label: 'Failed', value: Number(summary?.failed_count) || 0, color: 'bg-rose-500', text: 'text-rose-700' }
  ]
  const syncTotal = values.reduce((sum, item) => sum + item.value, 0)
  const syncedPercent = syncTotal > 0 ? Math.round((values[0].value / syncTotal) * 100) : 0

  return (
    <section className="dashboard-panel p-4">
      <div className="flex items-start justify-between gap-2">
        <div>
          <h2 className="text-sm font-semibold text-slate-800">Integration sync</h2>
          <p className="text-xs text-slate-500">Delivery status across {numberFormat.format(total)} meters</p>
        </div>
        <span className="rounded-full bg-slate-100 px-2.5 py-1 text-xs font-semibold text-slate-600">
          {syncedPercent}% synced
        </span>
      </div>
      <div className="mt-4 flex h-2 overflow-hidden rounded-full bg-slate-100" aria-label={`${syncedPercent}% of sync records are synced`}>
        {syncTotal > 0 && values.map(item => (
          <span
            key={item.label}
            className={item.color}
            style={{ width: `${(item.value / syncTotal) * 100}%` }}
            title={`${item.label}: ${numberFormat.format(item.value)}`}
          />
        ))}
      </div>
      <div className="mt-4 grid grid-cols-3 gap-2">
        {values.map(item => (
          <div key={item.label} className="rounded-xl bg-slate-50 px-3 py-2">
            <p className="flex items-center gap-1.5 text-[11px] font-medium text-slate-500">
              <span className={`h-1.5 w-1.5 rounded-full ${item.color}`} />
              {item.label}
            </p>
            <p className={`mt-1 text-lg font-semibold tabular-nums ${item.text}`}>
              {numberFormat.format(item.value)}
            </p>
          </div>
        ))}
      </div>
    </section>
  )
}

function QuickLinks({ menus, navigate }) {
  if (menus.length === 0) return null
  return (
    <div className="flex flex-wrap items-center gap-2 border-t border-slate-200/80 pt-3">
      <span className="mr-1 text-[10px] font-semibold uppercase tracking-widest text-slate-400">Quick access</span>
      {menus.slice(0, 5).map(item => (
        <button
          key={item.key}
          type="button"
          onClick={() => navigate(item.route)}
          className="dashboard-quick-link inline-flex items-center gap-1.5 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5 text-xs font-medium text-slate-600 transition"
        >
          <item.icon size={13} />
          {item.label}
          <ArrowRight size={11} className="text-slate-400" />
        </button>
      ))}
    </div>
  )
}

export default function DashboardPage() {
  const { permissions, role } = useAuthStore()
  const { projectName, selectedProfile } = useOutletContext() ?? {}
  const theme = useTheme()
  const navigate = useNavigate()
  const [summary, setSummary] = useState(null)
  const [statusMetrics, setStatusMetrics] = useState([])
  const [loading, setLoading] = useState(true)
  const [statusLoading, setStatusLoading] = useState(true)
  const [error, setError] = useState('')
  const [connectionOverview, setConnectionOverview] = useState(null)
  const [connectionLoading, setConnectionLoading] = useState(false)
  const [connectionError, setConnectionError] = useState('')
  const [connectionRefresh, setConnectionRefresh] = useState(0)

  const allowedMenus = getAllowedMenus(
    role === 'Administrator'
      ? [
        'dashboard:read', 'metertracker:read', 'nsc:resync:read', 'nsc:ubs:read',
        'meterinventory:read', 'reports:read', 'reports:schedule', 'users:read',
        'roles:read', 'audit:read', 'logs:read'
      ]
      : permissions
  ).filter(item => item.key !== 'dashboard')

  useEffect(() => {
    let active = true
    dashboardApi.getSummary()
      .then(data => { if (active) setSummary(data) })
      .catch(() => { if (active) setError('Unable to load dashboard summary.') })
      .finally(() => { if (active) setLoading(false) })

    dashboardApi.getStatusOverview()
      .then(data => { if (active) setStatusMetrics(data ?? []) })
      .catch(() => { if (active) setError('Unable to load meter status overview.') })
      .finally(() => { if (active) setStatusLoading(false) })

    return () => { active = false }
  }, [])

  useEffect(() => {
    if (role !== 'Administrator') return undefined

    let active = true
    setConnectionLoading(true)
    setConnectionError('')
    systemApi.getConnections()
      .then(data => { if (active) setConnectionOverview(data) })
      .catch(() => { if (active) setConnectionError('Unable to load database connection status.') })
      .finally(() => { if (active) setConnectionLoading(false) })

    return () => { active = false }
  }, [role, connectionRefresh])

  const statusTotal = statusMetrics.reduce((sum, metric) => sum + (Number(metric.totalCount) || 0), 0)
  const total = statusTotal || Number(summary?.total_installations) || 0
  const lifecycleItems = statusMetrics.length > 0
    ? statusMetrics.map(metric => ({
      label: formatStatusLabel(metric.statusName),
      value: Number(metric.totalCount) || 0
    }))
    : [
      { label: 'Inventory', value: Number(summary?.inventory_count) || 0 },
      { label: 'Installed', value: Number(summary?.installed_count) || 0 },
      { label: 'Replaced', value: Number(summary?.replaced_count) || 0 }
    ].filter(item => item.value > 0)

  return (
    <div className="space-y-3 pb-2 animate-fade-in">
      <header className="flex items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-slate-900">Dashboard</h1>
          <p className="text-xs text-slate-500">Meter installation and integration overview</p>
        </div>
        <div
          className="hidden items-center gap-2 rounded-full border bg-white px-3 py-1.5 text-xs font-semibold sm:flex"
          style={{
            color: theme.primary,
            borderColor: `color-mix(in srgb, ${theme.primary} 24%, white)`
          }}
        >
          <Activity size={14} />
          Live monitoring
        </div>
      </header>

      {error && (
        <div role="alert" className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-2 text-sm text-rose-700">
          {error}
        </div>
      )}

      {role === 'Administrator' && (
        <DatabaseConnectionsCard
          overview={connectionOverview}
          displayName={
            projectName && (selectedProfile?.projectName || connectionOverview?.projectName)
              ? `${projectName} (${selectedProfile?.projectName ?? connectionOverview?.projectName} · ${selectedProfile?.targetEnvironment ?? connectionOverview?.targetEnvironment})`
              : connectionOverview
                ? `${connectionOverview.projectName} · ${connectionOverview.targetEnvironment}`
                : undefined
          }
          loading={connectionLoading}
          error={connectionError}
          onRefresh={() => setConnectionRefresh(value => value + 1)}
        />
      )}

      <LifecycleOverview
        items={lifecycleItems}
        total={total}
        loading={loading || statusLoading}
        accentColor={theme.primary}
      />

      <div className="grid grid-cols-1 gap-3 lg:grid-cols-[1.15fr_1fr]">
        <LifecycleDistribution items={lifecycleItems} total={total} accentColor={theme.primary} />
        <SyncStatusSummary summary={summary} total={Number(summary?.total_installations) || total} />
      </div>

      <QuickLinks menus={allowedMenus} navigate={navigate} />
    </div>
  )
}
