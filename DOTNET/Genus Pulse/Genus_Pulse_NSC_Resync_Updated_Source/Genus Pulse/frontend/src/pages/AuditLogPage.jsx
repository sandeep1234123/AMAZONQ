import { useEffect, useState } from 'react'
import { RefreshCw, ScrollText, Search, XCircle } from 'lucide-react'
import { auditEventsApi } from '../api/client'

const PAGE_SIZE = 25

function localDateTimeValue(date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 16)
}

export default function AuditLogPage() {
  const [fromUtc, setFromUtc] = useState(() => localDateTimeValue(new Date(Date.now() - 20 * 86400000)))
  const [toUtc, setToUtc] = useState(() => localDateTimeValue(new Date()))
  const [search, setSearch] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')
  const [page, setPage] = useState(1)
  const [result, setResult] = useState({ items: [], totalCount: 0 })
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    setLoading(true)
    setError('')
    auditEventsApi.get({
      fromUtc: new Date(fromUtc).toISOString(),
      toUtc: new Date(toUtc).toISOString(),
      search: appliedSearch || undefined,
      page,
      pageSize: PAGE_SIZE
    })
      .then(data => {
        if (active) setResult(data)
      })
      .catch(exception => {
        if (active) {
          setResult({ items: [], totalCount: 0 })
          setError(exception.response?.data?.message || 'Unable to load audit events.')
        }
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
  }, [fromUtc, toUtc, appliedSearch, page])

  const totalPages = Math.max(1, Math.ceil(result.totalCount / PAGE_SIZE))

  function applyFilters(event) {
    event.preventDefault()
    setPage(1)
    setAppliedSearch(search.trim())
  }

  return (
    <div className="animate-fade-in-up">
      <div className="page-header">
        <div>
          <h1 className="page-title flex items-center gap-2"><ScrollText size={22} /> Audit Log</h1>
          <p className="page-subtitle">Review API activity, outcomes, identity, and request trace IDs.</p>
        </div>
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
          Search
          <input value={search} onChange={event => setSearch(event.target.value)}
            placeholder="Event, module, user, endpoint, correlation ID"
            className="mt-1 block w-full rounded-lg border border-gray-200 px-3 py-2 text-sm font-normal text-gray-800" />
        </label>
        <button type="submit" className="btn-primary">
          <Search size={14} /> Apply filters
        </button>
      </form>

      {error && (
        <div role="alert" className="mb-4 flex items-center gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          <XCircle size={16} /> {error}
        </div>
      )}

      <div className="overflow-x-auto rounded-xl border border-gray-100 bg-white shadow-sm">
        <table className="w-full min-w-[900px] text-left text-sm">
          <thead className="border-b border-gray-100 bg-gray-50 text-xs uppercase tracking-wide text-gray-500">
            <tr>
              {['Event / Module', 'Actor / Role', 'Time', 'Result', 'Request / Correlation', 'Details'].map(label =>
                <th key={label} className="px-4 py-3 font-semibold">{label}</th>)}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {loading ? (
              <tr><td colSpan={6} className="px-4 py-10 text-center text-gray-500">
                <RefreshCw size={16} className="mr-2 inline animate-spin" /> Loading audit events…
              </td></tr>
            ) : !error && result.items.length === 0 ? (
              <tr><td colSpan={6} className="px-4 py-10 text-center text-gray-400">No audit events found for this time range.</td></tr>
            ) : !error && result.items.map(item => (
              <tr key={item.id} className="align-top hover:bg-gray-50/70">
                <td className="px-4 py-3">
                  <p className="font-semibold text-gray-800">{item.eventName}</p>
                  <p className="mt-1 text-xs text-gray-500">{item.moduleName}</p>
                </td>
                <td className="px-4 py-3">
                  <p className="text-gray-800">{item.userName || 'System / anonymous'}</p>
                  <p className="mt-1 text-xs text-gray-500">{item.userRole || '—'}{item.userId ? ` · ID ${item.userId}` : ''}</p>
                </td>
                <td className="whitespace-nowrap px-4 py-3 text-gray-600">
                  {new Date(item.occurredAtUtc).toLocaleString()}
                </td>
                <td className="px-4 py-3">
                  <span className={`rounded-full px-2 py-1 text-xs font-semibold ${item.success ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-700'}`}>
                    {item.success ? 'Success' : 'Failure'} · {item.responseStatus}
                  </span>
                  <p className="mt-1 text-xs text-gray-500">{item.executionTimeMs} ms</p>
                </td>
                <td className="max-w-56 break-all px-4 py-3 text-xs text-gray-600">
                  <p>Request: {item.requestId || '—'}</p>
                  <p className="mt-1">Correlation: {item.correlationId || '—'}</p>
                </td>
                <td className="px-4 py-3">
                  <details>
                    <summary className="cursor-pointer text-xs font-semibold text-blue-700">View fields</summary>
                    <dl className="mt-3 grid max-w-2xl grid-cols-1 gap-2 text-xs sm:grid-cols-2">
                      <Detail label="Profile" value={item.profileId} />
                      <Detail label="IP address" value={item.ipAddress} />
                      <Detail label="Device" value={item.deviceInformation} />
                      <Detail label="Endpoint" value={`${item.httpMethod} ${item.endpoint}`} />
                      <Detail label="Server" value={item.serverName} />
                      <Detail label="Exception type" value={item.exceptionType} />
                      <Detail label="Exception details" value={item.exceptionMessage} />
                      <Detail label="Old value" value={item.oldValue} pre />
                      <Detail label="New value" value={item.newValue} pre />
                    </dl>
                  </details>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="mt-4 flex items-center justify-between text-sm text-gray-500">
        <span>{result.totalCount} events · Page {page} of {totalPages}</span>
        <div className="flex gap-2">
          <button disabled={page <= 1 || loading} onClick={() => setPage(current => current - 1)}
            className="rounded-lg border px-3 py-1.5 disabled:opacity-40">Previous</button>
          <button disabled={page >= totalPages || loading} onClick={() => setPage(current => current + 1)}
            className="rounded-lg border px-3 py-1.5 disabled:opacity-40">Next</button>
        </div>
      </div>
    </div>
  )
}

function Detail({ label, value, pre = false }) {
  return (
    <div className="min-w-0">
      <dt className="font-semibold text-gray-500">{label}</dt>
      <dd className={`mt-0.5 break-words text-gray-800 ${pre ? 'whitespace-pre-wrap font-mono' : ''}`}>
        {value || '—'}
      </dd>
    </div>
  )
}
