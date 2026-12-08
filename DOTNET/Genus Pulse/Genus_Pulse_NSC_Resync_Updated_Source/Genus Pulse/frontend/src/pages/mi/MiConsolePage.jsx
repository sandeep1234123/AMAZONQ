import { useState, useEffect, useCallback, useRef } from 'react'
import { useAuthStore } from '../../store/authStore'
import { miApi } from '../../api/miClient'
import DatabaseLoading from '../../components/DatabaseLoading'

/* ── colour tokens matching reference HTML ── */
const C = {
  bg:       'var(--app-bg)',
  panel:    'var(--app-panel)',
  panel2:   'var(--app-panel2)',
  border:   'var(--app-border)',
  borderS:  'var(--app-border-subtle)',
  text:     'var(--app-text)',
  dim:      'var(--app-dim)',
  faint:    'var(--app-faint)',
  amber:    'var(--app-accent)',
  amberDim: 'var(--app-accent-dim)',
  teal:     'var(--app-accent)',
  tealDim:  'var(--app-accent-soft)',
  accentSoft: 'var(--app-accent-soft)',
  green:    '#49B27D',
  greenDim: '#1d3b2c',
  red:      '#E1584C',
  redDim:   'var(--app-danger-bg)',
  greyDot:  'var(--app-border)',
}

const INSTALL_TYPES = [
  { value:'LTCT', label:'LTCT METER' },
  { value:'WC', label:'WC METER' },
  { value:'FEEDER', label:'FEEDER METER' },
  { value:'DT', label:'DT METER' },
  { value:'HTCT', label:'HTCT METER' }
]
const INSTALL_TYPE_KEY_BY_LABEL = Object.fromEntries(
  INSTALL_TYPES.map(type => [type.label, type.value])
)
const HIER_LEVELS   = ['l1','l2','l3','l4','l5']
const HIER_LABELS   = { l1:'Hierarchy L1', l2:'Hierarchy L2', l3:'Hierarchy L3', l4:'Hierarchy L4', l5:'Hierarchy L5' }

const getInstallTypeKey = value => {
  const normalized = String(value ?? '').trim().toUpperCase()
  return INSTALL_TYPE_KEY_BY_LABEL[normalized] || normalized
}

const defaultFilters = {
  meterNo:'', consumerNo:'', search:'',
  dateFrom:'', dateTo:'',
  syncStatus:'All',
  installTypes: new Set(),
  l1:'', l2:'', l3:'', l4:'', l5:'',
  lifecycle: null,
  page:1, pageSize:25,
}

