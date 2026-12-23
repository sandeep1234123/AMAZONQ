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

const createSelection = (all = false) => ({
  all,
  ids: new Set(),
  excluded: new Set()
})

const getSelectionCount = (selection, rowCount) =>
  selection.all ? rowCount - selection.excluded.size : selection.ids.size

const isSelected = (selection, consumerNumber) =>
  selection.all
    ? !selection.excluded.has(consumerNumber)
    : selection.ids.has(consumerNumber)

const toggleSelectionItem = (selection, consumerNumber) => {
  const ids = new Set(selection.ids)
  const excluded = new Set(selection.excluded)
  const target = selection.all ? excluded : ids

  if (target.has(consumerNumber))
    target.delete(consumerNumber)
  else
    target.add(consumerNumber)

  return { ...selection, ids, excluded }
}

const toggleSelectionAll = (selection, rowCount) => {
  const allSelected =
    rowCount > 0 && getSelectionCount(selection, rowCount) === rowCount
  return createSelection(rowCount > 0 && !allSelected)
}

const getSelectedNumbers = (selection, rows) =>
  selection.all
    ? rows
      .filter(row => !selection.excluded.has(row.consumerNumber))
      .map(row => row.consumerNumber)
    : [...selection.ids]

const isValidBatchSize = value =>
  Number.isSafeInteger(Number(value)) && Number(value) > 0

