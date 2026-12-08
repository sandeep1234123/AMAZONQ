
import { useMemo, useState } from 'react'
import { nscUbsApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import {
  Search, RefreshCw, Loader2, CheckCircle2,
  XCircle, Database, ShieldCheck, AlertTriangle
} from 'lucide-react'
import DatabaseLoading from '../components/DatabaseLoading'

const C = {
  bg:'var(--app-bg)', panel:'var(--app-panel)', panel2:'var(--app-panel2)',
  border:'var(--app-border)', text:'var(--app-text)', dim:'var(--app-dim)',
  teal:'var(--app-accent)', amber:'#d97706',
  green:'#16a34a', red:'var(--app-danger-text)'
}

const parseValues = v => [...new Set(
  v.split(/[,;\s]+/).map(x => x.trim()).filter(Boolean)
)]

const dateText = v =>
  v ? new Date(v).toLocaleString('en-IN') : '—'

export default function NscUbsPage() {
  const { fullName, hasPermission } = useAuthStore()

  const [searchType, setSearchType] = useState('CONSUMER')
  const [input, setInput] = useState('')
  const [rows, setRows] = useState([])
  const [selected, setSelected] = useState([])
  const [loading, setLoading] = useState(false)
  const [repushing, setRepushing] = useState(false)
  const [searched, setSearched] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const values = useMemo(() => parseValues(input), [input])
  const canExecute = hasPermission('nsc:ubs:execute')

  const search = async () => {
    setError('')
    setNotice('')

    if (!values.length) {
      setError('Enter at least one Consumer No or Meter No.')
      return
    }

    if (values.length > 200) {
      setError('Maximum 200 identifiers allowed.')
      return
    }

    if (values.some(x => x.length > 50 || /[\x00-\x1F\x7F]/.test(x))) {
      setError('One or more identifiers are invalid.')
      return
    }

    setLoading(true)

    try {
      const result = await nscUbsApi.search(values, searchType)
      const found = result?.items ?? []

      setRows(found)
      setSelected(found.map(x => x.mtrno ?? x.Mtrno))
      setSearched(true)

      setNotice(
        `${found.length} meter installation record(s) found.`
      )
    } catch (e) {
      setError(
        e.response?.data?.message ||
        e.response?.data?.title ||
        'Unable to search UBS records.'
      )
    } finally {
      setLoading(false)
    }
  }

  const toggle = meter =>
    setSelected(old =>
      old.includes(meter)
        ? old.filter(x => x !== meter)
        : [...old, meter]
    )

  const allSelected =
    rows.length > 0 && selected.length === rows.length

  const repush = async () => {
    if (!selected.length || !canExecute) return

    const confirmed = window.confirm(
      `Reset UBS synchronization for ${selected.length} selected meter installation record(s)?`
    )

    if (!confirmed) return

    setRepushing(true)
    setError('')
    setNotice('')

    try {
      const result = await nscUbsApi.repush(
        selected,
        'METER'
      )

      setNotice(
        `${result.totalUpdated ?? 0} record(s) marked for UBS repush. Request: ${result.requestId}`
      )

      setInput(selected.join('\n'))
      setSearchType('METER')
      setSelected([])
      setRows([])
      setSearched(false)
    } catch (e) {
      setError(
        e.response?.data?.message ||
        e.response?.data?.title ||
        'UBS repush failed.'
      )
    } finally {
      setRepushing(false)
    }
  }

  return (
    <div
      style={{
        margin:-24, padding:24, minHeight:'100%',
        background:C.bg, color:C.text,
        fontFamily:'Inter,system-ui,sans-serif'
      }}
    >
      <div style={{
        display:'flex', justifyContent:'space-between',
        alignItems:'center', flexWrap:'wrap',
        gap:15, marginBottom:22
      }}>
        <div>
          <h1 style={{fontSize:22,fontWeight:700}}>
            NSC Repush to UBS
          </h1>
          <p style={{color:C.dim,fontSize:12,marginTop:6}}>
            Bulk UBS synchronization reset and audit
          </p>
        </div>

        <span style={{
          color:C.dim,fontSize:11,
          display:'flex',alignItems:'center',gap:7
        }}>
          <ShieldCheck size={15} color={C.teal}/>
          {fullName || 'Authorized user'}
        </span>
      </div>

      <section style={{
        background:C.panel, border:`1px solid ${C.border}`,
        borderRadius:14,padding:20,marginBottom:18
      }}>
        <label style={{fontSize:13,fontWeight:650}}>
          Search by
        </label>

        <div style={{
          display:'flex',gap:10,marginTop:12,
          marginBottom:15,flexWrap:'wrap'
        }}>
          {[
            ['CONSUMER','Consumer No'],
            ['METER','Meter No']
          ].map(([value,label]) => (
            <button
              key={value}
              onClick={() => {
                setSearchType(value)
                setRows([])
                setSelected([])
                setSearched(false)
              }}
              style={{
                padding:'9px 15px',borderRadius:8,
                background:searchType === value ? C.teal : C.panel2,
                color:searchType === value ? 'var(--app-accent-foreground)' : C.text,
                fontWeight:650,fontSize:12
              }}
            >
              {label}
            </button>
          ))}
        </div>

        <textarea
          value={input}
          onChange={e=>setInput(e.target.value)}
          rows={4}
          placeholder="Enter multiple identifiers separated by comma, space, semicolon or newline"
          style={{
            width:'100%',background:C.panel2,
            color:C.text,border:`1px solid ${C.border}`,
            borderRadius:10,padding:13,resize:'vertical'
          }}
        />

        <div style={{
          display:'flex',justifyContent:'space-between',
          alignItems:'center',marginTop:12,flexWrap:'wrap',gap:10
        }}>
          <span style={{fontSize:11,color:C.dim}}>
            {values.length} unique identifier(s) · Maximum 200
          </span>

          <button
            onClick={search}
            disabled={loading || !input.trim()}
            style={{
              padding:'10px 16px',borderRadius:9,
              background:C.teal,color:'#fff',
              fontWeight:700,display:'flex',gap:8,
              alignItems:'center'
            }}
          >
            {loading ? <Loader2 size={15} className="animate-spin"/> : <Search size={15}/>}
            Search Records
          </button>
        </div>
      </section>

      {error && (
        <div style={{
          padding:12,marginBottom:14,color:'var(--app-danger-text)',
          background:'var(--app-danger-bg)',
          borderRadius:9,display:'flex',gap:8
        }}>
          <XCircle size={16}/>{error}
        </div>
      )}

      {notice && (
        <div style={{
          padding:12,marginBottom:14,color:C.teal,
          background:'var(--app-accent-soft)',
          borderRadius:9,display:'flex',gap:8
        }}>
          <CheckCircle2 size={16}/>{notice}
        </div>
      )}

      <section style={{
        background:C.panel,border:`1px solid ${C.border}`,
        borderRadius:14,overflow:'hidden'
      }}>
        <div style={{
          padding:16,display:'flex',
          justifyContent:'space-between',
          alignItems:'center',gap:10,flexWrap:'wrap'
        }}>
          <div>
            <h2 style={{fontWeight:700,fontSize:14}}>
              Meter Installation Results
            </h2>
            <p style={{fontSize:11,color:C.dim,marginTop:5}}>
              {rows.length} matching records
            </p>
          </div>

          <div style={{display:'flex',gap:12,alignItems:'center'}}>
            {rows.length > 0 && (
              <button
                onClick={() => setSelected(
                  allSelected ? [] :
                  rows.map(x=>x.mtrno ?? x.Mtrno)
                )}
                style={{color:C.teal,fontSize:11}}
              >
                {allSelected ? 'Deselect all' : 'Select all'}
              </button>
            )}

            <button
              onClick={repush}
              disabled={!selected.length || repushing || !canExecute}
              style={{
                padding:'9px 13px',borderRadius:8,
                background:'var(--app-accent)',
                color:'var(--app-accent-foreground)',
                fontWeight:750,fontSize:11,
                opacity:!canExecute || !selected.length || repushing ? .55 : 1,
                cursor:!canExecute || !selected.length || repushing ? 'not-allowed' : 'pointer',
                transition:'opacity 150ms ease'
              }}
            >
              {repushing
                ? <><Loader2 size={14} className="animate-spin" /> Processing...</>
                : `Repush selected (${selected.length})`}
            </button>
          </div>
        </div>

        <div style={{overflowX:'auto'}}>
          <table style={{
            width:'100%',minWidth:850,
            borderCollapse:'collapse'
          }}>
            <thead>
              <tr style={{
                background:C.panel2,color:C.dim,
                textAlign:'left',fontSize:10
              }}>
                {[
                  '', 'Meter No','Consumer No',
                  'UBS Sync Required','UBS Remarks',
                  'UBS Sync Date'
                ].map((x,i)=>(
                  <th key={i} style={{padding:13}}>{x}</th>
                ))}
              </tr>
            </thead>

            <tbody>
              {loading && (
                <tr>
                  <td colSpan={6} style={{padding:0}}>
                    <DatabaseLoading message="Searching UBS records" />
                  </td>
                </tr>
              )}
              {!loading && rows.map((r,i)=>{
                const meter = r.mtrno ?? r.Mtrno
                return (
                  <tr key={`${meter}-${i}`}
                    style={{borderTop:`1px solid ${C.border}`}}>
                    <td style={{padding:13}}>
                      <input
                        type="checkbox"
                        checked={selected.includes(meter)}
                        onChange={()=>toggle(meter)}
                      />
                    </td>
                    <td style={{padding:13}}>{meter}</td>
                    <td style={{padding:13}}>
                      {r.consumno ?? r.Consumno ?? '—'}
                    </td>
                    <td style={{padding:13}}>
                      {String(r.ubsSyncRequired ?? r.UbsSyncRequired ?? '—')}
                    </td>
                    <td style={{padding:13}}>
                      {r.ubsSyncRemarks ?? r.UbsSyncRemarks ?? '—'}
                    </td>
                    <td style={{padding:13}}>
                      {dateText(r.ubsSyncDate ?? r.UbsSyncDate)}
                    </td>
                  </tr>
                )
              })}

              {!loading && !rows.length && (
                <tr>
                  <td colSpan={6} style={{
                    padding:40,textAlign:'center',color:C.dim
                  }}>
                    <Database size={24}/>
                    <p style={{marginTop:10}}>
                      {searched
                        ? 'No matching records.'
                        : 'Search using Consumer No or Meter No.'}
                    </p>
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        <div style={{
          padding:13,borderTop:`1px solid ${C.border}`,
          color:C.dim,fontSize:10,
          display:'flex',gap:8,alignItems:'center'
        }}>
          <AlertTriangle size={14} color={C.amber}/>
          Repush resets remarks and date and sets UBS sync required to TRUE.
        </div>
      </section>
    </div>
  )
}