export default function MiConsolePage() {
  const { hasPermission } = useAuthStore()

  const [filters,    setFilters]    = useState(defaultFilters)
  const [draft,      setDraft]      = useState(defaultFilters)   // uncommitted filter bar state
  const [data,       setData]       = useState({ rows:[], totalCount:0, page:1, pageSize:25 })
  const [counts,     setCounts]     = useState([])
  const [installationTypeCounts, setInstallationTypeCounts] = useState(null)
  const [loading,    setLoading]    = useState(false)
  const [exporting,  setExporting]  = useState(false)
  const [error,      setError]      = useState('')
  const [hierOpts,   setHierOpts]   = useState({ l1:[], l2:[], l3:[], l4:[], l5:[] })
  const hierarchyRequest = useRef(0)

  /* ── load available hierarchy values and status counts ── */
  useEffect(() => {
    let active = true
    miApi.getTrackerHierarchy('l1', null)
      .then(nodes => { if (active) setHierOpts(options => ({ ...options, l1: nodes })) })
      .catch(() => { if (active) setError('Unable to load hierarchy filters.') })
    miApi.getDashboardOverview()
      .then(result => { if (active) setCounts(result) })
      .catch(() => { if (active) setError('Unable to load meter tracker status counts.') })
    miApi.getTrackerInstallationTypeCounts()
      .then(result => { if (active) setInstallationTypeCounts(result) })
      .catch(() => {
        if (active) {
          setInstallationTypeCounts([])
          setError('Unable to load installation type counts.')
        }
      })

    return () => { active = false }
  }, [])

  /* ── fetch data ── */
  const fetchData = useCallback(async (f) => {
    setLoading(true)
    try {
      const params = {
        meterNo:      f.meterNo      || undefined,
        consumerNo:   f.consumerNo   || undefined,
        search:       f.search       || undefined,
        installTypes: f.installTypes.size ? [...f.installTypes] : undefined,
        dateFrom:     f.dateFrom     || undefined,
        dateTo:       f.dateTo       || undefined,
        status:       f.lifecycle    || undefined,
        l1:           f.l1           || undefined,
        l2:           f.l2           || undefined,
        l3:           f.l3           || undefined,
        l4:           f.l4           || undefined,
        l5:           f.l5           || undefined,
        page:         f.page,
        pageSize:     f.pageSize,
      }
      const result = await miApi.searchTracker(params)
      setData({ ...result, rows: result.items ?? [] })
      setError('')
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Unable to load meter tracker records.')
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

  const handleSearchKeyDown = event => {
    if (event.key === 'Enter') applyFilters()
  }

  const clearFilters = () => {
    setDraft(defaultFilters)
    setFilters(defaultFilters)
    hierarchyRequest.current += 1
    setHierOpts(options => ({ ...options, l2:[], l3:[], l4:[], l5:[] }))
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
    const installTypes = new Set(draft.installTypes)
    if (installTypes.size === 0) {
      installTypes.add(t)
    } else if (installTypes.has(t)) {
      installTypes.delete(t)
    } else {
      installTypes.add(t)
    }

    const next = { ...draft, installTypes, page:1 }
    setDraft(next)
    setFilters(next)
    fetchData(next)
  }

  /* ── hierarchy cascade ── */
  const handleHierChange = async (level, val) => {
    const idx = HIER_LEVELS.indexOf(level)
    const reset = {}
    HIER_LEVELS.slice(idx + 1).forEach(l => { reset[l] = '' })
    setDraft(d => ({ ...d, [level]: val, ...reset }))
    const nextFilters = { ...filters, [level]: val, ...reset, page:1 }
    setFilters(nextFilters)
    fetchData(nextFilters)

    const requestId = ++hierarchyRequest.current
    setHierOpts(options => ({
      ...options,
      ...Object.fromEntries(HIER_LEVELS.slice(idx + 1).map(l => [l, []]))
    }))
    if (val && idx < HIER_LEVELS.length - 1) {
      const nextLevel = HIER_LEVELS[idx + 1]
      try {
        const nodes = await miApi.getTrackerHierarchy(nextLevel, val)
        if (hierarchyRequest.current === requestId) {
          setHierOpts(o => ({ ...o, [nextLevel]: nodes }))
        }
      } catch {
        if (hierarchyRequest.current === requestId) {
          setError(`Unable to load ${HIER_LABELS[nextLevel]} options.`)
        }
      }
    }
  }

  const resetHier = () => {
    const reset = {}
    HIER_LEVELS.forEach(l => { reset[l] = '' })
    setDraft(d => ({ ...d, ...reset }))
    const nextFilters = { ...filters, ...reset, page:1 }
    setFilters(nextFilters)
    hierarchyRequest.current += 1
    setHierOpts(options => ({ ...options, l2:[], l3:[], l4:[], l5:[] }))
    fetchData(nextFilters)
  }

  const exportExcel = async () => {
    if (!hasPermission('metertracker:export')) return
    const params = {
      meterNo: filters.meterNo || undefined,
      consumerNo: filters.consumerNo || undefined,
      search: filters.search || undefined,
      installTypes: filters.installTypes.size ? [...filters.installTypes] : undefined,
      dateFrom: filters.dateFrom || undefined,
      dateTo: filters.dateTo || undefined,
      status: filters.lifecycle || undefined,
      l1: filters.l1 || undefined,
      l2: filters.l2 || undefined,
      l3: filters.l3 || undefined,
      l4: filters.l4 || undefined,
      l5: filters.l5 || undefined,
    }

    setExporting(true)
    setError('')
    try {
      const file = await miApi.exportExcel(params)
      const url = URL.createObjectURL(file)
      const link = document.createElement('a')
      link.href = url
      link.download = 'Meter_Tracker.xlsx'
      link.click()
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
    } catch (requestError) {
      setError(requestError.response?.data?.message || 'Excel export failed.')
    } finally {
      setExporting(false)
    }
  }

  const totalPages = Math.ceil(data.totalCount / data.pageSize)
  const typeCounts = new Map(
    (installationTypeCounts || []).map(item => [
      item.installType?.trim().toUpperCase(),
      item.totalCount
    ])
  )

  return (
    <div style={{ display:'grid', gridTemplateColumns:'240px 1fr', minHeight:'100vh', background: C.bg, color: C.text, fontFamily:"'Inter', sans-serif", fontSize:13 }}>

      {/* ── SIDEBAR ── */}
      <div style={{ gridColumn:1, background: C.panel, borderRight:`1px solid ${C.border}`, padding:'18px 14px', overflowY:'auto' }}>

        {/* Hierarchy */}
        <div style={{ display:'flex', justifyContent:'space-between', alignItems:'center', fontFamily:"'Space Grotesk',sans-serif", fontSize:11, textTransform:'uppercase', letterSpacing:'1.2px', color: C.faint, marginBottom:14 }}>
          Hierarchy
          <span onClick={resetHier} style={{ fontFamily:"'Inter',sans-serif", textTransform:'none', letterSpacing:0, color: C.teal, cursor:'pointer', fontSize:11 }}>Reset</span>
        </div>

        <div style={{ position:'relative', paddingLeft:14 }}>
          <div style={{ position:'absolute', left:5, top:6, bottom:26, width:1, background: C.border }} />
          {HIER_LEVELS.filter(level => hierOpts[level].length > 0 || draft[level]).map(level => {
            const idx = HIER_LEVELS.indexOf(level)
            const isActive = !!draft[level]
            const parentVal = idx > 0 ? draft[HIER_LEVELS[idx-1]] : 'ok'
            const disabled  = idx > 0 && !parentVal
            return (
              <div key={level} style={{ position:'relative', marginBottom:12 }}>
                {/* level dot */}
                <div style={{ position:'absolute', left:-14, top:2, width:11, height:11, borderRadius:'50%', background: isActive ? C.amber : C.panel2, border:`1px solid ${isActive ? C.amber : C.border}`, display:'flex', alignItems:'center', justifyContent:'center', fontFamily:"'IBM Plex Mono',monospace", fontSize:'6.5px', color: isActive ? 'var(--app-accent-foreground)' : C.faint }}>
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
            {INSTALL_TYPES.map(type => {
              const on = draft.installTypes.size === 0 ||
                draft.installTypes.has(type.value)
              const count = typeCounts.get(type.value) ?? 0
              return (
                <button
                  key={type.value}
                  type="button"
                  aria-pressed={on}
                  aria-label={`Show ${count.toLocaleString()} ${type.label}`}
                  onClick={() => toggleType(type.value)}
                  style={{
                    display:'flex',flexDirection:'column',alignItems:'flex-start',
                    justifyContent:'space-between',gap:8,minHeight:62,
                    padding:'9px 10px',textAlign:'left',
                    borderRadius:8,border:`1px solid ${on ? C.amber : C.border}`,
                    color:on ? C.amber : C.dim,cursor:'pointer',
                    background:on ? C.accentSoft : C.panel2,
                    boxShadow:on ? '0 2px 8px rgba(0,0,0,0.06)' : 'none',
                    transition:'all 150ms ease'
                  }}
                >
                  <span style={{
                    fontFamily:"'Inter',sans-serif",fontSize:9.5,
                    fontWeight:700,letterSpacing:'0.3px',whiteSpace:'nowrap'
                  }}>
                    {type.label}
                  </span>
                  <span style={{
                    fontFamily:"'IBM Plex Mono',monospace",fontSize:11.5,
                    fontWeight:700
                  }}>
                    {installationTypeCounts === null ? '…' : count.toLocaleString()}
                    <span style={{
                      marginLeft:5,fontFamily:"'Inter',sans-serif",
                      fontSize:9,fontWeight:500,opacity:0.72
                    }}>
                      meters
                    </span>
                  </span>
                </button>
              )
            })}
          </div>
        </div>
      </div>

      {/* ── MAIN ── */}
      <div style={{ gridColumn:2, overflowY:'auto', padding:'20px 24px 40px' }}>

        {/* Page head */}
        <div style={{ display:'flex', alignItems:'flex-end', justifyContent:'space-between', marginBottom:16 }}>
          <div>
            <h1 style={{ fontFamily:"'Space Grotesk',sans-serif", fontWeight:600, fontSize:19 }}>Meter Tracker</h1>
            <p style={{ color: C.dim, fontSize:12, marginTop:3 }}>Unified meter inventory, installation, and lifecycle reporting.</p>
          </div>
          {hasPermission('metertracker:export') && (
            <button
              onClick={exportExcel}
              disabled={exporting}
              style={{ fontFamily:"'Inter',sans-serif", fontWeight:600, fontSize:12, color:'var(--app-accent-foreground)', background: C.amber, border:'none', padding:'9px 16px', borderRadius:3, cursor:exporting ? 'wait' : 'pointer', opacity:exporting ? 0.65 : 1 }}>
              {exporting ? 'Preparing Excel…' : 'Download to Excel'}
            </button>
          )}
        </div>

        {error && (
          <div role="alert" style={{ marginBottom:14, padding:'10px 12px', border:`1px solid ${C.red}`, borderRadius:4, color:'var(--app-danger-text)', background:C.redDim }}>
            {error}
          </div>
        )}

        {/* Filter bar */}
        <div style={{ display:'flex', gap:10, alignItems:'center', background: C.panel, border:`1px solid ${C.border}`, borderRadius:3, padding:'10px 12px', marginBottom:16, flexWrap:'wrap' }}>
          <FField label="Meter No.">
            <input type="text" placeholder="e.g. 12075783" value={draft.meterNo}
              onChange={e => setDraft(d => ({ ...d, meterNo: e.target.value }))}
              onKeyDown={handleSearchKeyDown}
              style={inputStyle} />
          </FField>
          <FField label="Consumer No. (KNO)">
            <input type="text" placeholder="e.g. 111111111111" value={draft.consumerNo}
              onChange={e => setDraft(d => ({ ...d, consumerNo: e.target.value }))}
              onKeyDown={handleSearchKeyDown}
              style={inputStyle} />
          </FField>
          <FField label="DT / Feeder / Consumer Name" style={{ minWidth:210 }}>
            <input type="text" placeholder="Search by name or code…" value={draft.search}
              onChange={e => setDraft(d => ({ ...d, search: e.target.value }))}
              onKeyDown={handleSearchKeyDown}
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
          <div style={{
            width:'100%',display:'flex',justifyContent:'flex-end',
            alignItems:'center',gap:8,paddingTop:4
          }}>
            <button onClick={clearFilters} style={ghostBtnStyle}>Clear</button>
            <button onClick={applyFilters} style={primaryBtnStyle}>Apply Filters</button>
          </div>
        </div>

        {/* Dynamic meter status tabs */}
        <div style={{ display:'flex', gap:2, borderBottom:`1px solid ${C.border}` }}>
          {[
            { id:null, label:'All', count:counts.reduce((sum, item) => sum + item.totalCount, 0) },
            ...counts.map(item => ({
              id:item.statusName,
              label:item.statusName,
              count:item.totalCount
            }))
          ].map(tab => {
            const active = filters.lifecycle === tab.id
            return (
              <div key={String(tab.id)} onClick={() => setLifecycle(tab.id)}
                style={{ fontFamily:"'Space Grotesk',sans-serif", fontSize:12.5, fontWeight:500, padding:'10px 16px', color: active ? C.text : C.dim, cursor:'pointer', borderBottom:`2px solid ${active ? C.amber : 'transparent'}`, display:'flex', alignItems:'center', gap:7 }}>
                {tab.label}
                <span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10, background: active ? C.accentSoft : C.panel2, padding:'1px 6px', borderRadius:8, color: active ? C.amber : C.faint }}>
                  {(tab.count ?? 0).toLocaleString()}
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
                {['Meter No.','Install Type','Consumer','Hierarchy','Network Path','Meter Status','Data Source','Action Date'].map(h => (
                  <th key={h} style={{ textAlign:'left', fontSize:10, textTransform:'uppercase', letterSpacing:'0.5px', color: C.faint, padding:'10px 14px', borderBottom:`1px solid ${C.border}`, background: C.panel2, fontWeight:500 }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={8} style={{ padding:0 }}><DatabaseLoading message="Loading meter tracker records" /></td></tr>
              ) : data.rows.length === 0 ? (
                <tr><td colSpan={8} style={{ textAlign:'center', padding:'40px 14px', color: C.faint }}>No installation records match your search — try a wider date range or a different hierarchy node.</td></tr>
              ) : data.rows.map(row => (
                <TableRow key={`${row.dataSource}-${row.id}`} row={row} />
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

    </div>
  )
}

/* ── sub-components ── */

function TableRow({ row }) {
  const [hover, setHover] = useState(false)
  const installTypeKey = getInstallTypeKey(row.installType)
  const installTypeLabel = INSTALL_TYPES.find(
    type => type.value === installTypeKey
  )?.label || row.installType
  const tagStyle = {
    DT:   { color:'#8EC5E8', borderColor:'#2b4a5e', background:'rgba(142,197,232,.06)' },
    HTCT: { color:'#C79EE8', borderColor:'#4a3a5e', background:'rgba(199,158,232,.06)' },
    WC:   { color:'#9EE8B0', borderColor:'#3a5e42', background:'rgba(158,232,176,.06)' },
    LTCT: { color:'#E3A23B', borderColor:'#6b5326', background:'rgba(227,162,59,.06)'  },
    FEEDER: { color:'#8EC5E8', borderColor:'#2b4a5e', background:'rgba(142,197,232,.06)' }
  }[installTypeKey] || {}
  const hierarchy = row.hierarchy || {}
  const activeLevels = HIER_LEVELS.map((level, index) => ({
    key:`L${index + 1}`,
    value:hierarchy[`${level}Name`] || hierarchy[level]
  })).filter(level => typeof level.value === 'string' && level.value.trim())
  const substationParent = hierarchy.l5?.trim()
    ? 'L5'
    : hierarchy.l4?.trim()
      ? 'L4'
      : hierarchy.l3?.trim()
        ? 'L3'
        : null
  const networkPath = [
    row.substationName || row.substationCode,
    row.feederName || row.feederCode,
    row.dtName || row.dtCode
  ].filter(value => typeof value === 'string' && value.trim())
  const statusStyle = row.meterStatus?.toLowerCase() === 'inventory'
    ? { color:'#8EC5E8', borderColor:'#2b4a5e', background:'rgba(142,197,232,.06)' }
    : row.meterStatus?.toLowerCase() === 'installed'
      ? { color:'#9EE8B0', borderColor:'#3a5e42', background:'rgba(158,232,176,.06)' }
      : { color:'#E3A23B', borderColor:'#6b5326', background:'rgba(227,162,59,.06)' }

  return (
    <tr onMouseEnter={() => setHover(true)} onMouseLeave={() => setHover(false)}
      style={{ background: hover ? 'rgba(255,255,255,0.02)' : 'transparent' }}>
      <td style={tdStyle}><span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:12 }}>{row.meterNo}</span></td>
      <td style={tdStyle}>
        {installTypeLabel && (
          <span style={{ display:'inline-block', fontFamily:"'IBM Plex Mono',monospace", fontSize:10, padding:'2px 7px', borderRadius:20, border:'1px solid', ...tagStyle }}>{installTypeLabel}</span>
        )}
      </td>
      <td style={tdStyle}>
        {row.consumerName || '—'}
        {row.consumerNo && <div style={{ fontSize:10.5, color:C.faint, fontFamily:"'IBM Plex Mono',monospace" }}>{row.consumerNo}</div>}
      </td>
      <td style={{ ...tdStyle, fontSize:10.5, color:C.dim, fontFamily:"'IBM Plex Mono',monospace" }}>
        {activeLevels.length
          ? activeLevels.map((level, index) => (
            <span key={level.key}>
              {index > 0 && <span style={{ color:C.faint }}> › </span>}
              <span style={{ color:C.dim, fontSize:9 }}>{level.key}: </span>{level.value}
            </span>
          ))
          : '—'}
      </td>
      <td style={tdStyle}>
        {networkPath.length
          ? <>{networkPath.join(' → ')}{substationParent && <div style={{ fontSize:9, color:C.faint, marginTop:3 }}>Linked via {substationParent}</div>}</>
          : '—'}
      </td>
      <td style={tdStyle}>
        <span style={{ display:'inline-block', fontFamily:"'IBM Plex Mono',monospace", fontSize:10, padding:'2px 7px', borderRadius:20, border:'1px solid', ...statusStyle }}>
          {row.meterStatus}
        </span>
      </td>
      <td style={{ ...tdStyle, color:C.dim }}>{row.dataSource}</td>
      <td style={tdStyle}><span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:12, color:C.dim }}>
        {row.actionDate ? new Date(row.actionDate).toLocaleDateString() : '—'}
      </span></td>
    </tr>
  )
}

function FField({ label, children, style }) {
  return (
    <div style={{ display:'flex', flexDirection:'column', gap:4, ...style }}>
      <label style={{ fontSize:'9.5px', textTransform:'uppercase', letterSpacing:'0.6px', color:C.faint }}>{label}</label>
      {children}
    </div>
  )
}

function PagBtn({ children, onClick, disabled, active }) {
  return (
    <button onClick={onClick} disabled={disabled}
      style={{ minWidth:28, height:28, borderRadius:3, border:`1px solid ${active ? C.amber : C.border}`, background: active ? C.accentSoft : 'transparent', color: active ? C.amber : C.dim, cursor: disabled ? 'not-allowed' : 'pointer', opacity: disabled ? 0.4 : 1, fontSize:12, fontFamily:"'IBM Plex Mono',monospace" }}>
      {children}
    </button>
  )
}

const tdStyle      = { padding:'11px 14px', borderBottom:`1px solid ${C.borderS}`, fontSize:12.5, verticalAlign:'middle' }
const inputStyle   = { background:C.panel2, border:`1px solid ${C.border}`, color:C.text, fontFamily:"'IBM Plex Mono',monospace", fontSize:12, padding:'6px 8px', borderRadius:3, minWidth:120, outline:'none' }
const primaryBtnStyle = { fontFamily:"'Inter',sans-serif", fontWeight:650, fontSize:12, color:'var(--app-accent-foreground)', background:C.amber, border:'none', padding:'9px 16px', borderRadius:7, cursor:'pointer' }
const ghostBtnStyle   = { fontFamily:"'Inter',sans-serif", fontSize:12, color:C.dim, background:'transparent', border:`1px solid ${C.border}`, padding:'8px 13px', borderRadius:7, cursor:'pointer' }
