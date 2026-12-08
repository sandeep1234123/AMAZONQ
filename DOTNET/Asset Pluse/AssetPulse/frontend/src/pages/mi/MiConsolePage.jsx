import { useState, useEffect, useCallback, useRef } from 'react'
import { useAuthStore } from '../../store/authStore'
import { miApi } from '../../api/miClient'
import MiDrawer from '../../components/mi/MiDrawer'

/* ── colour tokens matching reference HTML ── */
const C = {
  bg:       '#0D1319',
  panel:    '#141C24',
  panel2:   '#182029',
  border:   '#232E38',
  borderS:  '#1B242C',
  text:     '#E7ECEF',
  dim:      '#8B98A5',
  faint:    '#56626D',
  amber:    '#E3A23B',
  amberDim: '#6b5326',
  teal:     '#3FA9A0',
  tealDim:  '#1c3d3a',
  green:    '#49B27D',
  greenDim: '#1d3b2c',
  red:      '#E1584C',
  redDim:   '#3d2320',
  greyDot:  '#3A4552',
}

const INSTALL_TYPES = ['DT','HTCT','WC','LTCT']
const HIER_LEVELS   = ['zone','circle','division','subdivision','substation']
const HIER_LABELS   = { zone:'Zone (L1)', circle:'Circle (L2)', division:'Division (L3)', subdivision:'Sub-Division (L4)', substation:'Substation / Feeder (L5)' }

const defaultFilters = {
  meterNo:'', consumerNo:'', search:'',
  dateFrom:'2026-07-01', dateTo:'2026-08-04',
  syncStatus:'All',
  installTypes: new Set(INSTALL_TYPES),
  zone:'', circle:'', division:'', subdivision:'', substation:'',
  lifecycle: null,
  page:1, pageSize:25,
}

