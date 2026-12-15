import { useEffect, useMemo, useState } from 'react'
import {
  AlertTriangle,
  ArrowDownToLine,
  CheckCircle2,
  Database,
  FileSpreadsheet,
  LoaderCircle,
  RotateCcw,
  ShieldCheck,
  Upload,
  Workflow
} from 'lucide-react'
import { bulkUpdateApi } from '../api/client'
import { useAuthStore } from '../store/authStore'

const batchSizes = [500, 1000, 2000, 5000, 10000]
const numberText = value => Number(value ?? 0).toLocaleString('en-IN')
const dateText = value => value ? new Date(value).toLocaleString('en-IN') : '—'

function statusStyle(status) {
  if (['Completed', 'Success', 'Validated', 'RolledBack'].includes(status))
    return 'badge-success'
  if (['Failed', 'RollbackConflict', 'PartiallyRolledBack'].includes(status))
    return 'badge-danger'
  if (['Executing', 'Uploaded', 'PartiallyCompleted'].includes(status))
    return 'badge-warning'
  return 'badge-gray'
}

function Metric({ label, value, tone = 'slate' }) {
  const tones = {
    blue: 'from-sky-50 to-white text-sky-700',
    green: 'from-emerald-50 to-white text-emerald-700',
    amber: 'from-amber-50 to-white text-amber-700',
    red: 'from-rose-50 to-white text-rose-700',
    slate: 'from-slate-50 to-white text-slate-700'
  }
  return (
    <div className={`rounded-2xl border border-slate-100 bg-gradient-to-br ${tones[tone]} p-4 shadow-sm`}>
      <div className="text-[11px] font-semibold uppercase tracking-wide text-slate-500">{label}</div>
      <div className="mt-1 text-2xl font-bold tabular-nums">{numberText(value)}</div>
    </div>
  )
}

function saveBlob(blob, filename) {
  const url = window.URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  document.body.appendChild(link)
  link.click()
  link.remove()
  window.setTimeout(() => window.URL.revokeObjectURL(url), 1000)
}

