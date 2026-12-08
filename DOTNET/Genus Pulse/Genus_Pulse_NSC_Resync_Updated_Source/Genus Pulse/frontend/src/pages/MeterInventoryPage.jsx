
import { useState } from 'react'
import { meterInventoryApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import {
  Search, PackageCheck, Loader2, CheckCircle2, Download,
  XCircle, ShieldCheck, Database, AlertTriangle,
  ChevronDown, ChevronRight
} from 'lucide-react'
import { Fragment } from 'react'
import DatabaseLoading from '../components/DatabaseLoading'

const MAX_METERS_PER_REQUEST = 1000

const C = {
  bg:'var(--app-bg)', panel:'var(--app-panel)', panel2:'var(--app-panel2)',
  border:'var(--app-border)', text:'var(--app-text)', dim:'var(--app-dim)',
  teal:'var(--app-accent)', amber:'#d97706',
  green:'#16a34a', red:'var(--app-danger-text)'
}

const parseMeters = value => [...new Set(
  value.split(/[,;\s]+/).map(x=>x.trim()).filter(Boolean)
)]

const getInventoryErrorMessage = (error, operation) => {
  const isChange = operation === 'change'
  if (error.response?.status === 504) {
    return isChange
      ? 'The inventory request timed out. Check the audit log and current meter status before retrying.'
      : 'The asset database did not respond in time. Please try again shortly. If the problem persists, contact support.'
  }

  if (error.response?.status === 503) {
    return isChange
      ? 'The database connection was lost during the inventory request. Review the audit log and current meter status before retrying.'
      : 'The asset database is temporarily unavailable. Please try again shortly.'
  }

  return error.response?.data?.message ||
    error.response?.data?.title ||
    (isChange
      ? 'Inventory operation failed. Check audit logs.'
      : 'Meter inspection failed.')
}

export default function MeterInventoryPage() {
  const { fullName, hasPermission } = useAuthStore()

  const [input,setInput] = useState('')
  const [rows,setRows] = useState([])
  const [selected,setSelected] = useState([])
  const [expanded,setExpanded] = useState([])
  const [loading,setLoading] = useState(false)
  const [processing,setProcessing] = useState(false)
  const [error,setError] = useState('')
  const [notice,setNotice] = useState('')
  const [searched,setSearched] = useState(false)
  const [result,setResult] = useState(null)

  const canExecute = hasPermission('meterinventory:execute')
  const meters = parseMeters(input)

  const search = async (preserveResult = false) => {
  setError('')
  setNotice('')

  if (!preserveResult) {
    setResult(null)
  }

    if (!meters.length) {
      setError('Enter at least one meter number.')
      return
    }

    if (meters.length > MAX_METERS_PER_REQUEST) {
      setError(`Maximum ${MAX_METERS_PER_REQUEST} meters allowed.`)
      return
    }

    if (meters.some(x=>x.length > 50 || /[\x00-\x1F\x7F]/.test(x))) {
      setError('Invalid meter number supplied.')
      return
    }

    setLoading(true)

    try {
      const response = await meterInventoryApi.search(meters)
      const found = response?.items ?? []

      setRows(found)
      setSelected(
        found
          .filter(x=>x.canMoveToInventory)
          .map(x=>x.meterNo)
      )
      setExpanded([])
      setSearched(true)

      setNotice(`${found.length} meter(s) inspected.`)
    } catch(e) {
      setError(getInventoryErrorMessage(e, 'search'))
    } finally {
      setLoading(false)
    }
  }

  const toggle = meter =>
    setSelected(old =>
      old.includes(meter)
        ? old.filter(x=>x!==meter)
        : [...old,meter]
    )

  const toggleExpanded = meter =>
    setExpanded(old =>
      old.includes(meter)
        ? old.filter(x=>x!==meter)
        : [...old,meter]
    )

  const eligible = rows.filter(x=>x.canMoveToInventory)
  const restricted = rows.filter(x=>!x.canMoveToInventory)
  const allSelected =
    eligible.length > 0 &&
    selected.length === eligible.length

  const downloadExcel = async (category, list) => {
    if (!list.length) return

    setError('')
    try {
      const rowsToExport = list.map(row => ({
        meterNo: row.meterNo,
        oldMeterNo: row.oldMeterNo,
        consumerNo: row.consumerNo,
        currentStatus: row.currentStatus,
        isSmToSm: row.isSmToSm,
        canMoveToInventory: row.canMoveToInventory,
        restrictionReason: row.restrictionReason
      }))
      const file = await meterInventoryApi.exportExcel(
        category,
        rowsToExport
      )
      const url = window.URL.createObjectURL(file)
      const link = document.createElement('a')
      link.href = url
      const prefix = category === 'eligible'
        ? 'Eligible'
        : 'Not_Eligible'
      link.download = `${prefix}_Meters_${new Date().toISOString().slice(0, 10)}.xlsx`
      document.body.appendChild(link)
      link.click()
      link.remove()
      window.setTimeout(() => window.URL.revokeObjectURL(url), 1000)
    } catch {
      setError(
        category === 'eligible'
          ? 'Unable to download the eligible meter Excel file.'
          : 'Unable to download the not-eligible meter Excel file.'
      )
    }
  }

  const execute = async () => {
    if (!selected.length || !canExecute) return

    const confirmed = window.confirm(
      `Move ${selected.length} selected meter(s) to Inventory?\n\nRelated records will be deleted according to the approved inventory procedure.`
    )

    if (!confirmed) return

    setProcessing(true)
    setError('')
    setNotice('')

    try {
      const response =
        await meterInventoryApi.changeToInventory(selected)

      setResult(response)

      setNotice(
        `Processed: ${response.totalProcessed ?? 0}, ` +
        `Skipped: ${response.totalSkipped ?? 0}, ` +
        `Failed: ${response.totalFailed ?? 0}`
      )

      // Refresh the inspected state after the operation.
      await search()
    } catch(e) {
      setError(getInventoryErrorMessage(e, 'change'))
    } finally {
      setProcessing(false)
    }
  }

  return (
    <div style={{
      margin:-24,padding:24,minHeight:'100%',
      background:C.bg,color:C.text,
      fontFamily:'Inter,system-ui,sans-serif'
    }}>
      <div style={{
        display:'flex',justifyContent:'space-between',
        alignItems:'center',flexWrap:'wrap',gap:15,
        marginBottom:22
      }}>
        <div>
          <h1 style={{fontSize:22,fontWeight:700}}>
            Meter Status Change to Inventory
          </h1>
          <p style={{fontSize:12,color:C.dim,marginTop:6}}>
            Inspect asset records and perform controlled inventory transition
          </p>
        </div>

        <span style={{fontSize:11,color:C.dim,
          display:'flex',gap:7,alignItems:'center'}}>
          <ShieldCheck size={15} color={C.teal}/>
          {fullName || 'Authorized user'}
        </span>
      </div>

      <section style={{
        background:C.panel,border:`1px solid ${C.border}`,
        borderRadius:14,padding:20,marginBottom:18
      }}>
        <label style={{fontSize:13,fontWeight:650}}>
          Meter Numbers
        </label>

        <textarea
          value={input}
          onChange={e=>setInput(e.target.value)}
          rows={4}
          placeholder={'Enter multiple meter numbers\nExample: 12286994, GE5000031'}
          style={{
            display:'block',width:'100%',marginTop:12,
            padding:13,borderRadius:10,
            border:`1px solid ${C.border}`,
            background:C.panel2,color:C.text,
            resize:'vertical'
          }}
        />

        <div style={{
          display:'flex',justifyContent:'space-between',
          alignItems:'center',marginTop:12,flexWrap:'wrap',gap:10
        }}>
          <span style={{fontSize:11,color:C.dim}}>
            {meters.length} unique meter(s) · Maximum {MAX_METERS_PER_REQUEST}
          </span>

          <button
            onClick={search}
            disabled={loading || !input.trim()}
            style={{
              display:'flex',alignItems:'center',gap:8,
              padding:'10px 16px',borderRadius:9,
              background:C.teal,color:'#fff',fontWeight:700
            }}
          >
            {loading?<Loader2 size={15} className="animate-spin"/>:<Search size={15}/>}
            Inspect Assets
          </button>
        </div>
      </section>

      {error && <div style={{
        padding:12,marginBottom:14,color:'var(--app-danger-text)',
        background:'var(--app-danger-bg)',borderRadius:9,
        display:'flex',gap:8
      }}><XCircle size={16}/>{error}</div>}

      {notice && <div style={{
        padding:12,marginBottom:14,color:C.teal,
        background:'var(--app-accent-soft)',borderRadius:9,
        display:'flex',gap:8
      }}><CheckCircle2 size={16}/>{notice}</div>}

      {result && (
        <section style={{
          padding:15,background:C.panel,
          border:`1px solid ${C.border}`,
          borderRadius:10,marginBottom:15
        }}>
          <h3 style={{fontSize:13,fontWeight:700}}>
            Inventory Execution Result
          </h3>
          <p style={{fontSize:11,color:C.dim,marginTop:6}}>
            Request ID: {result.requestId}
          </p>
          <div style={{
            display:'flex',gap:20,flexWrap:'wrap',
            marginTop:12,fontSize:12
          }}>
            <span>Requested: {result.totalRequested}</span>
            <span style={{color:C.green}}>
              Processed: {result.totalProcessed}
            </span>
            <span style={{color:C.amber}}>
              Skipped: {result.totalSkipped}
            </span>
            <span style={{color:C.red}}>
              Failed: {result.totalFailed}
            </span>
          </div>
        </section>
      )}

      <section style={{
        background:C.panel,border:`1px solid ${C.border}`,
        borderRadius:14,overflow:'hidden'
      }}>
        <div style={{
          padding:16,display:'flex',
          justifyContent:'space-between',
          alignItems:'center',flexWrap:'wrap',gap:12
        }}>
          <div>
            <h2 style={{fontWeight:700,fontSize:14}}>
              Asset Inspection Results
            </h2>
            <p style={{fontSize:11,color:C.dim,marginTop:5}}>
              {eligible.length} eligible of {rows.length} inspected
            </p>
          </div>

          <div style={{display:'flex',gap:12,alignItems:'center'}}>
            {eligible.length > 0 && (
              <button
                onClick={()=>downloadExcel('eligible', eligible)}
                disabled={loading}
                style={{
                  display:'flex',alignItems:'center',gap:7,
                  padding:'8px 12px',borderRadius:8,
                  border:`1px solid ${C.border}`,
                  color:C.text,fontSize:11,fontWeight:650,
                  opacity:loading ? .55 : 1,
                  cursor:loading ? 'not-allowed' : 'pointer'
                }}
              >
                <Download size={14}/>
                Download Eligible Excel
              </button>
            )}
            {eligible.length > 0 && (
              <button
                onClick={()=>setSelected(
                  allSelected ? [] :
                  eligible.map(x=>x.meterNo)
                )}
                style={{color:C.teal,fontSize:11}}
              >
                {allSelected?'Deselect all':'Select all eligible'}
              </button>
            )}

            <button
              onClick={execute}
              disabled={!selected.length || processing || !canExecute}
              style={{
                padding:'9px 13px',borderRadius:8,
                background:'var(--app-accent)',
                color:'var(--app-accent-foreground)',
                fontWeight:750,fontSize:11,
                opacity:!canExecute || !selected.length || processing ? .55 : 1,
                cursor:!canExecute || !selected.length || processing ? 'not-allowed' : 'pointer',
                transition:'opacity 150ms ease'
              }}
            >
              {processing?<Loader2 size={14} className="animate-spin"/>:
                <PackageCheck size={14}/>}
              {' '}Change to Inventory ({selected.length})
            </button>
          </div>
        </div>

        <div style={{overflowX:'auto'}}>
          <table style={{
            width:'100%',minWidth:900,
            borderCollapse:'collapse'
          }}>
            <thead>
              <tr style={{
                background:C.panel2,color:C.dim,
                textAlign:'left',fontSize:10
              }}>
                {[
                  '', 'Meter No','Old Meter No',
                  'Consumer No','Current Status',
                  'SM-to-SM','Action','Details'
                ].map((x,i)=>(
                  <th key={i} style={{padding:12}}>{x}</th>
                ))}
              </tr>
            </thead>

            <tbody>
              {loading && (
                <tr>
                  <td colSpan={8} style={{padding:0}}>
                    <DatabaseLoading message="Inspecting meter assets" />
                  </td>
                </tr>
              )}
              {!loading && eligible.map((r,i)=>(
                <Fragment key={r.meterNo}>
                  <tr key={r.meterNo}
                    style={{borderTop:`1px solid ${C.border}`}}>
                    <td style={{padding:12}}>
                      <input
                        type="checkbox"
                        disabled={!r.canMoveToInventory}
                        checked={selected.includes(r.meterNo)}
                        onChange={()=>toggle(r.meterNo)}
                      />
                    </td>

                    <td style={{padding:12}}>{r.meterNo}</td>
                    <td style={{padding:12}}>{r.oldMeterNo || '—'}</td>
                    <td style={{padding:12}}>{r.consumerNo || '—'}</td>
                    <td style={{padding:12}}>{r.currentStatus || 'Not found'}</td>
                    <td style={{padding:12}}>
                      {r.isSmToSm ? 'YES' : 'NO'}
                    </td>
                    <td style={{padding:12}}>
                      <span style={{color:C.green}}>Eligible</span>
                    </td>
                    <td style={{padding:12}}>
                      <button
                        onClick={()=>toggleExpanded(r.meterNo)}
                        style={{color:C.teal,display:'flex',gap:5}}
                      >
                        {expanded.includes(r.meterNo)
                          ? <ChevronDown size={15}/>
                          : <ChevronRight size={15}/>}
                        View
                      </button>
                    </td>
                  </tr>
               
                  {expanded.includes(r.meterNo) && (
                    <tr key={`${r.meterNo}-details`}>
                      <td colSpan={8} style={{
                        padding:15,background:C.panel2
                      }}>
                        <strong style={{fontSize:12}}>
                          Related Asset Records
                        </strong>

                        <table style={{
                          width:'100%',marginTop:12,
                          fontSize:11,borderCollapse:'collapse'
                        }}>
                          <thead>
                            <tr style={{color:C.dim,textAlign:'left'}}>
                              <th style={{padding:9}}>Table</th>
                              <th style={{padding:9}}>Record Count</th>
                              <th style={{padding:9}}>Details</th>
                            </tr>
                          </thead>
                          <tbody>
                            {(r.tables || []).map(t=>(
                              <tr key={t.tableName}
                                style={{borderTop:`1px solid ${C.border}`}}>
                                <td style={{padding:9}}>{t.tableName}</td>
                                <td style={{padding:9}}>{t.recordCount}</td>
                                <td style={{padding:9}}>
                                  {t.details || '—'}
                                </td>
                              </tr>
                            ))}
                          </tbody>
                        </table>

                        {r.restrictionReason && (
                          <p style={{
                            color:C.amber,fontSize:11,marginTop:10
                          }}>
                            <AlertTriangle size={13}
                              style={{display:'inline',marginRight:5}}/>
                            {r.restrictionReason}
                          </p>
                        )}
                      </td>
                    </tr>
                  )}
                </Fragment>
              ))}


              {!loading && !eligible.length && (
                <tr>
                  <td colSpan={8} style={{
                    padding:40,textAlign:'center',color:C.dim
                  }}>
                    <Database size={24}/>
                    <p style={{marginTop:10}}>
                      {rows.length
                        ? 'No eligible meters. Review the restricted meter list below.'
                        : searched
                          ? 'No matching meter records.'
                          : 'Enter meter numbers and inspect assets.'}
                    </p>
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        <div style={{
          padding:13,borderTop:`1px solid ${C.border}`,
          fontSize:10,color:C.dim,display:'flex',gap:8
        }}>
          <AlertTriangle size={14} color={C.amber}/>
          SM-to-SM meters are excluded. All selected meters are processed
          through the controlled PostgreSQL inventory procedure.
        </div>
      </section>

      {searched && (
        <section style={{
          background:C.panel,border:`1px solid ${C.border}`,
          borderRadius:14,overflow:'hidden',marginTop:18
        }}>
          <div style={{
            padding:16,display:'flex',justifyContent:'space-between',
            alignItems:'center',flexWrap:'wrap',gap:12,
            borderBottom:`1px solid ${C.border}`
          }}>
            <div>
              <h2 style={{fontWeight:700,fontSize:14}}>
                Not Eligible Meters
              </h2>
              <p style={{fontSize:11,color:C.dim,marginTop:5}}>
                {restricted.length} restricted meter(s)
              </p>
            </div>
            <button
              onClick={()=>downloadExcel('not-eligible', restricted)}
              disabled={!restricted.length}
              style={{
                display:'flex',alignItems:'center',gap:7,
                padding:'8px 12px',borderRadius:8,
                border:`1px solid ${C.border}`,
                color:C.text,fontSize:11,fontWeight:650,
                opacity:restricted.length ? 1 : .55,
                cursor:restricted.length ? 'pointer' : 'not-allowed'
              }}
            >
              <Download size={14}/>
              Download Not Eligible Excel
            </button>
          </div>
          {restricted.length > 0 ? (
            <div style={{overflowX:'auto'}}>
              <table style={{
                width:'100%',minWidth:760,borderCollapse:'collapse'
              }}>
                <thead>
                  <tr style={{
                    background:C.panel2,color:C.dim,
                    textAlign:'left',fontSize:10
                  }}>
                    {['Meter No', 'Old Meter No', 'Consumer No', 'Current Status', 'SM-to-SM', 'Restriction Reason'].map(header => (
                      <th key={header} style={{padding:12}}>{header}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {restricted.map(row => (
                    <tr key={row.meterNo} style={{borderTop:`1px solid ${C.border}`}}>
                      <td style={{padding:12}}>{row.meterNo}</td>
                      <td style={{padding:12}}>{row.oldMeterNo || '—'}</td>
                      <td style={{padding:12}}>{row.consumerNo || '—'}</td>
                      <td style={{padding:12}}>{row.currentStatus || 'Not found'}</td>
                      <td style={{padding:12}}>{row.isSmToSm ? 'YES' : 'NO'}</td>
                      <td style={{padding:12,color:C.amber}}>
                        {row.restrictionReason || 'Not eligible for inventory transition.'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p style={{padding:20,fontSize:11,color:C.dim}}>
              No restricted meters were found.
            </p>
          )}
        </section>
      )}
    </div>
  )
}