export default function MiConsolePage() {
  const { fullName, role } = useAuthStore()
  const initials = (fullName || 'U').split(' ').map(w => w[0]).join('').slice(0,2).toUpperCase()

  const [filters,    setFilters]    = useState(defaultFilters)
  const [draft,      setDraft]      = useState(defaultFilters)   // uncommitted filter bar state
  const [data,       setData]       = useState({ rows:[], totalCount:0, page:1, pageSize:25 })
  const [counts,     setCounts]     = useState({ inventory:284, installed:962, replaced:57 })
  const [loading,    setLoading]    = useState(false)
  const [hierOpts,   setHierOpts]   = useState({ zone:[], circle:[], division:[], subdivision:[], substation:[] })
  const [drawerRow,  setDrawerRow]  = useState(null)   // row object for open drawer

  /* ── load hierarchy zone options on mount ── */
  useEffect(() => {
    miApi.getHierarchy('zone', null).then(nodes =>
      setHierOpts(o => ({ ...o, zone: nodes }))
    )
    miApi.getDashboard().then(d =>
      setCounts({ inventory: d.inventoryCount, installed: d.installedCount, replaced: d.replacedCount })
    )
  }, [])

  /* ── fetch data ── */
  const fetchData = useCallback(async (f) => {
    setLoading(true)
    try {
      const params = {
        meterNo:      f.meterNo      || undefined,
        consumerNo:   f.consumerNo   || undefined,
        search:       f.search       || undefined,
        installTypes: [...f.installTypes],
        dateFrom:     f.dateFrom     || undefined,
        dateTo:       f.dateTo       || undefined,
        syncStatus:   f.syncStatus !== 'All' ? f.syncStatus.toLowerCase() : undefined,
        zone:         f.zone         || undefined,
        circle:       f.circle       || undefined,
        division:     f.division     || undefined,
        subdivision:  f.subdivision  || undefined,
        substation:   f.substation   || undefined,
        lifecycle:    f.lifecycle    || undefined,
        page:         f.page,
        pageSize:     f.pageSize,
      }
      const result = await miApi.search(params)
      setData(result)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => { fetchData(filters) }, []) // eslint-disable-line

  /* ── apply filters ── */
  const applyFilters = () => {
    const next = { ...draft, page:1 }
    setFilters(next)
    fetchData(next)
  }

  const clearFilters = () => {
    setDraft(defaultFilters)
    setFilters(defaultFilters)
    fetchData(defaultFilters)
  }

  /* ── lifecycle tab ── */
  const setLifecycle = (lc) => {
    const next = { ...filters, lifecycle: lc, page:1 }
    setFilters(next)
    setDraft(d => ({ ...d, lifecycle: lc }))
    fetchData(next)
  }

  /* ── install type chip toggle ── */
  const toggleType = (t) => {
    setDraft(d => {
      const s = new Set(d.installTypes)
      s.has(t) ? s.delete(t) : s.add(t)
      if (s.size === 0) return d   // must keep at least one
      return { ...d, installTypes: s }
    })
  }

  /* ── hierarchy cascade ── */
  const handleHierChange = async (level, val) => {
    const idx = HIER_LEVELS.indexOf(level)
    const reset = {}
    HIER_LEVELS.slice(idx + 1).forEach(l => { reset[l] = '' })
    setDraft(d => ({ ...d, [level]: val, ...reset }))
    if (val && idx < HIER_LEVELS.length - 1) {
      const nextLevel = HIER_LEVELS[idx + 1]
      const nodes = await miApi.getHierarchy(nextLevel, val)
      setHierOpts(o => ({ ...o, [nextLevel]: nodes }))
    }
  }

  const resetHier = () => {
    const reset = {}
    HIER_LEVELS.forEach(l => { reset[l] = '' })
    setDraft(d => ({ ...d, ...reset }))
  }

  const totalPages = Math.ceil(data.totalCount / data.pageSize)

  return (
    <div style={{ display:'grid', gridTemplateColumns:'240px 1fr', gridTemplateRows:'56px 1fr', minHeight:'100vh', background: C.bg, color: C.text, fontFamily:"'Inter', sans-serif", fontSize:13 }}>

      {/* ── TOPBAR ── */}
      <div style={{ gridColumn:'1/3', gridRow:1, display:'flex', alignItems:'center', justifyContent:'space-between', padding:'0 20px', borderBottom:`1px solid ${C.border}`, background: C.panel, zIndex:5 }}>
        <div style={{ display:'flex', alignItems:'center', gap:10 }}>
          <div style={{ width:26, height:26, borderRadius:6, background:'linear-gradient(150deg,#E3A23B,#b9791f)', display:'flex', alignItems:'center', justifyContent:'center', fontFamily:"'Space Grotesk',sans-serif", fontWeight:700, color:'#0D1319', fontSize:13 }}>M</div>
          <span style={{ fontFamily:"'Space Grotesk',sans-serif", fontWeight:600, fontSize:15 }}>Meter Installation Sync Console</span>
          <span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10.5, color: C.faint, marginLeft:8, paddingLeft:8, borderLeft:`1px solid ${C.border}` }}>JVVNL · EDGE INTEGRATION</span>
        </div>
        <div style={{ display:'flex', alignItems:'center', gap:18 }}>
          <span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10, color: C.green, border:`1px solid ${C.greenDim}`, background:'rgba(73,178,125,0.08)', padding:'3px 8px', borderRadius:20 }}>● LIVE — PROD</span>
          <span style={{ fontSize:12, color: C.dim, display:'flex', alignItems:'center', gap:8 }}>
            <span style={{ width:24, height:24, borderRadius:'50%', background: C.tealDim, color: C.teal, display:'flex', alignItems:'center', justifyContent:'center', fontFamily:"'IBM Plex Mono',monospace", fontSize:10, border:`1px solid ${C.teal}` }}>{initials}</span>
            {fullName} · {role}
          </span>
        </div>
      </div>

      {/* ── SIDEBAR ── */}
      <div style={{ gridColumn:1, gridRow:2, background: C.panel, borderRight:`1px solid ${C.border}`, padding:'18px 14px', overflowY:'auto' }}>

        {/* Hierarchy */}
        <div style={{ display:'flex', justifyContent:'space-between', alignItems:'center', fontFamily:"'Space Grotesk',sans-serif", fontSize:11, textTransform:'uppercase', letterSpacing:'1.2px', color: C.faint, marginBottom:14 }}>
          Operational Hierarchy
          <span onClick={resetHier} style={{ fontFamily:"'Inter',sans-serif", textTransform:'none', letterSpacing:0, color: C.teal, cursor:'pointer', fontSize:11 }}>Reset</span>
        </div>

        <div style={{ position:'relative', paddingLeft:14 }}>
          <div style={{ position:'absolute', left:5, top:6, bottom:26, width:1, background: C.border }} />
          {HIER_LEVELS.map((level, idx) => {
            const isActive = !!draft[level]
            const parentVal = idx > 0 ? draft[HIER_LEVELS[idx-1]] : 'ok'
            const disabled  = idx > 0 && !parentVal
            return (
              <div key={level} style={{ position:'relative', marginBottom:12 }}>
                {/* level dot */}
                <div style={{ position:'absolute', left:-14, top:2, width:11, height:11, borderRadius:'50%', background: isActive ? C.amber : C.panel2, border:`1px solid ${isActive ? C.amber : C.border}`, display:'flex', alignItems:'center', justifyContent:'center', fontFamily:"'IBM Plex Mono',monospace", fontSize:'6.5px', color: isActive ? '#0D1319' : C.faint }}>
                  {`L${idx+1}`}
                </div>
                <label style={{ display:'block', fontSize:10, textTransform:'uppercase', letterSpacing:'0.6px', color: C.faint, marginBottom:4 }}>{HIER_LABELS[level]}</label>
                <select
                  value={draft[level]}
                  disabled={disabled}
                  onChange={e => handleHierChange(level, e.target.value)}
                  style={{ width:'100%', background: C.panel2, border:`1px solid ${C.border}`, color: disabled ? C.faint : C.text, fontFamily:"'Inter',sans-serif", fontSize:12, padding:'7px 8px', borderRadius:3, appearance:'none', opacity: disabled ? 0.4 : 1, cursor: disabled ? 'not-allowed' : 'pointer' }}
                >
                  <option value="">All {HIER_LABELS[level].split(' ')[0]}s</option>
                  {(hierOpts[level] || []).map(n => <option key={n.value} value={n.value}>{n.label}</option>)}
                </select>
              </div>
            )
          })}
        </div>
        <div style={{ fontSize:10.5, color: C.faint, lineHeight:1.5, marginTop:10, paddingTop:12, borderTop:`1px dashed ${C.borderS}` }}>
          Records below are scoped to the selected hierarchy node and all levels beneath it.
        </div>

        {/* Install Type chips */}
        <div style={{ marginTop:24 }}>
          <div style={{ fontFamily:"'Space Grotesk',sans-serif", fontSize:11, textTransform:'uppercase', letterSpacing:'1.2px', color: C.faint, marginBottom:10 }}>Installation Type</div>
          <div style={{ display:'grid', gridTemplateColumns:'1fr 1fr', gap:6 }}>
            {INSTALL_TYPES.map(t => {
              const on = draft.installTypes.has(t)
              return (
                <div key={t} onClick={() => toggleType(t)}
                  style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10.5, padding:'7px 4px', textAlign:'center', borderRadius:3, border:`1px solid ${on ? C.amber : C.border}`, color: on ? C.amber : C.dim, cursor:'pointer', userSelect:'none', background: on ? 'rgba(227,162,59,0.08)' : C.panel2, transition:'all .12s ease' }}>
                  {t}
                </div>
              )
            })}
          </div>
        </div>
      </div>

      {/* ── MAIN ── */}
      <div style={{ gridColumn:2, gridRow:2, overflowY:'auto', padding:'20px 24px 40px' }}>

        {/* Page head */}
        <div style={{ display:'flex', alignItems:'flex-end', justifyContent:'space-between', marginBottom:16 }}>
          <div>
            <h1 style={{ fontFamily:"'Space Grotesk',sans-serif", fontWeight:600, fontSize:19 }}>Meter Installation History</h1>
            <p style={{ color: C.dim, fontSize:12, marginTop:3 }}>Track inventory, installation and replacement events, and their downstream sync status.</p>
          </div>
          <button style={{ fontFamily:"'Inter',sans-serif", fontWeight:600, fontSize:12, color:'#0D1319', background: C.amber, border:'none', padding:'9px 16px', borderRadius:3, cursor:'pointer' }}>
            + New Installation Record
          </button>
        </div>

        {/* Filter bar */}
        <div style={{ display:'flex', gap:10, alignItems:'center', background: C.panel, border:`1px solid ${C.border}`, borderRadius:3, padding:'10px 12px', marginBottom:16, flexWrap:'wrap' }}>
          <FField label="Meter No.">
            <input type="text" placeholder="e.g. 12075783" value={draft.meterNo}
              onChange={e => setDraft(d => ({ ...d, meterNo: e.target.value }))}
              style={inputStyle} />
          </FField>
          <FField label="Consumer No. (KNO)">
            <input type="text" placeholder="e.g. 111111111111" value={draft.consumerNo}
              onChange={e => setDraft(d => ({ ...d, consumerNo: e.target.value }))}
              style={inputStyle} />
          </FField>
          <FField label="DT / Feeder / Consumer Name" style={{ minWidth:210 }}>
            <input type="text" placeholder="Search by name or code…" value={draft.search}
              onChange={e => setDraft(d => ({ ...d, search: e.target.value }))}
              style={{ ...inputStyle, minWidth:210 }} />
          </FField>
          <FField label="From">
            <input type="date" value={draft.dateFrom}
              onChange={e => setDraft(d => ({ ...d, dateFrom: e.target.value }))}
              style={{ ...inputStyle, minWidth:118 }} />
          </FField>
          <span style={{ color: C.faint, marginTop:14, fontSize:11 }}>→</span>
          <FField label="To">
            <input type="date" value={draft.dateTo}
              onChange={e => setDraft(d => ({ ...d, dateTo: e.target.value }))}
              style={{ ...inputStyle, minWidth:118 }} />
          </FField>
          <FField label="Sync Status">
            <select value={draft.syncStatus} onChange={e => setDraft(d => ({ ...d, syncStatus: e.target.value }))} style={inputStyle}>
              {['All','Synced','Pending','Failed'].map(s => <option key={s}>{s}</option>)}
            </select>
          </FField>
          <div style={{ flex:1 }} />
          <button onClick={clearFilters} style={ghostBtnStyle}>Clear</button>
          <button onClick={applyFilters} style={{ ...primaryBtnStyle, marginTop:14 }}>Apply Filters</button>
        </div>

        {/* Lifecycle tabs */}
        <div style={{ display:'flex', gap:2, borderBottom:`1px solid ${C.border}` }}>
          {[
            { id:null,        label:'Inventory', count: counts.inventory },
            { id:'installed', label:'Installed', count: counts.installed },
            { id:'replaced',  label:'Replaced',  count: counts.replaced  },
          ].map(tab => {
            const active = filters.lifecycle === tab.id
            return (
              <div key={String(tab.id)} onClick={() => setLifecycle(tab.id)}
                style={{ fontFamily:"'Space Grotesk',sans-serif", fontSize:12.5, fontWeight:500, padding:'10px 16px', color: active ? C.text : C.dim, cursor:'pointer', borderBottom:`2px solid ${active ? C.amber : 'transparent'}`, display:'flex', alignItems:'center', gap:7 }}>
                {tab.label}
                <span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10, background: active ? 'rgba(227,162,59,0.1)' : C.panel2, padding:'1px 6px', borderRadius:8, color: active ? C.amber : C.faint }}>
                  {tab.count.toLocaleString()}
                </span>
              </div>
            )
          })}
        </div>

        {/* Table */}
        <div style={{ border:`1px solid ${C.border}`, borderTop:'none', borderRadius:'0 0 3px 3px', overflow:'hidden' }}>
          <table style={{ width:'100%', borderCollapse:'collapse', background: C.panel }}>
            <thead>
              <tr>
                {['Meter No.','Install Type','Consumer / DT','Hierarchy (L2 → L5)','Installed On','Overall Sync','Last Event',''].map(h => (
                  <th key={h} style={{ textAlign:'left', fontSize:10, textTransform:'uppercase', letterSpacing:'0.5px', color: C.faint, padding:'10px 14px', borderBottom:`1px solid ${C.border}`, background: C.panel2, fontWeight:500 }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={8} style={{ textAlign:'center', padding:'40px 14px', color: C.faint }}>Loading…</td></tr>
              ) : data.rows.length === 0 ? (
                <tr><td colSpan={8} style={{ textAlign:'center', padding:'40px 14px', color: C.faint }}>No installation records match your search — try a wider date range or a different hierarchy node.</td></tr>
              ) : data.rows.map(row => (
                <TableRow key={row.id} row={row} onView={() => setDrawerRow(row)} />
              ))}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        {data.totalCount > 0 && (
          <div style={{ display:'flex', alignItems:'center', justifyContent:'space-between', marginTop:12, color: C.faint, fontSize:11 }}>
            <span>Showing {((data.page-1)*data.pageSize)+1}–{Math.min(data.page*data.pageSize, data.totalCount)} of {data.totalCount.toLocaleString()} records</span>
            <div style={{ display:'flex', gap:4 }}>
              <PagBtn disabled={data.page<=1} onClick={() => { const n={...filters,page:filters.page-1}; setFilters(n); fetchData(n) }}>‹</PagBtn>
              {Array.from({ length: Math.min(5, totalPages) }, (_,i) => {
                const p = Math.max(1, Math.min(data.page-2, totalPages-4)) + i
                return <PagBtn key={p} active={p===data.page} onClick={() => { const n={...filters,page:p}; setFilters(n); fetchData(n) }}>{p}</PagBtn>
              })}
              <PagBtn disabled={data.page>=totalPages} onClick={() => { const n={...filters,page:filters.page+1}; setFilters(n); fetchData(n) }}>›</PagBtn>
            </div>
          </div>
        )}
      </div>

      {/* Drawer */}
      {drawerRow && <MiDrawer row={drawerRow} onClose={() => setDrawerRow(null)} />}
    </div>
  )
}

