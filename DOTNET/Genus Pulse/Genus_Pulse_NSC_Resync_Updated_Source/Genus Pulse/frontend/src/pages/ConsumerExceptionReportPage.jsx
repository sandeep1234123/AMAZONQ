import { useEffect, useState } from 'react'
import {
  AlertTriangle,
  CheckCircle2,
  Download,
  FileBarChart,
  RefreshCw,
  UploadCloud,
  XCircle
} from 'lucide-react'
import { consumerExceptionReportApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import DatabaseLoading from '../components/DatabaseLoading'

export default function ConsumerExceptionReportPage() {
  const { hasPermission } = useAuthStore()
  const [report, setReport] = useState(null)
  const [loading, setLoading] = useState(true)
  const [syncing, setSyncing] = useState(false)
  const [exporting, setExporting] = useState('')
  const [selected, setSelected] = useState([])
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(50)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [syncResult, setSyncResult] = useState(null)
  const [syncProgress, setSyncProgress] = useState(null)

  const canSync = hasPermission('reports:sync')

  const loadReport = async () => {
    setLoading(true)
    setError('')
    try {
      const result = await consumerExceptionReportApi.getReport()
      setReport(result)
      setSelected([])
      setPage(1)
    } catch (e) {
      setError(
        e.response?.data?.message ||
        e.response?.data?.title ||
        e.response?.status === 503 && 'The consumermanagement database is unavailable. Verify the database exists and ConsumerConnection has access.' ||
        'Unable to compare Consumer Portal and Consumer Master data.'
      )
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    loadReport()
  }, [])

  const missing = report?.missingConsumers ?? []
  const pageCount = Math.max(1, Math.ceil(missing.length / pageSize))
  const pageRows = missing.slice((page - 1) * pageSize, page * pageSize)
  const allSelected =
    missing.length > 0 &&
    missing.every(row => selected.includes(row.consumerNumber))

  const toggle = consumerNumber => {
    setSelected(old =>
      old.includes(consumerNumber)
        ? old.filter(number => number !== consumerNumber)
        : [...old, consumerNumber]
    )
  }

  const toggleAll = () => {
    setSelected(allSelected ? [] : missing.map(row => row.consumerNumber))
  }

  const sync = async () => {
    if (!selected.length || !canSync) return

    const consumerNumbers = [...selected]
    if (!window.confirm(
      `Add ${consumerNumbers.length} missing consumer(s) to consumermanagement database?`
    )) return

    setSyncing(true)
    setError('')
    setNotice('')
    setSyncResult(null)
    let completed = 0
    let added = 0
    let alreadyPresent = 0
    let failed = 0
    const failures = []
    setSyncProgress({
      completed,
      total: consumerNumbers.length,
      added,
      alreadyPresent,
      failed,
      failures: []
    })

    try {
      const batchSize = 50
      for (let offset = 0; offset < consumerNumbers.length; offset += batchSize) {
        const batch = consumerNumbers.slice(offset, offset + batchSize)
        const result = await consumerExceptionReportApi.syncMissing(batch)
        completed = Math.min(offset + batch.length, consumerNumbers.length)
        added += result.addedCount
        alreadyPresent += result.alreadyPresentCount
        failed += result.failedCount
        failures.push(...(result.failures ?? []))
        setSyncProgress({
          completed,
          total: consumerNumbers.length,
          added,
          alreadyPresent,
          failed,
          failures: [...failures]
        })
        setSyncResult({
          requestedCount: consumerNumbers.length,
          addedCount: added,
          alreadyPresentCount: alreadyPresent,
          failedCount: failed,
          failures: [...failures]
        })
      }

      setNotice(
        `Push completed: ${added} added, ` +
        `${alreadyPresent} already present, ` +
        `${failed} failed.`
      )
      await loadReport()
    } catch (e) {
      setError(
        e.response?.data?.message ||
        e.response?.data?.title ||
        `Push stopped after processing ${completed} of ${consumerNumbers.length} consumers.`
      )
    } finally {
      setSyncing(false)
    }
  }

  const exportReport = async format => {
    setExporting(format)
    setError('')
    try {
      const file = format === 'excel'
        ? await consumerExceptionReportApi.exportExcel()
        : await consumerExceptionReportApi.exportCsv()
      const url = window.URL.createObjectURL(file)
      const link = document.createElement('a')
      link.href = url
      link.download = `Consumer_Exception_Report.${format === 'excel' ? 'xlsx' : 'csv'}`
      document.body.appendChild(link)
      link.click()
      link.remove()
      window.setTimeout(() => window.URL.revokeObjectURL(url), 1000)
    } catch {
      setError(`Unable to download the ${format.toUpperCase()} report.`)
    } finally {
      setExporting('')
    }
  }

  const exportPdf = async () => {
    if (!report) return

    setExporting('pdf')
    setError('')
    try {
      const html2pdf = (await import('html2pdf.js')).default
      const reportElement = document.getElementById('consumer-exception-report')
      if (!reportElement) throw new Error('Report content is not available.')

      await html2pdf()
        .set({
          margin: 10,
          filename: 'Consumer_Exception_Report.pdf',
          image: { type: 'jpeg', quality: 0.98 },
          html2canvas: {
            scale: 2,
            useCORS: true,
            backgroundColor: '#ffffff',
            onclone: clonedDocument => {
              const clonedReport =
                clonedDocument.getElementById('consumer-exception-report')
              if (!clonedReport) return

              clonedReport.classList.remove('animate-fade-in-up')
              clonedReport.querySelectorAll('.no-print').forEach(element => element.remove())
              clonedReport.querySelectorAll('.consumer-report-select-column')
                .forEach(element => element.remove())

              const clonedBody = clonedReport.querySelector('tbody')
              if (clonedBody) {
                clonedBody.replaceChildren()
                missing.forEach(row => {
                  const tableRow = clonedDocument.createElement('tr')
                  const values = [
                    row.consumerNumber,
                    row.consumerName || '—',
                    row.meterNo || '—',
                    row.installType || '—',
                    row.mobileNumber || '—'
                  ]
                  values.forEach(value => {
                    const cell = clonedDocument.createElement('td')
                    cell.textContent = value
                    cell.className = 'px-4 py-3 text-gray-600'
                    tableRow.appendChild(cell)
                  })
                  clonedBody.appendChild(tableRow)
                })
              }

              const style = clonedDocument.createElement('style')
              style.textContent = `
                #consumer-exception-report { color: #111827; background: #fff; }
                #consumer-exception-report tr { break-inside: avoid; page-break-inside: avoid; }
                #consumer-exception-report .overflow-x-auto,
                #consumer-exception-report .overflow-hidden { overflow: visible; }
              `
              clonedDocument.head.appendChild(style)
            }
          },
          jsPDF: { unit: 'mm', format: 'a4', orientation: 'landscape' },
          pagebreak: { mode: ['css', 'legacy'], avoid: ['tr'] }
        })
        .from(reportElement)
        .save()
    } catch {
      setError('Unable to generate the PDF report.')
    } finally {
      setExporting('')
    }
  }

  const cards = report ? [
    {
      label: 'Consumer Portal',
      value: report.consumerPortalCount,
      detail: 'public.consumer count',
      accent: 'emerald'
    },
    {
      label: 'Consumer Master',
      value: report.consumerMasterCount,
      detail: 'WC / LTCT / HTCT meter installations',
      accent: 'sky'
    },
    {
      label: 'Mismatch / Missing',
      value: report.differenceCount,
      detail: 'Consumers not available in Consumer Portal',
      accent: 'amber'
    }
  ] : []

  return (
    <div id="consumer-exception-report" className="animate-fade-in-up">
      <div className="page-header">
        <div>
          <h1 className="page-title flex items-center gap-2">
            <FileBarChart size={22} />
            Exceptional Report
          </h1>
          <p className="page-subtitle">
            Report 1 — Consumer Portal vs Consumer Master reconciliation
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2 no-print">
          <button
            onClick={exportPdf}
            disabled={loading || !report || Boolean(exporting)}
            className="btn-secondary"
          >
            <Download size={14} />
            {exporting === 'pdf' ? 'Exporting...' : 'Download PDF'}
          </button>
          <button
            onClick={() => exportReport('excel')}
            disabled={loading || !report || Boolean(exporting)}
            className="btn-secondary"
          >
            <Download size={14} />
            {exporting === 'excel' ? 'Exporting...' : 'Excel'}
          </button>
          <button
            onClick={() => exportReport('csv')}
            disabled={loading || !report || Boolean(exporting)}
            className="btn-secondary"
          >
            <Download size={14} />
            {exporting === 'csv' ? 'Exporting...' : 'CSV'}
          </button>
          <button
            onClick={loadReport}
            disabled={loading || syncing}
            className="btn-secondary"
          >
            <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
            Refresh
          </button>
        </div>
      </div>

      {error && (
        <div className="no-print mb-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700 flex items-center gap-2">
          <XCircle size={16} />
          {error}
        </div>
      )}

      {notice && (
        <div className="no-print mb-4 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700 flex items-center gap-2">
          <CheckCircle2 size={16} />
          {notice}
        </div>
      )}

      {loading ? (
        <div className="card p-6">
          <DatabaseLoading message="Comparing Consumer Portal and Consumer Master databases" />
        </div>
      ) : (
        <>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-5 stagger">
            {cards.map(card => (
              <div key={card.label} className="card p-5 animate-fade-in-up">
                <p className="text-xs font-semibold text-gray-500 uppercase tracking-wide">
                  {card.label}
                </p>
                <p className="mt-2 text-3xl font-bold text-gray-800">
                  {card.value.toLocaleString()}
                </p>
                <p className="mt-1 text-xs text-gray-400">{card.detail}</p>
              </div>
            ))}
          </div>

          {syncResult?.failures?.length > 0 && (
            <div className="no-print mb-4 rounded-xl border border-amber-200 bg-amber-50 p-4">
              <p className="text-sm font-semibold text-amber-800 flex items-center gap-2">
                <AlertTriangle size={16} />
                Sync failures
              </p>
              <div className="mt-2 space-y-1">
                {syncResult.failures.map(failure => (
                  <p key={failure.consumerNumber} className="text-xs text-amber-700">
                    {failure.consumerNumber}: {failure.reason}
                  </p>
                ))}
              </div>
            </div>
          )}

          {syncProgress && (
            <div className="no-print mb-4 rounded-xl border border-blue-200 bg-blue-50 p-4" role="status" aria-live="polite">
              <div className="flex items-center justify-between gap-3 text-sm text-blue-800">
                <span>
                  {syncing ? 'Pushing consumers' : 'Push progress'}: {syncProgress.completed.toLocaleString()} / {syncProgress.total.toLocaleString()} processed
                </span>
                <span>
                  {syncProgress.added.toLocaleString()} added · {syncProgress.alreadyPresent.toLocaleString()} already present · {syncProgress.failed.toLocaleString()} failed
                </span>
              </div>
              <div className="mt-2 h-2 overflow-hidden rounded-full bg-blue-100">
                <div
                  className="h-full rounded-full bg-blue-600 transition-all"
                  style={{
                    width: `${syncProgress.total === 0 ? 100 : (syncProgress.completed / syncProgress.total) * 100}%`
                  }}
                />
              </div>
            </div>
          )}

          <div className="bg-white rounded-xl border border-gray-100 shadow-sm overflow-hidden">
            <div className="px-5 py-4 border-b border-gray-100 flex items-center justify-between gap-3">
              <div>
                <h2 className="text-sm font-bold text-gray-800">
                  Missing Consumer List
                </h2>
                <p className="text-xs text-gray-500 mt-1">
                  Available in Consumer Master, but absent in Consumer Portal
                </p>
              </div>

              <div className="flex items-center gap-2 no-print">
                {missing.length > 0 && (
                  <button
                    disabled={syncing}
                    onClick={() => setSelected(
                      allSelected ? [] : missing.map(row => row.consumerNumber)
                    )}
                    className="text-xs font-semibold text-gray-600 hover:text-gray-900"
                  >
                    {allSelected ? 'Deselect all' : `Select all (${missing.length})`}
                  </button>
                )}
                <button
                  onClick={sync}
                  disabled={!selected.length || syncing || !canSync}
                  className="btn-primary"
                  style={{
                    background: 'var(--app-accent)',
                    color: 'var(--app-accent-foreground)',
                    opacity: !selected.length || syncing || !canSync ? 0.55 : 1
                  }}
                >
                  {syncing
                    ? <RefreshCw size={14} className="animate-spin" />
                    : <UploadCloud size={14} />}
                  {canSync
                    ? `Push Selected (${selected.length})`
                    : 'Push Permission Required'}
                </button>
              </div>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead className="bg-gray-50 border-b border-gray-100">
                  <tr>
                    <th className="px-4 py-3 text-left consumer-report-select-column">
                      <input
                        type="checkbox"
                        checked={allSelected}
                        disabled={missing.length === 0 || syncing}
                        onChange={toggleAll}
                        aria-label="Select all consumers"
                      />
                    </th>
                    {['Consumer No.', 'Consumer Name', 'Meter No.', 'Install Type', 'Mobile'].map(header => (
                      <th
                        key={header}
                        className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide"
                      >
                        {header}
                      </th>
                    ))}
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-50">
                  {pageRows.map(row => (
                    <tr key={row.consumerNumber} className="hover:bg-gray-50/60">
                      <td className="px-4 py-3 consumer-report-select-column">
                        <input
                          type="checkbox"
                          checked={selected.includes(row.consumerNumber)}
                          disabled={syncing}
                          onChange={() => toggle(row.consumerNumber)}
                          aria-label={`Select consumer ${row.consumerNumber}`}
                        />
                      </td>
                      <td className="px-4 py-3 font-mono font-semibold text-gray-800">
                        {row.consumerNumber}
                      </td>
                      <td className="px-4 py-3 text-gray-600">
                        {row.consumerName || '—'}
                      </td>
                      <td className="px-4 py-3 font-mono text-gray-600">
                        {row.meterNo || '—'}
                      </td>
                      <td className="px-4 py-3 text-gray-600">
                        {row.installType || '—'}
                      </td>
                      <td className="px-4 py-3 font-mono text-gray-600">
                        {row.mobileNumber || '—'}
                      </td>
                    </tr>
                  ))}
                  {missing.length === 0 && (
                    <tr>
                      <td colSpan={6} className="px-4 py-12 text-center text-gray-400">
                        <CheckCircle2 size={24} className="mx-auto mb-2 text-emerald-500" />
                        No mismatched consumers found.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
            <div className="pagination no-print flex-wrap gap-3">
              <p className="text-xs text-gray-500">
                Showing {missing.length === 0 ? 0 : (page - 1) * pageSize + 1}–{Math.min(page * pageSize, missing.length)} of {missing.length.toLocaleString()} missing consumers
              </p>
              <div className="flex flex-wrap items-center gap-2">
                <label htmlFor="consumer-report-page-size" className="text-xs text-gray-500">
                  Rows per page
                </label>
                <select
                  id="consumer-report-page-size"
                  value={pageSize}
                  disabled={syncing}
                  onChange={event => {
                    setPageSize(Number(event.target.value))
                    setPage(1)
                  }}
                  className="rounded-lg border border-gray-200 bg-white px-2 py-1 text-xs"
                >
                  {[25, 50, 100].map(size => (
                    <option key={size} value={size}>{size}</option>
                  ))}
                </select>
                <button
                  onClick={() => setPage(current => Math.max(1, current - 1))}
                  disabled={page <= 1 || syncing}
                  className="btn-secondary px-3 py-1.5 text-xs"
                >
                  Previous
                </button>
                <span className="text-xs text-gray-500">
                  Page {page} of {pageCount}
                </span>
                <button
                  onClick={() => setPage(current => Math.min(pageCount, current + 1))}
                  disabled={page >= pageCount || syncing}
                  className="btn-secondary px-3 py-1.5 text-xs"
                >
                  Next
                </button>
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  )
}
