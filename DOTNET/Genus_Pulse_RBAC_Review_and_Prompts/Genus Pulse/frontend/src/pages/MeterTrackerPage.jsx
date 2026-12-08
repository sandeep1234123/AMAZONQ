import { useState, useCallback } from 'react'
import { Search, X, Download, Hash, AlertCircle, Loader2, ChevronUp, ChevronDown, Copy, CheckCheck } from 'lucide-react'
import axios from 'axios'
import { useAuthStore } from '../../store/authStore'

const MAX_INPUT = 20
const PAGE_SIZE = 25

function parseInput(raw) {
  return [...new Set(
    raw.split(',').map(s => s.trim()).filter(Boolean)
  )].slice(0, MAX_INPUT)
}

function SortIcon({ col, sort }) {
  if (sort.col !== col) return <ChevronUp size={12} className="opacity-20" />
  return sort.dir === 'asc' ? <ChevronUp size={12} className="text-emerald-400" /> : <ChevronDown size={12} className="text-emerald-400" />
}

function downloadCSV(rows, filename) {
  if (!rows.length) return
  const headers = Object.keys(rows[0])
  const csv = [headers.join(','), ...rows.map(r =>
    headers.map(h => JSON.stringify(r[h] ?? '')).join(',')
  )].join('\n')
  const blob = new Blob([csv], { type: 'text/csv' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a'); a.href = url; a.download = filename; a.click()
  URL.revokeObjectURL(url)
}

function CopyBtn({ text }) {
  const [copied, setCopied] = useState(false)
  return (
    <button onClick={() => { navigator.clipboard.writeText(text); setCopied(true); setTimeout(() => setCopied(false), 1500) }}
      className="p-1 rounded hover:bg-gray-100 transition-colors" title="Copy">
      {copied ? <CheckCheck size={13} className="text-emerald-500" /> : <Copy size={13} className="text-gray-400" />}
    </button>
  )
}

export default function MeterTrackerPage() {
  const { token } = useAuthStore()
  const [raw, setRaw] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [results, setResults] = useState([])   // [{tableName, searchedMeter, recordCount, details:[]}]
  const [searched, setSearched] = useState(false)
  const [sort, setSort] = useState({ col: 'tableName', dir: 'asc' })
  const [page, setPage] = useState(1)
  const [expandedTable, setExpandedTable] = useState(null)

  const values = parseInput(raw)
  const tooMany = raw.trim() && values.length === 0 ? false : raw.split(',').map(s => s.trim()).filter(Boolean).length > MAX_INPUT

  const handleSearch = useCallback(async () => {
    const vals = parseInput(raw)
    if (!vals.length) { setError('Enter at least one meter number.'); return }
    setError(''); setLoading(true); setSearched(false); setResults([]); setPage(1)
    try {
      const { data } = await axios.post('/api/meter-tracker/search',
        { meterNumbers: vals },
        { headers: { Authorization: `Bearer ${token}` } }
      )
      setResults(data.data ?? [])
      setSearched(true)
    } catch (e) {
      setError(e.response?.data?.message ?? e.message ?? 'Search failed.')
    } finally { setLoading(false) }
  }, [raw, token])

  const handleClear = () => { setRaw(''); setResults([]); setSearched(false); setError('') }

  const sorted = [...results].sort((a, b) => {
    const av = a[sort.col] ?? ''; const bv = b[sort.col] ?? ''
    return sort.dir === 'asc' ? String(av).localeCompare(String(bv)) : String(bv).localeCompare(String(av))
  })
  const totalPages = Math.max(1, Math.ceil(sorted.length / PAGE_SIZE))
  const paged = sorted.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE)

  const toggleSort = (col) => setSort(s => ({ col, dir: s.col === col && s.dir === 'asc' ? 'desc' : 'asc' }))

  const flatForCSV = results.map(r => ({
    table_name: r.tableName,
    searched_meter: r.searchedMeter,
    record_count: r.recordCount,
    details: JSON.stringify(r.details ?? [])
  }))

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title flex items-center gap-2">
            <Hash size={22} className="text-emerald-600" /> Meter Number Tracker
          </h1>
          <p className="page-subtitle">Trace meter numbers across all Asset database tables</p>
        </div>
        {searched && results.length > 0 && (
          <button onClick={() => downloadCSV(flatForCSV, 'meter-tracker-results.csv')}
            className="btn btn-secondary gap-2">
            <Download size={15} /> Export CSV
          </button>
        )}
      </div>

      {/* Search card */}
      <div className="card-p space-y-4">
        <div className="flex items-center gap-2 mb-1">
          <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-emerald-100 text-emerald-700 text-xs font-semibold">
            <Hash size={11} /> METER NUMBER SEARCH
          </span>
          <span className="text-xs text-gray-400">Up to {MAX_INPUT} values, comma-separated</span>
        </div>

        <div className="flex gap-3">
          <div className="flex-1 relative">
            <textarea
              value={raw}
              onChange={e => { setRaw(e.target.value); setError('') }}
              onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); handleSearch() } }}
              placeholder="e.g. 10000007, 10000014, 10000021"
              rows={2}
              className="input resize-none pr-8 font-mono text-sm"
            />
            {raw && (
              <button onClick={handleClear} className="absolute right-2 top-2 text-gray-400 hover:text-gray-600">
                <X size={15} />
              </button>
            )}
          </div>
          <button onClick={handleSearch} disabled={loading || !raw.trim()}
            className="btn btn-primary self-start px-6">
            {loading ? <Loader2 size={15} className="animate-spin" /> : <Search size={15} />}
            {loading ? 'Searching…' : 'Search'}
          </button>
        </div>

        {/* Parsed chips */}
        {values.length > 0 && (
          <div className="flex flex-wrap gap-1.5">
            {values.map(v => (
              <span key={v} className="inline-flex items-center gap-1 px-2 py-0.5 bg-emerald-50 border border-emerald-200 rounded-lg text-xs font-mono text-emerald-700">
                {v} <CopyBtn text={v} />
              </span>
            ))}
            {tooMany && <span className="text-xs text-amber-600 self-center">⚠ Capped at {MAX_INPUT}</span>}
          </div>
        )}

        {error && (
          <div className="flex items-center gap-2 text-red-600 text-sm bg-red-50 border border-red-100 rounded-xl px-4 py-2.5">
            <AlertCircle size={15} /> {error}
          </div>
        )}
      </div>

      {/* Results */}
      {loading && (
        <div className="loading-state card">
          <Loader2 size={28} className="animate-spin text-emerald-500 mr-3" />
          <span className="text-gray-500">Searching across all tables…</span>
        </div>
      )}

      {!loading && searched && results.length === 0 && (
        <div className="empty-state card">
          <Hash size={36} className="mb-3 text-gray-300" />
          <p className="font-semibold text-gray-500">No Records Found</p>
          <p className="text-sm text-gray-400 mt-1">No matching meter numbers found in any table.</p>
        </div>
      )}

      {!loading && searched && results.length > 0 && (
        <div className="card overflow-hidden">
          <div className="px-5 py-3 border-b border-gray-100 flex items-center justify-between">
            <span className="text-sm font-semibold text-gray-700">
              {results.length} result{results.length !== 1 ? 's' : ''} across tables
            </span>
            <span className="text-xs text-gray-400">Page {page}/{totalPages}</span>
          </div>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  {['tableName','searchedMeter','recordCount'].map(col => (
                    <th key={col} onClick={() => toggleSort(col)} className="cursor-pointer select-none">
                      <span className="flex items-center gap-1">
                        {col === 'tableName' ? 'Table Name' : col === 'searchedMeter' ? 'Searched Meter' : 'Record Count'}
                        <SortIcon col={col} sort={sort} />
                      </span>
                    </th>
                  ))}
                  <th>Details</th>
                </tr>
              </thead>
              <tbody>
                {paged.map((row, i) => (
                  <>
                    <tr key={i} className={row.recordCount === 0 ? 'opacity-50' : ''}>
                      <td>
                        <span className="font-mono text-xs bg-gray-100 px-2 py-0.5 rounded text-gray-700">{row.tableName}</span>
                      </td>
                      <td>
                        <span className="flex items-center gap-1 font-mono text-xs text-emerald-700">
                          {row.searchedMeter} <CopyBtn text={row.searchedMeter} />
                        </span>
                      </td>
                      <td>
                        {row.recordCount === 0
                          ? <span className="badge badge-gray">No Record Found</span>
                          : <span className="badge badge-success">{row.recordCount} record{row.recordCount !== 1 ? 's' : ''}</span>
                        }
                      </td>
                      <td>
                        {row.recordCount > 0 && row.details?.length > 0 && (
                          <button onClick={() => setExpandedTable(expandedTable === `${i}` ? null : `${i}`)}
                            className="text-xs text-emerald-600 hover:text-emerald-800 font-medium underline underline-offset-2">
                            {expandedTable === `${i}` ? 'Hide' : 'View'} details
                          </button>
                        )}
                      </td>
                    </tr>
                    {expandedTable === `${i}` && row.details?.length > 0 && (
                      <tr key={`${i}-detail`}>
                        <td colSpan={4} className="bg-gray-50 px-4 py-3">
                          <div className="overflow-x-auto rounded-lg border border-gray-200">
                            <table className="w-full text-xs">
                              <thead className="bg-gray-100">
                                <tr>
                                  {Object.keys(row.details[0]).map(k => (
                                    <th key={k} className="px-3 py-2 text-left font-semibold text-gray-500 uppercase tracking-wide whitespace-nowrap">{k}</th>
                                  ))}
                                </tr>
                              </thead>
                              <tbody>
                                {row.details.map((d, di) => (
                                  <tr key={di} className="border-t border-gray-100">
                                    {Object.values(d).map((v, vi) => (
                                      <td key={vi} className="px-3 py-2 text-gray-700 whitespace-nowrap font-mono">{String(v ?? '')}</td>
                                    ))}
                                  </tr>
                                ))}
                              </tbody>
                            </table>
                          </div>
                          <button onClick={() => downloadCSV(row.details, `meter-${row.searchedMeter}-${row.tableName}.csv`)}
                            className="mt-2 text-xs text-emerald-600 hover:text-emerald-800 flex items-center gap-1">
                            <Download size={12} /> Download this table
                          </button>
                        </td>
                      </tr>
                    )}
                  </>
                ))}
              </tbody>
            </table>
          </div>
          {totalPages > 1 && (
            <div className="pagination">
              <button onClick={() => setPage(p => Math.max(1, p - 1))} disabled={page === 1} className="btn btn-secondary text-xs px-3 py-1.5">← Prev</button>
              <span className="text-xs text-gray-500">{page} / {totalPages}</span>
              <button onClick={() => setPage(p => Math.min(totalPages, p + 1))} disabled={page === totalPages} className="btn btn-secondary text-xs px-3 py-1.5">Next →</button>
            </div>
          )}
        </div>
      )}
    </div>
  )
}