/* ── sub-components ── */

function TableRow({ row, onView }) {
  const [hover, setHover] = useState(false)
  const tagStyle = {
    DT:   { color:'#8EC5E8', borderColor:'#2b4a5e', background:'rgba(142,197,232,.06)' },
    HTCT: { color:'#C79EE8', borderColor:'#4a3a5e', background:'rgba(199,158,232,.06)' },
    WC:   { color:'#9EE8B0', borderColor:'#3a5e42', background:'rgba(158,232,176,.06)' },
    LTCT: { color:'#E3A23B', borderColor:'#6b5326', background:'rgba(227,162,59,.06)'  },
  }[row.installType] || {}

  const syncDot = {
    synced:  { bg:'#49B27D', shadow:'rgba(73,178,125,.6)',  label:'Synced'  },
    pending: { bg:'#E3A23B', shadow:'rgba(227,162,59,.5)',  label:'Pending' },
    failed:  { bg:'#E1584C', shadow:'rgba(225,88,76,.5)',   label:'Failed'  },
  }[row.overallSyncStatus] || { bg:'#3A4552', shadow:'transparent', label:row.overallSyncStatus }

  return (
    <tr onMouseEnter={() => setHover(true)} onMouseLeave={() => setHover(false)}
      style={{ background: hover ? 'rgba(255,255,255,0.02)' : 'transparent' }}>
      <td style={tdStyle}><span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:12 }}>{row.meterNo}</span></td>
      <td style={tdStyle}>
        <span style={{ display:'inline-block', fontFamily:"'IBM Plex Mono',monospace", fontSize:10, padding:'2px 7px', borderRadius:20, border:'1px solid', ...tagStyle }}>{row.installType}</span>
      </td>
      <td style={tdStyle}>
        {row.consumerName}<br />
        <span style={{ fontSize:10.5, color:'#56626D', fontFamily:"'IBM Plex Mono',monospace" }}>DT {row.dtCode}</span>
      </td>
      <td style={{ ...tdStyle, fontSize:10.5, color:'#56626D', fontFamily:"'IBM Plex Mono',monospace" }}>
        {row.circle} / {row.division?.replace('XEN_','').replace('_JCC','').replace('_JDC','').replace('_KTC','').replace('_AJC','')} / {row.subDivision?.replace('AEN_','').replace('_JHOTWARA','').replace('_MANSAROVAR','').replace('_VAISHALI','').replace('_SANGANER','').replace('_TONK','')}
      </td>
      <td style={tdStyle}><span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:12, color:'#8B98A5' }}>{row.installedOn?.slice(0,10)}</span></td>
      <td style={tdStyle}>
        <span style={{ width:7, height:7, borderRadius:'50%', display:'inline-block', marginRight:6, background: syncDot.bg, boxShadow:`0 0 5px ${syncDot.shadow}` }} />
        {syncDot.label}
      </td>
      <td style={{ ...tdStyle, color:'#8B98A5' }}>{row.lastEvent}</td>
      <td style={tdStyle}>
        <span onClick={onView} style={{ fontFamily:"'Inter',sans-serif", fontSize:12, color:'#3FA9A0', cursor:'pointer', fontWeight:500 }}
          onMouseEnter={e => e.target.style.textDecoration='underline'}
          onMouseLeave={e => e.target.style.textDecoration='none'}>
          View →
        </span>
      </td>
    </tr>
  )
}

