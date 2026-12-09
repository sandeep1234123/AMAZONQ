import { useEffect, useState } from 'react'
import { RefreshCw, Search, Terminal, XCircle } from 'lucide-react'
import { systemLogsApi } from '../api/client'

function localDateTimeValue(date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 16)
}

export default function SystemLogsPage() {
  const [fromUtc, setFromUtc] = useState(() => localDateTimeValue(new Date(Date.now() - 86400000)))
  const [toUtc, setToUtc] = useState(() => localDateTimeValue(new Date()))
  const [search, setSearch] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')
  const [refreshKey, setRefreshKey] = useState(0)
  const [logs, setLogs] = useState({ configured: false, items: [] })
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    setLoading(true)
    setError('')
    systemLogsApi.get({
      fromUtc: new Date(fromUtc).toISOString(),
      toUtc: new Date(toUtc).toISOString(),
      search: appliedSearch || undefined,
      limit: 100
    })
      .then(data => {
        if (active) setLogs(data)
      })
      .catch(exception => {
        if (active) {
          setLogs({ configured: false, items: [] })
          setError(exception.response?.data?.message || 'Unable to load centralized logs.')
        }
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
  }, [fromUtc, toUtc, appliedSearch, refreshKey])

  function applyFilters(event) {
    event.preventDefault()
    setAppliedSearch(search.trim())
  }

  return (
    <div className="animate-fade-in-up">
      <div className="page-header">
        <div>
          <h1 className="page-title flex items-center gap-2"><Terminal size={22} /> System Logs</h1>
          <p className="page-subtitle">Search centralized application logs from the configured Grafana Loki service.</p>
        </div>
        <button type="button" onClick={() => setRefreshKey(value => value + 1)}
          className="btn-secondary" disabled={loading}>
          <RefreshCw size={14} className={loading ? 'animate-spin' : ''} /> Refresh
        </button>
      </div>

      <form onSubmit={applyFilters} className="card mb-4 flex flex-wrap items-end gap-3 p-4">
        <label className="text-xs font-semibold text-gray-600">
          From
          <input type="datetime-local" value={fromUtc} onChange={event => setFromUtc(event.target.value)}
            className="mt-1 block rounded-lg border border-gray-200 px-3 py-2 text-sm font-normal text-gray-800" />
        </label>
        <label className="text-xs font-semibold text-gray-600">
          To
          <input type="datetime-local" value={toUtc} onChange={event => setToUtc(event.target.value)}
            className="mt-1 block rounded-lg border border-gray-200 px-3 py-2 text-sm font-normal text-gray-800" />
        </label>
        <label className="min-w-56 flex-1 text-xs font-semibold text-gray-600">
          Contains
          <input value={search} onChange={event => setSearch(event.target.value)}
            placeholder="Filter log message"
            className="mt-1 block w-full rounded-lg border border-gray-200 px-3 py-2 text-sm font-normal text-gray-800" />
        </label>
        <button type="submit" className="btn-primary">
          <Search size={14} /> Search logs
        </button>
      </form>

      <p className="mb-3 text-xs text-gray-500">
        Request bodies, passwords, authorization headers, and SQL parameters are not captured in audit events.
      </p>

      {error && (
        <div role="alert" className="mb-4 flex items-center gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          <XCircle size={16} /> {error}
        </div>
      )}
      {!loading && !error && !logs.configured && (
        <div role="status" className="mb-4 rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          {logs.message || 'Centralized logging is not configured for this environment.'}
        </div>
      )}

      <div className="overflow-x-auto rounded-xl border border-gray-100 bg-white shadow-sm">
        <table className="w-full min-w-[760px] text-left text-sm">
          <thead className="border-b border-gray-100 bg-gray-50 text-xs uppercase tracking-wide text-gray-500">
            <tr>
              {['Timestamp', 'Level', 'Module', 'Message', 'Labels'].map(label =>
                <th key={label} className="px-4 py-3 font-semibold">{label}</th>)}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {loading ? (
              <tr><td colSpan={5} className="px-4 py-10 text-center text-gray-500">
                <RefreshCw size={16} className="mr-2 inline animate-spin" /> Loading system logs…
              </td></tr>
            ) : !error && logs.configured && logs.items.length === 0 ? (
              <tr><td colSpan={5} className="px-4 py-10 text-center text-gray-400">No logs found for this time range.</td></tr>
            ) : !error && logs.items.map((entry, index) => (
              <tr key={`${entry.timestampUtc}-${index}`} className="align-top hover:bg-gray-50/70">
                <td className="whitespace-nowrap px-4 py-3 text-gray-600">
                  {new Date(entry.timestampUtc).toLocaleString()}
                </td>
                <td className="px-4 py-3">
                  <span className="rounded-full bg-slate-100 px-2 py-1 text-xs font-semibold text-slate-700">
                    {entry.level}
                  </span>
                </td>
                <td className="px-4 py-3 text-gray-700">{entry.module}</td>
                <td className="max-w-2xl whitespace-pre-wrap break-words px-4 py-3 font-mono text-xs text-gray-800">
                  {entry.message}
                </td>
                <td className="px-4 py-3">
                  <details>
                    <summary className="cursor-pointer text-xs font-semibold text-blue-700">View labels</summary>
                    <pre className="mt-2 max-w-xs whitespace-pre-wrap break-all text-xs text-gray-600">
                      {JSON.stringify(entry.labels, null, 2)}
                    </pre>
                  </details>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {logs.configured && (
        <p className="mt-3 text-xs text-gray-500">Showing at most 100 records; narrow the time range or message filter for older or more specific events.</p>
      )}
    </div>
  )
}