export default function ConsumerExceptionReportPage() {
  const { hasPermission } = useAuthStore()
  const [report, setReport] = useState(null)
  const [loading, setLoading] = useState(true)
  const [syncing, setSyncing] = useState(false)
  const [exporting, setExporting] = useState('')
  const [selected, setSelected] = useState(() => createSelection())
  const [selectedMobiles, setSelectedMobiles] = useState(() => createSelection(true))
  const [page, setPage] = useState(1)
  const [mobilePage, setMobilePage] = useState(1)
  const [pageSize, setPageSize] = useState(50)
  const [report1BatchSize, setReport1BatchSize] = useState('1000')
  const [report2BatchSize, setReport2BatchSize] = useState('1000')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [syncResult, setSyncResult] = useState(null)
  const [syncProgress, setSyncProgress] = useState(null)
  const [mobileSyncing, setMobileSyncing] = useState(false)
  const [mobileSyncResult, setMobileSyncResult] = useState(null)
  const [mobileSyncProgress, setMobileSyncProgress] = useState(null)

  const canSync = hasPermission('reports:sync')

  const loadReport = async () => {
    setLoading(true)
    setError('')
    try {
      const result = await consumerExceptionReportApi.getReport()
      setReport(result)
      setSelected(createSelection())
      setSelectedMobiles(createSelection(true))
      setPage(1)
      setMobilePage(1)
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
  const missingMobiles = report?.missingMobileConsumers ?? []
  const pageCount = Math.max(1, Math.ceil(missing.length / pageSize))
  const pageRows = missing.slice((page - 1) * pageSize, page * pageSize)
  const mobilePageCount = Math.max(1, Math.ceil(missingMobiles.length / pageSize))
  const mobilePageRows = missingMobiles.slice(
    (mobilePage - 1) * pageSize,
    mobilePage * pageSize
  )
  const selectedCount = getSelectionCount(selected, missing.length)
  const selectedMobileCount = getSelectionCount(
    selectedMobiles,
    missingMobiles.length
  )
  const allSelected = missing.length > 0 && selectedCount === missing.length
  const allMobilesSelected =
    missingMobiles.length > 0 && selectedMobileCount === missingMobiles.length

  const toggle = consumerNumber => {
    setSelected(current => toggleSelectionItem(current, consumerNumber))
  }

  const toggleAll = () => {
    setSelected(current => toggleSelectionAll(current, missing.length))
  }

  const toggleMobile = consumerNumber => {
    setSelectedMobiles(current =>
      toggleSelectionItem(current, consumerNumber)
    )
  }

  const toggleAllMobiles = () => {
    setSelectedMobiles(current =>
      toggleSelectionAll(current, missingMobiles.length)
    )
  }

  const sync = async () => {
    if (!selectedCount || !canSync || !isValidBatchSize(report1BatchSize)) return

    const consumerNumbers = getSelectedNumbers(selected, missing)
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
    const batchSize = Number(report1BatchSize)
    setSyncProgress({
      completed,
      total: consumerNumbers.length,
      added,
      alreadyPresent,
      failed,
      failures: []
    })

    try {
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

  const syncMobiles = async () => {
    if (!selectedMobileCount || !canSync || !isValidBatchSize(report2BatchSize)) return

    const consumerNumbers = getSelectedNumbers(selectedMobiles, missingMobiles)
    if (!window.confirm(
      `Update mobile numbers and fill blank name/address fields for ${consumerNumbers.length} Consumer Portal record(s) from Consumer Master?`
    )) return

    setMobileSyncing(true)
    setError('')
    setNotice('')
    setMobileSyncResult(null)
    let completed = 0
    let updated = 0
    let alreadyPopulated = 0
    let failed = 0
    const failures = []
    const batchSize = Number(report2BatchSize)
    setMobileSyncProgress({
      completed,
      total: consumerNumbers.length,
      updated,
      alreadyPopulated,
      failed
    })

    try {
      for (let offset = 0; offset < consumerNumbers.length; offset += batchSize) {
        const batch = consumerNumbers.slice(offset, offset + batchSize)
        const result = await consumerExceptionReportApi.syncMissingMobiles(batch)
        completed = Math.min(offset + batch.length, consumerNumbers.length)
        updated += result.updatedCount
        alreadyPopulated += result.alreadyPopulatedCount
        failed += result.failedCount
        failures.push(...(result.failures ?? []))
        setMobileSyncProgress({
          completed,
          total: consumerNumbers.length,
          updated,
          alreadyPopulated,
          failed
        })
        setMobileSyncResult({
          requestedCount: consumerNumbers.length,
          updatedCount: updated,
          alreadyPopulatedCount: alreadyPopulated,
          failedCount: failed,
          failures: [...failures]
        })
      }

      setNotice(
        `Mobile re-push completed: ${updated} updated, ` +
        `${alreadyPopulated} already populated, ${failed} failed.`
      )
      await loadReport()
    } catch (e) {
      setError(
        e.response?.data?.message ||
        e.response?.data?.title ||
        `Mobile re-push stopped after processing ${completed} of ${consumerNumbers.length} consumers.`
      )
    } finally {
      setMobileSyncing(false)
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

              const populateBody = (bodyId, rows) => {
                const clonedBody = clonedReport.querySelector(`#${bodyId}`)
                if (!clonedBody) return

                clonedBody.replaceChildren()
                rows.forEach(row => {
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
              populateBody('consumer-exception-list', missing)
              populateBody('consumer-mobile-exception-list', missingMobiles)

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
    },
    {
      label: 'Missing Mobile No. at Consumer Portal',
      value: missingMobiles.length,
      detail: 'Mobile available in Consumer Master',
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
            disabled={loading || !report || Boolean(exporting) || syncing || mobileSyncing}
            className="btn-secondary"
          >
            <Download size={14} />
            {exporting === 'pdf' ? 'Exporting...' : 'Download PDF'}
          </button>
          <button
            onClick={() => exportReport('excel')}
            disabled={loading || !report || Boolean(exporting) || syncing || mobileSyncing}
            className="btn-secondary"
          >
            <Download size={14} />
            {exporting === 'excel' ? 'Exporting...' : 'Excel'}
          </button>
          <button
            onClick={() => exportReport('csv')}
            disabled={loading || !report || Boolean(exporting) || syncing || mobileSyncing}
            className="btn-secondary"
          >
            <Download size={14} />
            {exporting === 'csv' ? 'Exporting...' : 'CSV'}
          </button>
          <button
            onClick={loadReport}
            disabled={loading || syncing || mobileSyncing}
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
          <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-4 mb-5 stagger">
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

          {mobileSyncResult?.failures?.length > 0 && (
            <div className="no-print mb-4 rounded-xl border border-amber-200 bg-amber-50 p-4">
              <p className="text-sm font-semibold text-amber-800 flex items-center gap-2">
                <AlertTriangle size={16} />
                Mobile re-push failures
              </p>
              <div className="mt-2 space-y-1">
                {mobileSyncResult.failures.map(failure => (
                  <p key={failure.consumerNumber} className="text-xs text-amber-700">
                    {failure.consumerNumber}: {failure.reason}
                  </p>
                ))}
              </div>
            </div>
          )}

          {mobileSyncProgress && (
            <div className="no-print mb-4 rounded-xl border border-blue-200 bg-blue-50 p-4" role="status" aria-live="polite">
              <div className="flex items-center justify-between gap-3 text-sm text-blue-800">
                <span>
                  {mobileSyncing ? 'Re-pushing mobile numbers' : 'Mobile re-push progress'}: {mobileSyncProgress.completed.toLocaleString()} / {mobileSyncProgress.total.toLocaleString()} processed
                </span>
                <span>
                  {mobileSyncProgress.updated.toLocaleString()} updated · {mobileSyncProgress.alreadyPopulated.toLocaleString()} already populated · {mobileSyncProgress.failed.toLocaleString()} failed
                </span>
              </div>
              <div className="mt-2 h-2 overflow-hidden rounded-full bg-blue-100">
                <div
                  className="h-full rounded-full bg-blue-600 transition-all"
                  style={{
                    width: `${mobileSyncProgress.total === 0 ? 100 : (mobileSyncProgress.completed / mobileSyncProgress.total) * 100}%`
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
                <div>
                  <label htmlFor="consumer-report-batch-size" className="flex items-center gap-2 text-xs text-gray-500">
                    Batch size
                    <input
                      id="consumer-report-batch-size"
                      type="number"
                      min="1"
                      step="1"
                      value={report1BatchSize}
                      disabled={syncing || mobileSyncing}
                      aria-invalid={!isValidBatchSize(report1BatchSize)}
                      onChange={event => setReport1BatchSize(event.target.value)}
                      className="w-20 rounded-lg border border-gray-200 bg-white px-2 py-1 text-xs"
                    />
                  </label>
                  {!isValidBatchSize(report1BatchSize) && (
                    <span className="text-xs text-red-600" role="alert">
                      Enter a positive whole number.
                    </span>
                  )}
                </div>
                {missing.length > 0 && (
                  <button
                    disabled={syncing || mobileSyncing}
                    onClick={toggleAll}
                    className="text-xs font-semibold text-gray-600 hover:text-gray-900"
                  >
                    {allSelected ? 'Deselect all' : `Select all (${missing.length})`}
                  </button>
                )}
                <button
                  onClick={sync}
                  disabled={!selectedCount || !isValidBatchSize(report1BatchSize) || syncing || mobileSyncing || !canSync}
                  className="btn-primary"
                  style={{
                    background: 'var(--app-accent)',
                    color: 'var(--app-accent-foreground)',
                    opacity: !selectedCount || !isValidBatchSize(report1BatchSize) || syncing || mobileSyncing || !canSync ? 0.55 : 1
                  }}
                >
                  {syncing
                    ? <RefreshCw size={14} className="animate-spin" />
                    : <UploadCloud size={14} />}
                  {canSync
                    ? `Push Selected (${selectedCount})`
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
                        disabled={missing.length === 0 || syncing || mobileSyncing}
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
                <tbody id="consumer-exception-list" className="divide-y divide-gray-50">
                  {pageRows.map(row => (
                    <tr key={row.consumerNumber} className="hover:bg-gray-50/60">
                      <td className="px-4 py-3 consumer-report-select-column">
                        <input
                          type="checkbox"
                          checked={isSelected(selected, row.consumerNumber)}
                          disabled={syncing || mobileSyncing}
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
                  disabled={syncing || mobileSyncing}
                  onChange={event => {
                    setPageSize(Number(event.target.value))
                    setPage(1)
                    setMobilePage(1)
                  }}
                  className="rounded-lg border border-gray-200 bg-white px-2 py-1 text-xs"
                >
                  {[25, 50, 100].map(size => (
                    <option key={size} value={size}>{size}</option>
                  ))}
                </select>
                <button
                  onClick={() => setPage(current => Math.max(1, current - 1))}
                  disabled={page <= 1 || syncing || mobileSyncing}
                  className="btn-secondary px-3 py-1.5 text-xs"
                >
                  Previous
                </button>
                <span className="text-xs text-gray-500">
                  Page {page} of {pageCount}
                </span>
                <button
                  onClick={() => setPage(current => Math.min(pageCount, current + 1))}
                  disabled={page >= pageCount || syncing || mobileSyncing}
                  className="btn-secondary px-3 py-1.5 text-xs"
                >
                  Next
                </button>
              </div>
            </div>
          </div>

          <div className="mt-5 bg-white rounded-xl border border-gray-100 shadow-sm overflow-hidden">
            <div className="px-5 py-4 border-b border-gray-100 flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 className="text-sm font-bold text-gray-800">
                  Report 2 — Missing Mobile No. on Consumer Portal
                </h2>
                <p className="text-xs text-gray-500 mt-1">
                  Portal mobile is blank; mobile is available in Consumer Master. Blank name/address fields will also be filled when available.
                </p>
              </div>
              <div className="flex items-center gap-3 no-print">
                <div>
                  <label htmlFor="consumer-mobile-report-batch-size" className="flex items-center gap-2 text-xs text-gray-500">
                    Batch size
                    <input
                      id="consumer-mobile-report-batch-size"
                      type="number"
                      min="1"
                      step="1"
                      value={report2BatchSize}
                      disabled={syncing || mobileSyncing}
                      aria-invalid={!isValidBatchSize(report2BatchSize)}
                      onChange={event => setReport2BatchSize(event.target.value)}
                      className="w-20 rounded-lg border border-gray-200 bg-white px-2 py-1 text-xs"
                    />
                  </label>
                  {!isValidBatchSize(report2BatchSize) && (
                    <span className="text-xs text-red-600" role="alert">
                      Enter a positive whole number.
                    </span>
                  )}
                </div>
                {missingMobiles.length > 0 && (
                  <button
                    disabled={syncing || mobileSyncing}
                    onClick={toggleAllMobiles}
                    className="text-xs font-semibold text-gray-600 hover:text-gray-900"
                  >
                    {allMobilesSelected ? 'Deselect all' : `Select all (${missingMobiles.length})`}
                  </button>
                )}
                <button
                  onClick={syncMobiles}
                  disabled={!selectedMobileCount || !isValidBatchSize(report2BatchSize) || syncing || mobileSyncing || !canSync}
                  className="btn-primary"
                  style={{
                    background: 'var(--app-accent)',
                    color: 'var(--app-accent-foreground)',
                    opacity: !selectedMobileCount || !isValidBatchSize(report2BatchSize) || syncing || mobileSyncing || !canSync ? 0.55 : 1
                  }}
                >
                  {mobileSyncing
                    ? <RefreshCw size={14} className="animate-spin" />
                    : <UploadCloud size={14} />}
                  {canSync
                    ? `Re-push Selected (${selectedMobileCount})`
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
                        checked={allMobilesSelected}
                        disabled={missingMobiles.length === 0 || syncing || mobileSyncing}
                        onChange={toggleAllMobiles}
                        aria-label="Select all consumers missing portal mobile"
                      />
                    </th>
                    {['Consumer No.', 'Consumer Name', 'Meter No.', 'Install Type', 'Master Mobile'].map(header => (
                      <th
                        key={header}
                        className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide"
                      >
                        {header}
                      </th>
                    ))}
                  </tr>
                </thead>
                <tbody id="consumer-mobile-exception-list" className="divide-y divide-gray-50">
                  {mobilePageRows.map(row => (
                    <tr key={row.consumerNumber} className="hover:bg-gray-50/60">
                      <td className="px-4 py-3 consumer-report-select-column">
                        <input
                          type="checkbox"
                          checked={isSelected(selectedMobiles, row.consumerNumber)}
                          disabled={syncing || mobileSyncing}
                          onChange={() => toggleMobile(row.consumerNumber)}
                          aria-label={`Select consumer ${row.consumerNumber} for mobile re-push`}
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
                        {row.mobileNumber}
                      </td>
                    </tr>
                  ))}
                  {missingMobiles.length === 0 && (
                    <tr>
                      <td colSpan={6} className="px-4 py-12 text-center text-gray-400">
                        <CheckCircle2 size={24} className="mx-auto mb-2 text-emerald-500" />
                        No missing portal mobile numbers with a master mobile available.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
            <div className="pagination no-print flex-wrap gap-3">
              <p className="text-xs text-gray-500">
                Showing {missingMobiles.length === 0 ? 0 : (mobilePage - 1) * pageSize + 1}–{Math.min(mobilePage * pageSize, missingMobiles.length)} of {missingMobiles.length.toLocaleString()} consumers missing portal mobile
              </p>
              <div className="flex items-center gap-2">
                <button
                  onClick={() => setMobilePage(current => Math.max(1, current - 1))}
                  disabled={mobilePage <= 1 || syncing || mobileSyncing}
                  className="btn-secondary px-3 py-1.5 text-xs"
                >
                  Previous
                </button>
                <span className="text-xs text-gray-500">
                  Page {mobilePage} of {mobilePageCount}
                </span>
                <button
                  onClick={() => setMobilePage(current => Math.min(mobilePageCount, current + 1))}
                  disabled={mobilePage >= mobilePageCount || syncing || mobileSyncing}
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
