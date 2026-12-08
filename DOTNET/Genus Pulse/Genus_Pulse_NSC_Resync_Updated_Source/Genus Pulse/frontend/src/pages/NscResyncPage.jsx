import { useMemo, useState } from 'react'
import { nscResyncApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import { Search, RefreshCw, AlertTriangle, CheckCircle2, XCircle, Loader2, Database, ShieldCheck } from 'lucide-react'
import DatabaseLoading from '../components/DatabaseLoading'

const C = { bg:'var(--app-bg)', panel:'var(--app-panel)', panel2:'var(--app-panel2)', border:'var(--app-border)', text:'var(--app-text)', dim:'var(--app-dim)', teal:'var(--app-accent)', amber:'#d97706', green:'#16a34a', red:'var(--app-danger-text)' }
const parseIds = value => [...new Set(value.split(/[,;\s]+/).map(x => x.trim()).filter(Boolean))]
const validId = (id) =>
    typeof id === 'string' &&
    id.trim().length > 0 &&
    id.trim().length <= 30 &&
    !/[\u0000-\u001F\u007F]/.test(id)
const dateText = value => value ? new Date(value).toLocaleString('en-IN') : '—'

export default function NscResyncPage() {
  const { fullName, hasPermission } = useAuthStore()
  const canExecute = hasPermission('nsc:resync:execute')
  const [input,setInput] = useState('')
  const [rows,setRows] = useState([])
  const [selected,setSelected] = useState([])
  const [loading,setLoading] = useState(false)
  const [repushing,setRepushing] = useState(false)
  const [error,setError] = useState('')
  const [notice,setNotice] = useState('')
  const [searched,setSearched] = useState(false)
  const ids = useMemo(() => parseIds(input), [input])
  const invalid = ids.filter(x => !validId(x))

  const search = async () => {
    setError(''); setNotice('')
    if (!ids.length) { setError('Enter at least one application ID.'); return }
    if (invalid.length) { setError(`Invalid application ID(s): ${invalid.join(', ')}. Use digits only.`); return }
    if (ids.length > 200) { setError('Maximum 200 application IDs are allowed per request.'); return }
    setLoading(true)
    try {
      const result = await nscResyncApi.search(ids)
      const found = result?.items ?? result?.Items ?? []
      setRows(found)
      setSelected(found.map(x => x.applicationId ?? x.ApplicationId))
      setSearched(true)
      setNotice(found.length ? `${found.length} of ${ids.length} application(s) found.` : 'No matching NSC applications were found.')
    } catch (e) { setError(e.response?.data?.message || e.response?.data?.title || 'Unable to search NSC records. Check API and database configuration.') }
    finally { setLoading(false) }
  }
  const toggle = id => setSelected(s => s.includes(id) ? s.filter(x => x !== id) : [...s,id])
  const allSelected = rows.length > 0 && selected.length === rows.length
  const repush = async () => {
    if (!selected.length) return
    if (!window.confirm(`Reset WFM sync fields for ${selected.length} selected NSC application(s)? This marks them for resynchronization.`)) return
    setRepushing(true); setError(''); setNotice('')
    try {
      const result = await nscResyncApi.repush(selected)
      const updated = result?.updatedApplicationIds ?? result?.UpdatedApplicationIds ?? []
      setNotice(`${updated.length} record(s) marked for WFM resynchronization. This confirms the database flag reset, not downstream WFM delivery.`)
      await search()
    } catch (e) { setError(e.response?.data?.message || e.response?.data?.title || 'Repush request failed.') }
    finally { setRepushing(false) }
  }
  return <div style={{minHeight:'100%',background:C.bg,color:C.text,margin:-24,padding:24,fontFamily:'Inter,system-ui,sans-serif'}}>
    <div style={{display:'flex',justifyContent:'space-between',alignItems:'center',gap:16,flexWrap:'wrap',marginBottom:22}}>
      <div><div style={{display:'flex',alignItems:'center',gap:10}}><div style={{width:38,height:38,borderRadius:12,background:'rgba(63,169,160,.15)',display:'grid',placeItems:'center',color:C.teal}}><RefreshCw size={19}/></div><h1 style={{fontSize:22,fontWeight:700}}>NSC Resync to WFM</h1></div><p style={{color:C.dim,fontSize:12,marginTop:7}}>Bulk application lookup and controlled resynchronization request</p></div>
      <div style={{color:C.dim,fontSize:11,display:'flex',alignItems:'center',gap:7}}><ShieldCheck size={15} color={C.teal}/> Authorized operation · User: {fullName || '—'}</div>
    </div>
    <section style={{background:C.panel,border:`1px solid ${C.border}`,borderRadius:14,padding:20,marginBottom:18}}>
      <div style={{display:'flex',justifyContent:'space-between',alignItems:'center',marginBottom:12}}><label style={{fontWeight:650,fontSize:13}}>Application IDs</label><span style={{color:C.dim,fontSize:11}}>{ids.length} unique ID(s) · Maximum 200</span></div>
      <textarea value={input} onChange={e=>setInput(e.target.value)} rows={3} placeholder={'Paste application IDs separated by commas\nExample: 1201130001587, 1201130001588'} style={{width:'100%',resize:'vertical',background:C.panel2,border:`1px solid ${C.border}`,borderRadius:10,padding:13,color:C.text,fontSize:13,outline:'none',fontFamily:'ui-monospace,monospace'}}/>
      <div style={{display:'flex',justifyContent:'space-between',alignItems:'center',gap:12,flexWrap:'wrap',marginTop:12}}><span style={{color:C.dim,fontSize:11}}>Comma, whitespace, semicolon or newline separated · Numeric IDs only</span><button onClick={search} disabled={loading||!input.trim()} style={{display:'inline-flex',alignItems:'center',gap:8,padding:'10px 16px',borderRadius:9,background:C.teal,color:'#fff',fontWeight:700,fontSize:12,opacity:(loading||!input.trim()) ? .5 : 1,cursor:'pointer'}}>{loading?<Loader2 size={15} className="animate-spin"/>:<Search size={15}/>} Search NSC Records</button></div>
    </section>
    {error && <div style={{padding:12,borderRadius:10,background:'var(--app-danger-bg)',border:'1px solid var(--app-danger-text)',color:C.red,fontSize:12,marginBottom:14,display:'flex',gap:8}}><XCircle size={16}/>{error}</div>}
    {notice && <div style={{padding:12,borderRadius:10,background:'var(--app-accent-soft)',border:'1px solid var(--app-accent)',color:C.teal,fontSize:12,marginBottom:14,display:'flex',gap:8}}><CheckCircle2 size={16}/>{notice}</div>}
    <section style={{background:C.panel,border:`1px solid ${C.border}`,borderRadius:14,overflow:'hidden'}}>
      <div style={{padding:'15px 18px',display:'flex',justifyContent:'space-between',alignItems:'center',gap:12,flexWrap:'wrap',borderBottom:`1px solid ${C.border}`}}><div><h2 style={{fontSize:14,fontWeight:700}}>NSC Application Records</h2><p style={{color:C.dim,fontSize:11,marginTop:4}}>{searched?`${rows.length} matching record(s)`:'Search application IDs to load records'}</p></div><div style={{display:'flex',alignItems:'center',gap:10}}>{rows.length>0&&<button onClick={()=>setSelected(allSelected?[]:rows.map(r=>r.applicationId??r.ApplicationId))} style={{color:C.teal,fontSize:11,fontWeight:650}}>{allSelected?'Deselect all':'Select all'}</button>}<button onClick={repush} disabled={!selected.length||repushing||!rows.length||!canExecute} style={{display:'inline-flex',alignItems:'center',gap:8,padding:'9px 13px',borderRadius:9,background:'var(--app-accent)',color:'var(--app-accent-foreground)',fontWeight:750,fontSize:11,opacity:!canExecute || !selected.length || repushing ? 0.55 : 1,cursor:!canExecute||!selected.length||repushing?'not-allowed':'pointer',transition:'opacity 150ms ease'}}>{repushing?<Loader2 size={14} className="animate-spin"/>:<RefreshCw size={14}/>} {canExecute ? `Repush selected (${selected.length})` : 'Repush permission required'}</button></div></div>
      <div style={{overflowX:'auto'}}><table style={{width:'100%',borderCollapse:'collapse',minWidth:850}}><thead><tr style={{background:C.panel2,color:C.dim,textAlign:'left',fontSize:10,textTransform:'uppercase',letterSpacing:'.7px'}}>{['','Application ID','Sync Required','Sync Remarks','Sync Date','Attempt Count'].map((h,i)=><th key={i} style={{padding:'12px 14px',fontWeight:650}}>{h}</th>)}</tr></thead><tbody>
        {loading && <tr><td colSpan={6} style={{padding:0}}><DatabaseLoading message="Searching NSC records" /></td></tr>}
        {!loading && rows.map((r,i)=>{const id=r.applicationId??r.ApplicationId;const req=r.syncRequired??r.SyncRequired;return <tr key={id} style={{borderTop:`1px solid ${C.border}`,background:i%2?C.panel2:'transparent'}}><td style={{padding:'13px 14px'}}><input type="checkbox" checked={selected.includes(id)} onChange={()=>toggle(id)} aria-label={`Select ${id}`}/></td><td style={{padding:'13px 14px',fontFamily:'IBM Plex Mono,monospace',fontSize:12,color:'var(--app-text)'}}>{id}</td><td style={{padding:'13px 14px'}}><span style={{padding:'4px 8px',borderRadius:20,fontSize:10,fontWeight:700,color:req?C.amber:C.green,background:req?'rgba(227,162,59,.12)':'rgba(73,178,125,.12)'}}>{String(req)}</span></td><td style={{padding:'13px 14px',fontSize:11,color:C.dim,maxWidth:300,whiteSpace:'normal'}}>{r.syncRemarks??r.SyncRemarks??'—'}</td><td style={{padding:'13px 14px',fontSize:11,color:C.dim}}>{dateText(r.syncDate??r.SyncDate)}</td><td style={{padding:'13px 14px',fontSize:12,fontFamily:'IBM Plex Mono,monospace'}}>{r.syncAttemptCount??r.SyncAttemptCount??0}</td></tr>})}
        {!loading && !rows.length&&<tr><td colSpan={6} style={{padding:'42px 20px',textAlign:'center',color:C.dim}}><Database size={24} style={{margin:'0 auto 10px',opacity:.5}}/>{searched?'No records found for the supplied application IDs.':'Enter application IDs above and select Search NSC Records.'}</td></tr>}
      </tbody></table></div>
      <div style={{padding:'11px 18px',borderTop:`1px solid ${C.border}`,color:C.dim,fontSize:10,display:'flex',alignItems:'center',gap:7}}><AlertTriangle size={13} color={C.amber}/> Repush resets NSC sync fields and sets syncrequired=true. Actual WFM delivery depends on the downstream scheduler/worker.</div>
    </section>
  </div>
}