export default function BulkUpdatePage() {
  const { role, selectedProfile, hasPermission } = useAuthStore()
  const [types, setTypes] = useState([])
  const [seeds, setSeeds] = useState([])
  const [updateTypeId, setUpdateTypeId] = useState('')
  const [matchType, setMatchType] = useState('')
  const [targetProfiles, setTargetProfiles] = useState([])
  const [batchSize, setBatchSize] = useState(1000)
  const [file, setFile] = useState(null)
  const [batch, setBatch] = useState(null)
  const [audit, setAudit] = useState([])
  const [loading, setLoading] = useState(true)
  const [working, setWorking] = useState('')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const canUpload = hasPermission('bulkupdate:upload')
  const canExecute = hasPermission('bulkupdate:execute')
  const canRollback = hasPermission('bulkupdate:rollback')
  const isAdministrator = role === 'Administrator'
  const activeType = useMemo(
    () => types.find(item => item.id === updateTypeId),
    [types, updateTypeId]
  )
  const eligibleSeeds = useMemo(
    () => seeds.filter(seed =>
      seed.isConfigured &&
      (updateTypeId !== 'kno' || seed.hasConsumerDatabase)),
    [seeds, updateTypeId]
  )
  const allSeedsSelected =
    eligibleSeeds.length > 0 &&
    eligibleSeeds.every(seed => targetProfiles.includes(seed.id))
  const batchIsReady = batch?.status === 'Validated'
  const canRollbackBatch = ['Completed', 'PartiallyCompleted', 'Failed', 'PartiallyRolledBack']
    .includes(batch?.status)

  const loadAudit = async batchId => {
    try {
      const result = await bulkUpdateApi.getAudit({
        batchId: batchId || undefined,
        page: 1,
        pageSize: 50
      })
      setAudit(result?.items ?? [])
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Unable to load bulk update audit records.')
    }
  }

  useEffect(() => {
    let active = true
    Promise.all([bulkUpdateApi.getTypes(), bulkUpdateApi.getSeeds()])
      .then(([typeOptions, seedOptions]) => {
        if (!active) return
        setTypes(typeOptions ?? [])
        setSeeds(seedOptions ?? [])
        const selected = seedOptions?.find(seed => seed.id === selectedProfile?.id && seed.isConfigured)
        if (selected) setTargetProfiles([selected.id])
        setUpdateTypeId(typeOptions?.[0]?.id ?? '')
      })
      .catch(requestError => {
        if (active)
          setError(requestError.response?.data?.message || 'Unable to load bulk update configuration.')
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => { active = false }
  }, [selectedProfile?.id])

  useEffect(() => {
    const options = activeType?.matchTypes ?? []
    if (!options.some(option => option.id === matchType))
      setMatchType(options[0]?.id ?? '')
  }, [activeType, matchType])

  const refreshBatch = async batchId => {
    const updated = await bulkUpdateApi.status(batchId)
    setBatch(updated)
    return updated
  }

  const chooseAllSeeds = checked => {
    setTargetProfiles(checked ? eligibleSeeds.map(seed => seed.id) : [])
  }

  const toggleSeed = id => {
    setTargetProfiles(current =>
      current.includes(id)
        ? current.filter(profileId => profileId !== id)
        : [...current, id]
    )
  }

  const upload = async event => {
    event.preventDefault()
    if (!file || !updateTypeId || !targetProfiles.length || !canUpload) return

    setWorking('upload')
    setError('')
    setNotice('')
    setBatch(null)
    setAudit([])
    try {
      const data = new FormData()
      data.append('file', file)
      data.append('updateTypeId', updateTypeId)
      data.append('matchType', matchType)
      data.append('batchSize', String(batchSize))
      targetProfiles.forEach(profileId => data.append('targetProfileIds', profileId))
      const result = await bulkUpdateApi.upload(data)
      setBatch(result)
      setNotice(`Uploaded ${numberText(result.totalRecords / targetProfiles.length)} input rows for ${targetProfiles.length} seed(s). Validate before execution.`)
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Upload failed. Verify the workbook columns and file type.')
    } finally {
      setWorking('')
    }
  }

  const validate = async () => {
    if (!batch || !canUpload) return
    setWorking('validate')
    setError('')
    setNotice('')
    try {
      const result = await bulkUpdateApi.validate(batch.batchId)
      setBatch(result)
      await loadAudit(result.batchId)
      setNotice(
        `Validation finished: ${numberText(result.successRecords)} ready, ` +
        `${numberText(result.failedRecords)} failed, ` +
        `${numberText(result.duplicateRecords)} duplicate.`
      )
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Unable to validate this batch.')
    } finally {
      setWorking('')
    }
  }

  const execute = async () => {
    if (!batch || !batchIsReady || !canExecute) return
    const selected = seeds.filter(seed => batch.targetProfiles.includes(seed.id))
    const includesProduction = selected.some(seed =>
      seed.targetEnvironment?.toLowerCase().includes('prod'))
    const confirmation = includesProduction
      ? 'This batch targets production. Confirm the validation results and execute the updates?'
      : `Execute ${numberText(batch.pendingRecords)} validated row(s) across ${selected.length} selected seed(s)?`
    if (!window.confirm(confirmation)) return

    setWorking('execute')
    setError('')
    setNotice('')
    const pollId = window.setInterval(() => {
      bulkUpdateApi.status(batch.batchId)
        .then(setBatch)
        .catch(requestError => {
          setError(requestError.response?.data?.message || 'Unable to refresh batch progress.')
        })
    }, 1500)
    try {
      const result = await bulkUpdateApi.execute(batch.batchId)
      setBatch(result)
      await loadAudit(result.batchId)
      setNotice(
        `Execution finished: ${numberText(result.successRecords)} succeeded, ` +
        `${numberText(result.failedRecords)} failed.`
      )
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Execution failed. Review the batch status and audit.')
      await refreshBatch(batch.batchId).catch(() => {})
    } finally {
      window.clearInterval(pollId)
      setWorking('')
    }
  }

  const rollback = async () => {
    if (!batch || !canRollback || !canRollbackBatch) return
    if (!window.confirm(
      `Roll back successful changes from batch ${batch.batchId}? Rows changed since execution will be skipped and reported.`
    )) return

    setWorking('rollback')
    setError('')
    setNotice('')
    try {
      const result = await bulkUpdateApi.rollback(batch.batchId)
      setBatch(result)
      await loadAudit(result.batchId)
      setNotice(result.status === 'RolledBack'
        ? 'Rollback completed. Conflicting rows were left unchanged.'
        : `Rollback finished with status ${result.status}. Review the audit report.`)
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Rollback failed.')
    } finally {
      setWorking('')
    }
  }

  const downloadTemplate = async () => {
    setError('')
    try {
      saveBlob(await bulkUpdateApi.template(), 'Bulk_Data_Update_Template.xlsx')
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Unable to download the template.')
    }
  }

  const downloadReport = async (type, format) => {
    if (!batch) return
    setError('')
    try {
      const report = await bulkUpdateApi.report(batch.batchId, type, format)
      saveBlob(report, `Bulk_Update_${type}_${batch.batchId}.${format}`)
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Unable to export the report.')
    }
  }

  if (loading) {
    return <div className="loading-state"><LoaderCircle className="mr-2 animate-spin" size={18} />Loading bulk update configuration…</div>
  }

  return (
    <div className="space-y-5 pb-8">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="mb-1 flex items-center gap-2 text-xs font-semibold uppercase tracking-[0.18em] text-sky-600">
            <Workflow size={15} /> Operations utility
          </div>
          <h1 className="page-title">Bulk Data Update Management</h1>
          <p className="page-subtitle">Stage, validate, execute, audit, and safely reverse MDM data corrections.</p>
        </div>
        <button type="button" className="btn-secondary" onClick={downloadTemplate}>
          <ArrowDownToLine size={16} /> Download template
        </button>
      </header>

      <div className="flex items-start gap-3 rounded-2xl border border-amber-200 bg-gradient-to-r from-amber-50 to-white p-4 text-sm text-amber-900 shadow-sm">
        <ShieldCheck className="mt-0.5 shrink-0 text-amber-600" size={18} />
        <div>
          <div className="font-bold">Production safety is enabled</div>
          <p className="mt-0.5 text-amber-800">
            Every file is staged and validated first. Production execution is restricted to Administrators.
            Missing records are reported; this workflow does not auto-create or seed consumers.
          </p>
        </div>
      </div>

      {error && (
        <div role="alert" className="flex items-start gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">
          <AlertTriangle className="mt-0.5 shrink-0" size={17} /> {error}
        </div>
      )}
      {notice && (
        <div role="status" className="flex items-start gap-2 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
          <CheckCircle2 className="mt-0.5 shrink-0" size={17} /> {notice}
        </div>
      )}

      <form className="dashboard-panel space-y-5 p-5" onSubmit={upload}>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h2 className="text-lg font-bold text-slate-800">1. Configure and stage file</h2>
            <p className="mt-0.5 text-sm text-slate-500">Maximum 300,000 data rows per upload; split larger workbooks.</p>
          </div>
          {isAdministrator && <span className="badge-info"><ShieldCheck size={13} /> Administrator</span>}
        </div>

        <div className="grid gap-4 md:grid-cols-3">
          <label>
            <span className="label">Update type</span>
            <select className="input" value={updateTypeId} onChange={event => setUpdateTypeId(event.target.value)} required>
              {types.map(type => <option key={type.id} value={type.id}>{type.label}</option>)}
            </select>
            {activeType?.description && <span className="mt-1 block text-xs text-slate-500">{activeType.description}</span>}
          </label>
          <label>
            <span className="label">Match criteria</span>
            <select className="input" value={matchType} onChange={event => setMatchType(event.target.value)} required>
              {(activeType?.matchTypes ?? []).map(option =>
                <option key={option.id} value={option.id}>{option.label}</option>
              )}
            </select>
            {!activeType?.matchTypes?.length && <span className="mt-1 block text-xs text-amber-700">No active matching configuration. Ask a DBA to register a mapping.</span>}
          </label>
          <label>
            <span className="label">Batch size</span>
            <select className="input" value={batchSize} onChange={event => setBatchSize(Number(event.target.value))}>
              {batchSizes.map(size => <option key={size} value={size}>{numberText(size)} rows</option>)}
            </select>
          </label>
        </div>

        <div>
          <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
            <div>
              <span className="label mb-0">Target database seeds</span>
              <span className="text-xs text-slate-500">Each selected seed is processed independently.</span>
            </div>
            <label className="flex cursor-pointer items-center gap-2 text-sm font-semibold text-slate-700">
              <input
                type="checkbox"
                checked={allSeedsSelected}
                onChange={event => chooseAllSeeds(event.target.checked)}
                disabled={!eligibleSeeds.length || !canUpload}
              />
              All configured seeds
            </label>
          </div>
          <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
            {seeds.map(seed => {
              const eligible = seed.isConfigured && (updateTypeId !== 'kno' || seed.hasConsumerDatabase)
              return (
                <label
                  key={seed.id}
                  className={`flex items-center gap-3 rounded-xl border p-3 transition ${
                    targetProfiles.includes(seed.id)
                      ? 'border-sky-300 bg-sky-50 shadow-sm'
                      : 'border-slate-200 bg-white'
                  } ${eligible ? 'cursor-pointer' : 'cursor-not-allowed opacity-45'}`}
                >
                  <input
                    type="checkbox"
                    checked={targetProfiles.includes(seed.id)}
                    disabled={!eligible || !canUpload}
                    onChange={() => toggleSeed(seed.id)}
                  />
                  <Database size={16} className="shrink-0 text-sky-600" />
                  <span className="min-w-0">
                    <span className="block truncate text-sm font-semibold text-slate-800">
                      {seed.projectName} ({seed.id} · {seed.targetEnvironment})
                    </span>
                    <span className="block text-xs text-slate-500">
                      {eligible ? 'MDMS ready' : !seed.isConfigured ? 'MDMS not configured' : 'Consumer database not configured'}
                    </span>
                  </span>
                </label>
              )
            })}
          </div>
        </div>

        <div className="grid gap-4 md:grid-cols-[1fr_auto] md:items-end">
          <label>
            <span className="label">Excel or CSV file</span>
            <span className="flex items-center gap-3 rounded-xl border border-dashed border-sky-300 bg-sky-50/60 px-4 py-4">
              <FileSpreadsheet className="shrink-0 text-emerald-600" size={22} />
              <span className="min-w-0 flex-1">
                <input
                  className="block w-full text-sm file:mr-3 file:rounded-lg file:border-0 file:bg-white file:px-3 file:py-1.5 file:font-semibold file:text-sky-700"
                  type="file"
                  accept=".xls,.xlsx,.csv"
                  onChange={event => setFile(event.target.files?.[0] ?? null)}
                  disabled={!canUpload}
                />
                <span className="mt-1 block text-xs text-slate-500">Accepted: XLS, XLSX, CSV. Spreadsheet SQL content is never executed.</span>
              </span>
            </span>
          </label>
          <button
            className="btn-primary justify-center bg-sky-600 hover:bg-sky-700"
            type="submit"
            disabled={!canUpload || working !== '' || !file || !targetProfiles.length || !activeType?.matchTypes?.length}
          >
            {working === 'upload' ? <LoaderCircle className="animate-spin" size={16} /> : <Upload size={16} />}
            Stage upload
          </button>
        </div>
      </form>

      {batch && (
        <section className="dashboard-panel space-y-4 p-5">
          <div className="flex flex-wrap items-start justify-between gap-3">
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="text-lg font-bold text-slate-800">2. Review batch</h2>
                <span className={statusStyle(batch.status)}>{batch.status}</span>
              </div>
              <p className="mt-1 text-sm text-slate-500">
                {batch.fileName} · Batch <span className="font-mono text-xs">{batch.batchId}</span>
              </p>
              <p className="mt-1 text-xs text-slate-500">
                Seeds: {batch.targetProfiles.join(', ')} · Uploaded {dateText(batch.uploadedAtUtc)}
              </p>
            </div>
            <div className="flex flex-wrap gap-2">
              <button className="btn-secondary" type="button" onClick={() => downloadReport('failures', 'xlsx')}>
                Failures XLSX
              </button>
              <button className="btn-secondary" type="button" onClick={() => downloadReport('duplicates', 'csv')}>
                Duplicates CSV
              </button>
            </div>
          </div>

          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-5">
            <Metric label="Uploaded rows" value={batch.totalRecords} tone="blue" />
            <Metric label="Success" value={batch.successRecords} tone="green" />
            <Metric label="Failed" value={batch.failedRecords} tone="red" />
            <Metric label="Duplicates" value={batch.duplicateRecords} tone="amber" />
            <Metric label="Pending" value={batch.pendingRecords} />
          </div>

          <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-100 bg-slate-50/70 px-4 py-3">
            <div className="text-sm text-slate-600">
              Batch progress: <strong className="text-slate-800">{numberText(batch.currentBatch)} / {numberText(batch.totalBatches)}</strong>
              {batch.processingTimeMs != null && <> · Processing time: {numberText(batch.processingTimeMs)} ms</>}
              {batch.lastError && <p className="mt-1 text-xs text-red-700">{batch.lastError}</p>}
            </div>
            <div className="flex flex-wrap gap-2">
              <button
                className="btn-secondary"
                type="button"
                disabled={!canUpload || working !== '' || batch.status === 'Executing'}
                onClick={validate}
              >
                {working === 'validate' ? <LoaderCircle className="animate-spin" size={15} /> : <CheckCircle2 size={15} />}
                Validate
              </button>
              <button
                className="btn-primary justify-center bg-emerald-600 hover:bg-emerald-700"
                type="button"
                disabled={!canExecute || !batchIsReady || working !== '' || batch.pendingRecords === 0}
                onClick={execute}
              >
                {working === 'execute' ? <LoaderCircle className="animate-spin" size={15} /> : <Workflow size={15} />}
                Execute validated rows
              </button>
              <button
                className="btn-danger"
                type="button"
                disabled={!canRollback || !canRollbackBatch || working !== ''}
                onClick={rollback}
              >
                {working === 'rollback' ? <LoaderCircle className="animate-spin" size={15} /> : <RotateCcw size={15} />}
                Roll back
              </button>
            </div>
          </div>
        </section>
      )}

      {batch && (
        <section className="dashboard-panel overflow-hidden">
          <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 px-5 py-4">
            <div>
              <h2 className="font-bold text-slate-800">Audit trail</h2>
              <p className="text-xs text-slate-500">Most recent staged validation and execution records for this batch.</p>
            </div>
            <button type="button" className="btn-secondary" onClick={() => downloadReport('audit', 'xlsx')}>
              <ArrowDownToLine size={15} /> Audit report
            </button>
          </div>
          {audit.length === 0 ? (
            <div className="empty-state py-10 text-sm">Audit rows appear after validation or execution.</div>
          ) : (
            <div className="table-wrap rounded-none">
              <table className="table">
                <thead>
                  <tr>
                    <th>Processed</th><th>Seed</th><th>Row</th><th>Match value</th>
                    <th>Old value</th><th>New value</th><th>Status</th><th>Details</th>
                  </tr>
                </thead>
                <tbody>
                  {audit.map(item => (
                    <tr key={item.id}>
                      <td>{dateText(item.processDate)}</td>
                      <td>{item.profileId}</td>
                      <td>{numberText(item.rowNumber)}</td>
                      <td className="font-mono text-xs">{item.matchValue}</td>
                      <td className="font-mono text-xs">{item.oldValue || '—'}</td>
                      <td className="font-mono text-xs">{item.newValue}</td>
                      <td><span className={statusStyle(item.status)}>{item.status}</span></td>
                      <td className="max-w-[320px] truncate" title={item.errorMessage || item.remarks}>
                        {item.errorMessage || item.remarks || '—'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}
    </div>
  )
}
