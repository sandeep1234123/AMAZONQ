import { useState, useCallback } from 'react'
import { Search, X, Download, Users, AlertCircle, Loader2, ChevronUp, ChevronDown, Copy, CheckCheck, Eye, EyeOff } from 'lucide-react'
import axios from 'axios'
import { useAuthStore } from '../../store/authStore'

const MAX_INPUT = 20
const PAGE_SIZE = 25

const EXT_FIELDS = [
  'consumerNameKyc','source','TownName','District','VillageName',
  'HabitationCode','SealingCertificateNo','consumerType',
  'isSMToSM','isSolar','mobileNumberKyc','idTypeCdKyc',
  'perIdNbrKyc','applicationId'
]

function parseInput(raw) {
  return [...new Set(raw.split(',').map(s => s.trim()).filter(Boolean))].slice(0, MAX_INPUT)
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
    <button onClick={() => { navigator.clipboard.writeText(String(text ?? '')); setCopied(true); setTimeout(() => setCopied(false), 1500) }}
      className="p-1 rounded hover:bg-gray-100 transition-colors" title="Copy">
      {copied ? <CheckCheck size={13} className="text-emerald-500" /> : <Copy size={13} className="text-gray-400" />}
    </button>
  )
}

function SourceBadge({ ext }) {
  const hasSource = ext && typeof ext === 'object' && 'source' in ext
  return hasSource
    ? <span className="badge badge-success">AVAILABLE</span>
    : <span className="badge badge-danger">MISSING</span>
}