function FField({ label, children, style }) {
  return (
    <div style={{ display:'flex', flexDirection:'column', gap:4, ...style }}>
      <label style={{ fontSize:'9.5px', textTransform:'uppercase', letterSpacing:'0.6px', color:'#56626D' }}>{label}</label>
      {children}
    </div>
  )
}

function PagBtn({ children, onClick, disabled, active }) {
  return (
    <button onClick={onClick} disabled={disabled}
      style={{ minWidth:28, height:28, borderRadius:3, border:`1px solid ${active ? '#E3A23B' : '#232E38'}`, background: active ? 'rgba(227,162,59,0.12)' : 'transparent', color: active ? '#E3A23B' : '#8B98A5', cursor: disabled ? 'not-allowed' : 'pointer', opacity: disabled ? 0.4 : 1, fontSize:12, fontFamily:"'IBM Plex Mono',monospace" }}>
      {children}
    </button>
  )
}

const tdStyle      = { padding:'11px 14px', borderBottom:'1px solid #1B242C', fontSize:12.5, verticalAlign:'middle' }
const inputStyle   = { background:'#182029', border:'1px solid #232E38', color:'#E7ECEF', fontFamily:"'IBM Plex Mono',monospace", fontSize:12, padding:'6px 8px', borderRadius:3, minWidth:120, outline:'none' }
const primaryBtnStyle = { fontFamily:"'Inter',sans-serif", fontWeight:600, fontSize:12, color:'#0D1319', background:'#E3A23B', border:'none', padding:'9px 16px', borderRadius:3, cursor:'pointer' }
const ghostBtnStyle   = { fontFamily:"'Inter',sans-serif", fontSize:12, color:'#8B98A5', background:'transparent', border:'1px solid #232E38', padding:'7px 12px', borderRadius:3, cursor:'pointer', marginTop:14 }
