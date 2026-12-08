import { useState, useCallback, useEffect } from 'react'
import { Search, Filter, RefreshCw, ChevronLeft, ChevronRight } from 'lucide-react'
import { miApi } from '../../api/miClient'
import DatabaseLoading from '../../components/DatabaseLoading'
import SyncStatusBadge from '../../components/mi/SyncStatusBadge'
import HierarchyFilter from '../../components/mi/HierarchyFilter'
import MiDetailDrawer from '../../components/mi/MiDetailDrawer'

const INSTALL_TYPES = ['DT', 'HTCT', 'WC', 'LTCT']
const LIFECYCLE_TABS = [
  { id: null,        label: 'All' },
  { id: 'inventory', label: 'Inventory' },
  { id: 'installed', label: 'Installed' },
  { id: 'replaced',  label: 'Replaced' },
]

const defaultFilters = {
  meterNo: '', consumerNo: '', search: '',
  installTypes: [...INSTALL_TYPES],
  dateFrom: new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10),
  dateTo:   new Date().toISOString().slice(0, 10),
  syncStatus: 'all',
  zone: '', circle: '', division: '', subDivision: '', substation: '',
  lifecycle: null,
  page: 1, pageSize: 25,
}

export default function MeterInstallationPage() {
  const [filters,    setFilters]    = useState(defaultFilters)
  const [data,       setData]       = useState({ rows: [], totalCount: 0, page: 1, pageSize: 25 })
  const [loading,    setLoading]    = useState(false)
  const [counts,     setCounts]     = useState({ inventory: 0, installed: 0, replaced: 0, all: 0 })
  const [selectedId, setSelectedId] = useState(null)
  const [showFilter, setShowFilter] = useState(false)

  const fetchData = useCallback(async (f) => {
    setLoading(true)
    try {
      const params = {
        meterNo:      f.meterNo     || undefined,
        consumerNo:   f.consumerNo  || undefined,
        search:       f.search      || undefined,
        installTypes: f.installTypes.length < 4 ? f.installTypes : undefined,
        dateFrom:     f.dateFrom    || undefined,
        dateTo:       f.dateTo      || undefined,
        syncStatus:   f.syncStatus !== 'all' ? f.syncStatus : undefined,
        zone:         f.zone        || undefined,
        circle:       f.circle      || undefined,
        division:     f.division    || undefined,
        subDivision:  f.subDivision || undefined,
        substation:   f.substation  || undefined,
        lifecycle:    f.lifecycle   || undefined,
        page:         f.page,
        pageSize:     f.pageSize,
      }
      const result = await miApi.search(params)
      setData(result)
    } finally {
      setLoading(false)
    }
  }, [])

  const fetchCounts = useCallback(async () => {
    try {
      const summary = await miApi.getDashboard()
      setCounts({
        all:       Number(summary.totalInstallations),
        inventory: Number(summary.inventoryCount),
        installed: Number(summary.installedCount),
        replaced:  Number(summary.replacedCount),
      })
    } catch { /* ignore */ }
  }, [])

  useEffect(() => {
    fetchData(filters)
    fetchCounts()
  }, []) // eslint-disable-line

  const applyFilters = (f) => {
    const next = { ...f, page: 1 }
    setFilters(next)
    fetchData(next)
  }

  const setLifecycle = (lc) => {
    const next = { ...filters, lifecycle: lc, page: 1 }
    setFilters(next)
    fetchData(next)
  }

  const setPage = (p) => {
    const next = { ...filters, page: p }
    setFilters(next)
    fetchData(next)
  }

  const toggleInstallType = (t) => {
    const types = filters.installTypes.includes(t)
      ? filters.installTypes.filter(x => x !== t)
      : [...filters.installTypes, t]
    if (types.length === 0) return
    setFilters(f => ({ ...f, installTypes: types }))
  }

  const totalPages = Math.ceil(data.totalCount / data.pageSize)

  return (
    <div className="space-y-4">
      {/* Page header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-lg font-bold text-gray-800">Meter Installation Sync Console</h1>
          <p className="text-xs text-gray-500 mt-0.5">Track meter lifecycle and downstream sync status</p>
        </div>
        <button
          onClick={() => fetchData(filters)}
          className="flex items-center gap-1.5 px-3 py-1.5 text-xs bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 transition-colors"
        >
          <RefreshCw size={12} className={loading ? 'animate-spin' : ''} />
          Refresh
        </button>
      </div>

      {/* Lifecycle tabs */}
      <div className="flex gap-1 bg-white rounded-xl border border-gray-100 p-1 w-fit shadow-sm">
        {LIFECYCLE_TABS.map(tab => (
          <button
            key={String(tab.id)}
            onClick={() => setLifecycle(tab.id)}
            className={`flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-medium transition-colors ${
              filters.lifecycle === tab.id
                ? 'bg-emerald-600 text-white shadow-sm'
                : 'text-gray-600 hover:bg-gray-50'
            }`}
          >
            {tab.label}
            <span className={`px-1.5 py-0.5 rounded-full text-xs font-bold ${
              filters.lifecycle === tab.id ? 'bg-white/20 text-white' : 'bg-gray-100 text-gray-500'
            }`}>
              {counts[tab.id ?? 'all'] ?? 0}
            </span>
          </button>
        ))}
      </div>

      {/* Search + Filter bar */}
      <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-4 space-y-3">
        <div className="flex gap-3 flex-wrap">
          <div className="relative flex-1 min-w-48">
            <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" />
            <input
              type="text"
              placeholder="Meter No., Consumer No., DT Name…"
              value={filters.search}
              onChange={e => setFilters(f => ({ ...f, search: e.target.value }))}
              onKeyDown={e => e.key === 'Enter' && applyFilters(filters)}
              className="w-full pl-9 pr-3 py-2 text-xs border border-gray-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-emerald-400"
            />
          </div>

          <input
            type="date"
            value={filters.dateFrom}
            max={filters.dateTo}
            onChange={e => setFilters(f => ({ ...f, dateFrom: e.target.value }))}
            className="text-xs border border-gray-200 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-emerald-400"
          />
          <input
            type="date"
            value={filters.dateTo}
            min={filters.dateFrom}
            onChange={e => setFilters(f => ({ ...f, dateTo: e.target.value }))}
            className="text-xs border border-gray-200 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-emerald-400"
          />

          <select
            value={filters.syncStatus}
            onChange={e => setFilters(f => ({ ...f, syncStatus: e.target.value }))}
            className="text-xs border border-gray-200 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-emerald-400"
          >
            <option value="all">All Sync Status</option>
            <option value="synced">Synced</option>
            <option value="pending">Pending</option>
            <option value="failed">Failed</option>
          </select>

          <button
            onClick={() => setShowFilter(f => !f)}
            className={`flex items-center gap-1.5 px-3 py-2 text-xs rounded-lg border transition-colors ${
              showFilter ? 'bg-emerald-50 border-emerald-300 text-emerald-700' : 'border-gray-200 text-gray-600 hover:bg-gray-50'
            }`}
          >
            <Filter size={12} />
            Filters
          </button>

          <button
            onClick={() => applyFilters(filters)}
            className="px-4 py-2 text-xs bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 transition-colors"
          >
            Search
          </button>
        </div>

        {/* Install type chips */}
        <div className="flex items-center gap-2">
          <span className="text-xs text-gray-400">Type:</span>
          {INSTALL_TYPES.map(t => (
            <button
              key={t}
              onClick={() => toggleInstallType(t)}
              className={`px-2.5 py-1 rounded-full text-xs font-medium transition-colors ${
                filters.installTypes.includes(t)
                  ? 'bg-emerald-100 text-emerald-700 border border-emerald-200'
                  : 'bg-gray-100 text-gray-400 border border-gray-200'
              }`}
            >
              {t}
            </button>
          ))}
        </div>

        {/* Hierarchy filter */}
        {showFilter && (
          <div className="pt-2 border-t border-gray-100">
            <p className="text-xs text-gray-400 mb-2">Hierarchy Filter</p>
            <HierarchyFilter
              value={{ zone: filters.zone, circle: filters.circle, division: filters.division, subDivision: filters.subDivision, substation: filters.substation }}
              onChange={h => setFilters(f => ({ ...f, ...h }))}
            />
          </div>
        )}
      </div>

      {/* Breadcrumb */}
      {(filters.zone || filters.circle || filters.division) && (
        <div className="text-xs text-gray-500 flex items-center gap-1">
          <span className="font-medium text-gray-700">Scope:</span>
          {[filters.zone, filters.circle, filters.division, filters.subDivision, filters.substation]
            .filter(Boolean).join(' › ')}
        </div>
      )}

      {/* Data grid */}
      <div className="bg-white rounded-xl border border-gray-100 shadow-sm overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-xs">
            <thead className="bg-gray-50 border-b border-gray-100">
              <tr>
                {['Meter No.', 'Type', 'Consumer', 'DT Code', 'Hierarchy', 'Installed On', 'Lifecycle', 'Sync Status', 'Last Event', ''].map(h => (
                  <th key={h} className="text-left px-4 py-3 font-semibold text-gray-500 whitespace-nowrap">{h}</th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {loading ? (
                <tr><td colSpan={10} className="p-0"><DatabaseLoading message="Loading meter installations" /></td></tr>
              ) : data.rows.length === 0 ? (
                <tr>
                  <td colSpan={10} className="text-center py-12 text-gray-400">
                    No installation records match your search — try a wider date range or a different hierarchy node.
                  </td>
                </tr>
              ) : (
                data.rows.map(row => (
                  <tr key={row.id} className="hover:bg-emerald-50/30 transition-colors">
                    <td className="px-4 py-3 font-mono font-semibold text-gray-800">{row.meterNo}</td>
                    <td className="px-4 py-3">
                      <span className="px-2 py-0.5 bg-blue-50 text-blue-700 rounded-full text-xs font-medium border border-blue-100">
                        {row.installType}
                      </span>
                    </td>
                    <td className="px-4 py-3">
                      <div className="font-medium text-gray-800 truncate max-w-32">{row.consumerName}</div>
                      {row.consumerNo && <div className="text-gray-400">{row.consumerNo}</div>}
                    </td>
                    <td className="px-4 py-3 text-gray-600 font-mono">{row.dtCode}</td>
                    <td className="px-4 py-3 text-gray-500 max-w-40">
                      <div className="truncate">{row.hierarchy?.zone} / {row.hierarchy?.circle}</div>
                      <div className="truncate text-gray-400">{row.hierarchy?.division}</div>
                    </td>
                    <td className="px-4 py-3 text-gray-600 whitespace-nowrap">
                      {new Date(row.installedOn).toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' })}
                    </td>
                    <td className="px-4 py-3">
                      <span className={`px-2 py-0.5 rounded-full text-xs font-medium capitalize ${
                        row.lifecycleStage === 'installed' ? 'bg-emerald-50 text-emerald-700 border border-emerald-100' :
                        row.lifecycleStage === 'replaced'  ? 'bg-purple-50 text-purple-700 border border-purple-100' :
                        'bg-gray-50 text-gray-600 border border-gray-100'
                      }`}>
                        {row.lifecycleStage}
                      </span>
                    </td>
                    <td className="px-4 py-3"><SyncStatusBadge status={row.overallSyncStatus} /></td>
                    <td className="px-4 py-3 text-gray-500">{row.lastEvent}</td>
                    <td className="px-4 py-3">
                      <button
                        onClick={() => setSelectedId(row.id)}
                        className="px-3 py-1 text-xs bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 transition-colors"
                      >
                        View
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        {data.totalCount > 0 && (
          <div className="flex items-center justify-between px-4 py-3 border-t border-gray-100 bg-gray-50">
            <span className="text-xs text-gray-500">
              Showing {((data.page - 1) * data.pageSize) + 1}–{Math.min(data.page * data.pageSize, data.totalCount)} of {data.totalCount} records
            </span>
            <div className="flex items-center gap-1">
              <button
                onClick={() => setPage(data.page - 1)}
                disabled={data.page <= 1}
                className="p-1.5 rounded-lg hover:bg-gray-200 disabled:opacity-40 transition-colors"
              >
                <ChevronLeft size={14} />
              </button>
              {Array.from({ length: Math.min(5, totalPages) }, (_, i) => {
                const p = Math.max(1, Math.min(data.page - 2, totalPages - 4)) + i
                return (
                  <button
                    key={p}
                    onClick={() => setPage(p)}
                    className={`w-7 h-7 rounded-lg text-xs font-medium transition-colors ${
                      p === data.page ? 'bg-emerald-600 text-white' : 'hover:bg-gray-200 text-gray-600'
                    }`}
                  >
                    {p}
                  </button>
                )
              })}
              <button
                onClick={() => setPage(data.page + 1)}
                disabled={data.page >= totalPages}
                className="p-1.5 rounded-lg hover:bg-gray-200 disabled:opacity-40 transition-colors"
              >
                <ChevronRight size={14} />
              </button>
            </div>
          </div>
        )}
      </div>

      {/* Detail Drawer */}
      {selectedId && (
        <MiDetailDrawer miId={selectedId} onClose={() => setSelectedId(null)} />
      )}
    </div>
  )
}