export default function ConsumerSearchPage() {
  const { token } = useAuthStore()
  const [raw, setRaw] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [results, setResults] = useState([])
  const [searched, setSearched] = useState(false)
  const [sort, setSort] = useState({ col: 'consumno', dir: 'asc' })
  const [page, setPage] = useState(1)
  const [showExt, setShowExt] = useState({})   // rowId → bool
  const [showFullExt, setShowFullExt] = useState({})

  const values = parseInput(raw)
  const tooMany = raw.split(',').map(s => s.trim()).filter(Boolean).length > MAX_INPUT

  const handleSearch = useCallback(async () => {
    const vals = parseInput(raw)
    if (!vals.length) { setError('Enter at least one consumer number.'); return }
    setError(''); setLoading(true); setSearched(false); setResults([]); setPage(1)
    try {
      const { data } = await axios.post('/api/consumer-search/search',
        { consumerNumbers: vals },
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
  const toggleSort = col => setSort(s => ({ col, dir: s.col === col && s.dir === 'asc' ? 'desc' : 'asc' }))

  const csvRows = results.map(r => {
    const ext = r.extension ?? {}
    const row = { id: r.id, mtrno: r.mtrno, consumno: r.consumno, createddate: r.createddate, instltype: r.instltype, source_status: ext && 'source' in ext ? 'AVAILABLE' : 'MISSING' }
    EXT_FIELDS.forEach(f => { row[f] = ext[f] ?? '' })
    return row
  })

  const COLS = [
    { key: 'id', label: 'ID' },
    { key: 'mtrno', label: 'Meter No' },
    { key: 'consumno', label: 'Consumer No' },
    { key: 'createddate', label: 'Created Date' },
    { key: 'instltype', label: 'Install Type' },
  ]

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title flex items-center gap-2">
            <Users size={22} className="text-emerald-600" /> Consumer Number Search
          </h1>
          <p className="page-subtitle">Search meter installations by consumer number — multiple meters per consumer supported</p>
        </div>
        {searched && results.length > 0 && (
          <button onClick={() => downloadCSV(csvRows, 'consumer-search-results.csv')}
            className="btn btn-secondary gap-2">
            <Download size={15} /> Export CSV
          </button>
        )}
      </div>

      {/* Search card */}
      <div className="card-p space-y-4">
        <div className="flex items-center gap-2 mb-1">
          <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-blue-100 text-blue-700 text-xs font-semibold">
            <Users size={11} /> CONSUMER NUMBER SEARCH
          </span>
          <span className="text-xs text-gray-400">Up to {MAX_INPUT} values, comma-separated</span>
        </div>

        <div className="flex gap-3">
          <div className="flex-1 relative">
            <textarea
              value={raw}
              onChange={e => { setRaw(e.target.value); setError('') }}
              onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); handleSearch() } }}
              placeholder="e.g. KNO00100001, KNO00100002, KNO00100003"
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

        {values.length > 0 && (
          <div className="flex flex-wrap gap-1.5">
            {values.map(v => (
              <span key={v} className="inline-flex items-center gap-1 px-2 py-0.5 bg-blue-50 border border-blue-200 rounded-lg text-xs font-mono text-blue-700">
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

      {/* Loading */}
      {loading && (
        <div className="loading-state card">
          <Loader2 size={28} className="animate-spin text-emerald-500 mr-3" />
          <span className="text-gray-500">Searching meter installations…</span>
        </div>
      )}

      {/* Empty */}
      {!loading && searched && results.length === 0 && (
        <div className="empty-state card">
          <Users size={36} className="mb-3 text-gray-300" />
          <p className="font-semibold text-gray-500">No Records Found</p>
          <p className="text-sm text-gray-400 mt-1">No meter installations found for the given consumer number(s).</p>
        </div>
      )}

      {/* Results */}
      {!loading && searched && results.length > 0 && (
        <div className="card overflow-hidden">
          <div className="px-5 py-3 border-b border-gray-100 flex items-center justify-between">
            <span className="text-sm font-semibold text-gray-700">
              {results.length} meter installation{results.length !== 1 ? 's' : ''} found
            </span>
            <span className="text-xs text-gray-400">Page {page}/{totalPages}</span>
          </div>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  {COLS.map(c => (
                    <th key={c.key} onClick={() => toggleSort(c.key)} className="cursor-pointer select-none">
                      <span className="flex items-center gap-1">{c.label}<SortIcon col={c.key} sort={sort} /></span>
                    </th>
                  ))}
                  <th>Source Status</th>
                  <th>Extension</th>
                </tr>
              </thead>
              <tbody>
                {paged.map((row, i) => {
                  const ext = row.extension ?? {}
                  const rowKey = row.id ?? i
                  return (
                    <>
                      <tr key={rowKey}>
                        <td><span className="font-mono text-xs text-gray-600">{row.id}</span></td>
                        <td>
                          <span className="flex items-center gap-1 font-mono text-xs font-semibold text-emerald-700">
                            {row.mtrno} <CopyBtn text={row.mtrno} />
                          </span>
                        </td>
                        <td>
                          <span className="flex items-center gap-1 font-mono text-xs text-blue-700">
                            {row.consumno} <CopyBtn text={row.consumno} />
                          </span>
                        </td>
                        <td className="text-xs text-gray-500">{row.createddate ? new Date(row.createddate).toLocaleDateString('en-IN') : '—'}</td>
                        <td>
                          <span className="badge badge-info">{row.instltype}</span>
                        </td>
                        <td><SourceBadge ext={ext} /></td>
                        <td>
                          <button onClick={() => setShowExt(s => ({ ...s, [rowKey]: !s[rowKey] }))}
                            className="flex items-center gap-1 text-xs text-emerald-600 hover:text-emerald-800 font-medium">
                            {showExt[rowKey] ? <EyeOff size={13} /> : <Eye size={13} />}
                            {showExt[rowKey] ? 'Hide' : 'View'}
                          </button>
                        </td>
                      </tr>
                      {showExt[rowKey] && (
                        <tr key={`${rowKey}-ext`}>
                          <td colSpan={7} className="bg-gray-50 px-5 py-4">
                            <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-3 mb-3">
                              {EXT_FIELDS.map(f => (
                                <div key={f} className="bg-white rounded-lg border border-gray-100 px-3 py-2">
                                  <p className="text-xs text-gray-400 font-semibold uppercase tracking-wide mb-0.5">{f}</p>
                                  <p className="text-xs font-mono text-gray-700 truncate">{ext[f] != null ? String(ext[f]) : <span className="text-gray-300 italic">—</span>}</p>
                                </div>
                              ))}
                            </div>
                            <div className="flex items-center gap-3">
                              <button onClick={() => setShowFullExt(s => ({ ...s, [rowKey]: !s[rowKey] }))}
                                className="text-xs text-gray-500 hover:text-gray-700 underline underline-offset-2">
                                {showFullExt[rowKey] ? 'Hide' : 'Show'} full JSON payload
                              </button>
                              <button onClick={() => downloadCSV([{ ...row, ...ext }], `consumer-${row.consumno}-${row.id}.csv`)}
                                className="text-xs text-emerald-600 hover:text-emerald-800 flex items-center gap-1">
                                <Download size={12} /> Download row
                              </button>
                            </div>
                            {showFullExt[rowKey] && (
                              <pre className="mt-3 bg-gray-900 text-emerald-300 text-xs rounded-xl p-4 overflow-x-auto max-h-48">
                                {JSON.stringify(ext, null, 2)}
                              </pre>
                            )}
                          </td>
                        </tr>
                      )}
                    </>
                  )
                })}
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
