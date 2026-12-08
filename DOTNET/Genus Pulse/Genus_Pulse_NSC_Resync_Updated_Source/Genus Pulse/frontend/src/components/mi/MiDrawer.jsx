import { useState, useEffect } from 'react'
import { miApi } from '../../api/miClient'
import DatabaseLoading from '../DatabaseLoading'

const C = {
  bg:'var(--app-bg)', panel:'var(--app-panel)', panel2:'var(--app-panel2)',
  border:'var(--app-border)', borderS:'var(--app-border-subtle)',
  text:'var(--app-text)', dim:'var(--app-dim)', faint:'var(--app-faint)',
  amber:'var(--app-accent)', amberDim:'var(--app-accent-dim)',
  teal:'var(--app-accent)', tealDim:'var(--app-accent-soft)',
  green:'#49B27D', greenDim:'#1d3b2c',
  red:'var(--app-danger-text)', redDim:'var(--app-danger-bg)',
  greyDot:'var(--app-border)',
}

const TARGETS    = ['Asset','MI','Consumer','SPM']
const TARGET_SUB = { Asset:'Asset Management', MI:'Meter Installation', Consumer:'CIS / Billing', SPM:'Smart Prepaid Metering' }
const OPERATIONS = ['InitialSync','NSC','MCO','AttributeChange','InternalUpdate']
const OP_LABELS  = { InitialSync:'Initial Sync', NSC:'NSC', MCO:'MCO', AttributeChange:'Attribute Change', InternalUpdate:'Internal Update' }

export default function MiDrawer({ row, onClose }) {
  const [activeTab, setActiveTab] = useState('info')
  const [detail,    setDetail]    = useState(null)
  const [matrix,    setMatrix]    = useState(null)
  const [payload,   setPayload]   = useState(null)
  const [loading,   setLoading]   = useState(true)
  const [retrying,  setRetrying]  = useState(null)   // 'Target_Op' key
  const [matrixCells, setMatrixCells] = useState([])

  useEffect(() => {
    if (!row) return
    setLoading(true)
    setActiveTab('info')
    Promise.all([
      miApi.getDetail(row.id),
      miApi.getSyncMatrix(row.id),
      miApi.getPayload(row.id),
    ]).then(([d, m, p]) => {
      setDetail(d)
      setMatrix(m)
      setMatrixCells(m?.cells || [])
      setPayload(p)
    }).finally(() => setLoading(false))
  }, [row?.id])

  const getCell = (target, op) =>
    matrixCells.find(c => c.targetSystem === target && c.operation === op)

  const handleRetry = async (target, op) => {
    const key = `${target}_${op}`
    setRetrying(key)
    try {
      await miApi.retry(row.id, target, op)
      setMatrixCells(prev => prev.map(c =>
        c.targetSystem === target && c.operation === op
          ? { ...c, status:'pending', retryCount: c.retryCount + 1 }
          : c
      ))
    } catch (e) {
      alert(e?.message || 'Retry failed')
    } finally {
      setRetrying(null)
    }
  }

  // find first failed cell for retry-row summary
  const firstFailed = matrixCells.find(c => c.status === 'failed')

  const tabs = [
    { id:'info',     label:'Update Info' },
    { id:'request',  label:'Payload Request' },
    { id:'response', label:'Payload Response' },
    { id:'sync',     label:'Sync Matrix' },
  ]

  return (
    <>
      {/* Overlay */}
      <div onClick={onClose}
        style={{ position:'fixed', inset:0, background:'rgba(6,9,12,0.6)', backdropFilter:'blur(2px)', zIndex:20 }} />

      {/* Drawer */}
      <div style={{ position:'fixed', top:0, right:0, width:860, maxWidth:'94vw', height:'100vh', background: C.panel, borderLeft:`1px solid ${C.border}`, zIndex:21, display:'flex', flexDirection:'column', animation:'slideIn .28s cubic-bezier(.4,0,.2,1)' }}>

        {/* Head */}
        <div style={{ padding:'18px 22px', borderBottom:`1px solid ${C.border}`, display:'flex', justifyContent:'space-between', alignItems:'flex-start' }}>
          <div>
            <h2 style={{ fontFamily:"'Space Grotesk',sans-serif", fontSize:17, fontWeight:600 }}>
              {detail?.installType || row.installType} Meter · {row.meterNo}
            </h2>
            <div style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:11, color: C.dim, marginTop:5, display:'flex', gap:14, flexWrap:'wrap' }}>
              <span>DT: {row.dtCode} — {row.dtName}</span>
              <span>Consumer: {row.consumerName}</span>
              <span>{row.zone} / {row.circle} / {row.division}</span>
            </div>
          </div>
          <button onClick={onClose}
            style={{ background: C.panel2, border:`1px solid ${C.border}`, color: C.dim, width:28, height:28, borderRadius:'50%', cursor:'pointer', fontSize:14, display:'flex', alignItems:'center', justifyContent:'center' }}>
            ✕
          </button>
        </div>

        {/* Tabs */}
        <div style={{ display:'flex', gap:2, padding:'0 22px', borderBottom:`1px solid ${C.border}` }}>
          {tabs.map(t => (
            <div key={t.id} onClick={() => setActiveTab(t.id)}
              style={{ fontFamily:"'Space Grotesk',sans-serif", fontSize:12, fontWeight:500, color: activeTab===t.id ? C.text : C.dim, padding:'11px 14px', cursor:'pointer', borderBottom:`2px solid ${activeTab===t.id ? C.teal : 'transparent'}` }}>
              {t.label}
            </div>
          ))}
        </div>

        {/* Body */}
        <div style={{ padding:'20px 22px', overflowY:'auto', flex:1 }}>
          {loading ? (
            <DatabaseLoading message="Loading meter details" />
          ) : (
            <>
              {/* ── UPDATE INFO ── */}
              {activeTab === 'info' && detail && (
                <div>
                  <SectionTitle>Installation Details</SectionTitle>
                  <div style={infoGrid}>
                    <InfoItem label="Installation Type"      value={detail.installType + ' Meter'} />
                    <InfoItem label="Installation Date/Time" value={detail.installedOn?.replace('T',' ')} />
                    <InfoItem label="Metering Mode"          value={detail.meteringMode || 'AMI · Cellular'} />
                    <InfoItem label="New Meter Make"         value={detail.meterMake    || 'Genus (101)'} />
                    <InfoItem label="Meter Phase Type"       value={detail.phaseType    || '3 Phase'} />
                    <InfoItem label="Actual MF"              value={detail.actualMf     || '1.000'} />
                    <InfoItem label="CT / PT Ratio"          value={`${detail.ctRatio||'1.000'} / ${detail.ptRatio||'1.000'}`} />
                    <InfoItem label="DT Rating (KVA)"        value={detail.dtRating     || '50.000'} />
                    <InfoItem label="Tender No."             value={detail.tenderNo     || '96'} />
                  </div>

                  <SectionTitle>Consumer</SectionTitle>
                  <div style={infoGrid}>
                    <InfoItem label="Consumer No. (KNO)" value={detail.consumerNo || '—'} />
                    <InfoItem label="Consumer Name"      value={detail.consumerName} />
                    <InfoItem label="Type of Premises"   value={detail.premisesType    || 'School'} />
                    <InfoItem label="Connection Type"    value={detail.connectionType  || 'Permanent'} />
                    <InfoItem label="Consumer Status"    value={detail.consumerStatus  || 'Active'} />
                    <InfoItem label="Sanctioned Load"    value={detail.sanctionedLoad  || '0.000'} />
                  </div>

                  <SectionTitle>Update Trail</SectionTitle>
                  <div style={infoGrid}>
                    <InfoItem label="Created By"   value={detail.updateInfo?.createdBy} />
                    <InfoItem label="L2 Approver"  value={detail.updateInfo?.approvedBy || '—'} />
                    <InfoItem label="Last Modified" value={detail.updateInfo?.lastModifiedOn?.replace('T',' ')} />
                    <InfoItem label="Source"        value={detail.updateInfo?.sourceChannel} />
                  </div>
                </div>
              )}

              {/* ── PAYLOAD REQUEST ── */}
              {activeTab === 'request' && payload && (
                <div>
                  <CodePanel
                    label={<><HttpTag cls="post">POST</HttpTag> {payload.request?.endpoint || '/api/v1/datasets/stream'}</>}
                    code={payload.request?.body || ''}
                  />
                  <div style={{ marginTop:10, fontSize:10.5, color: C.faint, lineHeight:1.6 }}>
                    Generated by <b style={{ color: C.dim }}>LTCTPayloadBuilder</b> · every field serialized as string per dataset contract · 62 attributes mapped.
                  </div>
                </div>
              )}

              {/* ── PAYLOAD RESPONSE ── */}
              {activeTab === 'response' && payload && (
                <div>
                  <CodePanel
                    label={<><HttpTag cls="ok200">200 OK</HttpTag> {payload.response?.latencyMs}ms</>}
                    code={payload.response?.body || ''}
                  />
                  <div style={{ marginTop:10, fontSize:10.5, color: C.faint, lineHeight:1.6 }}>
                    Acknowledged by Edge dataset stream. Downstream propagation tracked in the Sync Matrix tab.
                  </div>
                </div>
              )}

              {/* ── SYNC MATRIX ── */}
              {activeTab === 'sync' && (
                <div>
                  {/* Legend */}
                  <div style={{ display:'flex', gap:16, marginBottom:14, fontSize:10.5, color: C.dim }}>
                    <LegendItem cls="ok"      label="Synced" />
                    <LegendItem cls="pending" label="In progress" />
                    <LegendItem cls="fail"    label="Failed — retry needed" />
                    <LegendItem cls="na"      label="Not applicable" />
                  </div>

                  {/* Matrix table */}
                  <div style={{ border:`1px solid ${C.border}`, borderRadius:3, overflow:'hidden' }}>
                    <table style={{ width:'100%', borderCollapse:'collapse', background:'transparent' }}>
                      <thead>
                        <tr style={{ background: C.panel2 }}>
                          <th style={{ textAlign:'left', paddingLeft:14, fontFamily:"'Space Grotesk',sans-serif", fontSize:10.5, padding:'10px 14px', color: C.dim, fontWeight:500 }}>Target System</th>
                          {OPERATIONS.map(op => (
                            <th key={op} style={{ textAlign:'center', fontFamily:"'Space Grotesk',sans-serif", fontSize:10.5, padding:'10px 6px', color: C.dim, fontWeight:500 }}>{OP_LABELS[op]}</th>
                          ))}
                        </tr>
                      </thead>
                      <tbody>
                        {TARGETS.map(target => (
                          <tr key={target}>
                            <td style={{ textAlign:'left', paddingLeft:14, fontFamily:"'IBM Plex Mono',monospace", fontSize:11.5, color: C.text, padding:'12px 14px', borderBottom:`1px solid ${C.borderS}`, borderRight:`1px solid ${C.borderS}` }}>
                              {target}
                              <span style={{ display:'block', fontSize:'9.5px', color: C.faint, fontFamily:"'Inter',sans-serif", marginTop:1 }}>{TARGET_SUB[target]}</span>
                            </td>
                            {OPERATIONS.map(op => {
                              const cell = getCell(target, op)
                              const key  = `${target}_${op}`
                              const isRetrying = retrying === key
                              return (
                                <MatrixCell key={op} cell={cell} isRetrying={isRetrying}
                                  onRetry={() => handleRetry(target, op)} />
                              )
                            })}
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>

                  {/* Retry row for first failed */}
                  {firstFailed && (
                    <div style={{ display:'flex', justifyContent:'space-between', alignItems:'center', marginTop:16, padding:'12px 14px', background: C.panel2, border:`1px solid ${C.border}`, borderRadius:3 }}>
                      <div style={{ fontSize:12 }}>
                        <b style={{ color: C.text }}>{firstFailed.targetSystem} · {OP_LABELS[firstFailed.operation]} sync failed</b>
                        <span style={{ color: C.faint, fontSize:11, display:'block', marginTop:2 }}>
                          {firstFailed.lastAttempt ? `Last attempt ${firstFailed.lastAttempt.replace('T',' ').slice(0,16)} — ` : ''}
                          {firstFailed.failureReason} ({firstFailed.retryCount} of {firstFailed.retryLimit} retries used)
                        </span>
                      </div>
                      {firstFailed.retryCount < firstFailed.retryLimit ? (
                        <button
                          onClick={() => handleRetry(firstFailed.targetSystem, firstFailed.operation)}
                          style={{ fontFamily:"'Inter',sans-serif", fontSize:12, color: C.dim, background:'transparent', border:`1px solid ${C.border}`, padding:'7px 12px', borderRadius:3, cursor:'pointer' }}>
                          Retry Sync
                        </button>
                      ) : (
                        <button style={{ fontFamily:"'Inter',sans-serif", fontSize:12, color:C.amber, background:'transparent', border:`1px solid ${C.amberDim}`, padding:'7px 12px', borderRadius:3, cursor:'not-allowed', opacity:0.7 }}>
                          Raise Ticket
                        </button>
                      )}
                    </div>
                  )}

                  <div style={{ marginTop:10, fontSize:10.5, color: C.faint, lineHeight:1.6 }}>
                    NSC = New Service Connection · MCO = Meter Change Order · cells marked N/A do not apply to this event type.
                  </div>
                </div>
              )}
            </>
          )}
        </div>
      </div>

      <style>{`@keyframes slideIn { from { transform: translateX(100%) } to { transform: translateX(0) } }`}</style>
    </>
  )
}

/* ── Matrix cell ── */
function MatrixCell({ cell, isRetrying, onRetry }) {
  const [tooltip, setTooltip] = useState(false)
  const status = cell?.status || 'not_applicable'

  const pulseStyle = {
    synced:         { bg:C.green, ring:'rgba(73,178,125,0.4)',  anim:false },
    pending:        { bg:C.amber, ring:'transparent',           anim:true  },
    failed:         { bg:C.red, ring:'transparent',              anim:false },
    not_applicable: { bg:C.greyDot, ring:'transparent',          anim:false },
  }[status] || { bg:C.greyDot, ring:'transparent', anim:false }

  return (
    <td style={{ textAlign:'center', padding:'12px 6px', borderBottom:`1px solid ${C.borderS}`, borderRight:`1px solid ${C.borderS}`, position:'relative' }}>
      <div style={{ display:'flex', flexDirection:'column', alignItems:'center', gap:4 }}>
        {/* Pulse dot */}
        <div
          onMouseEnter={() => setTooltip(true)}
          onMouseLeave={() => setTooltip(false)}
          style={{ position:'relative', cursor: cell ? 'pointer' : 'default' }}>
          <span style={{
            width:9, height:9, borderRadius:'50%', display:'inline-block',
            background: pulseStyle.bg,
            boxShadow: status === 'synced' ? `0 0 0 3px ${pulseStyle.ring}` : 'none',
            animation: pulseStyle.anim ? 'blink 1.4s ease-in-out infinite' : 'none',
          }} />
          {/* Tooltip */}
          {tooltip && cell && cell.status !== 'not_applicable' && (
            <div style={{ position:'absolute', bottom:'calc(100% + 6px)', left:'50%', transform:'translateX(-50%)', width:200, background:C.panel2, border:`1px solid ${C.border}`, borderRadius:4, padding:'8px 10px', fontSize:10.5, color:C.text, zIndex:50, pointerEvents:'none', whiteSpace:'normal', lineHeight:1.5 }}>
              {cell.lastAttempt && <div>Last: {cell.lastAttempt.replace('T',' ').slice(0,16)}</div>}
              {cell.failureReason && <div style={{ color:C.red, marginTop:2 }}>{cell.failureReason}</div>}
              <div style={{ color:C.faint, marginTop:2 }}>Retries: {cell.retryCount}/{cell.retryLimit}</div>
            </div>
          )}
        </div>

        {/* Retry button */}
        {status === 'failed' && cell.retryCount < cell.retryLimit && (
          <button onClick={onRetry} disabled={isRetrying}
            style={{ fontSize:10, color:C.teal, background:'transparent', border:'none', cursor:'pointer', padding:0, opacity: isRetrying ? 0.5 : 1 }}>
            {isRetrying ? '…' : '↺ Retry'}
          </button>
        )}
        {status === 'failed' && cell.retryCount >= cell.retryLimit && (
          <span style={{ fontSize:9.5, color:C.amber }}>Cap reached</span>
        )}
      </div>
    </td>
  )
}

/* ── Code panel ── */
function CodePanel({ label, code }) {
  const [copied, setCopied] = useState(false)
  const copy = () => { navigator.clipboard?.writeText(code); setCopied(true); setTimeout(() => setCopied(false), 2000) }
  return (
    <div style={{ background:C.bg, border:`1px solid ${C.border}`, borderRadius:3, overflow:'hidden' }}>
      <div style={{ display:'flex', justifyContent:'space-between', alignItems:'center', padding:'8px 12px', background:C.panel2, borderBottom:`1px solid ${C.border}` }}>
        <div style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10.5, color:C.dim, display:'flex', alignItems:'center', gap:8 }}>{label}</div>
        <button onClick={copy} style={{ fontFamily:"'Inter',sans-serif", fontSize:10.5, color: copied ? C.green : C.faint, cursor:'pointer', background:'none', border:'none' }}>
          {copied ? 'Copied!' : 'Copy'}
        </button>
      </div>
      <pre style={{ margin:0, padding:14, fontFamily:"'IBM Plex Mono',monospace", fontSize:11.5, lineHeight:1.65, color:C.text, overflowX:'auto', maxHeight:380 }}>
        {code}
      </pre>
    </div>
  )
}

function HttpTag({ cls, children }) {
  const styles = {
    post:  { background:C.tealDim, color:C.teal },
    ok200: { background:'rgba(73,178,125,0.12)', color:'#49B27D' },
  }[cls] || {}
  return <span style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:10, padding:'1px 6px', borderRadius:3, ...styles }}>{children}</span>
}

function LegendItem({ cls, label }) {
  const bg = { ok:C.green, pending:C.amber, fail:C.red, na:C.greyDot }[cls]
  return (
    <span style={{ display:'flex', alignItems:'center', gap:5 }}>
      <i style={{ width:9, height:9, borderRadius:'50%', display:'inline-block', background: bg, animation: cls==='pending' ? 'blink 1.4s ease-in-out infinite' : 'none' }} />
      {label}
    </span>
  )
}

function SectionTitle({ children }) {
  return (
    <div style={{ fontFamily:"'Space Grotesk',sans-serif", fontSize:11, textTransform:'uppercase', letterSpacing:'0.8px', color:C.faint, margin:'22px 0 12px', paddingTop:16, borderTop:`1px solid ${C.borderS}` }}>
      {children}
    </div>
  )
}

function InfoItem({ label, value }) {
  return (
    <div>
      <label style={{ display:'block', fontSize:'9.5px', textTransform:'uppercase', letterSpacing:'0.6px', color:C.faint, marginBottom:4 }}>{label}</label>
      <div style={{ fontFamily:"'IBM Plex Mono',monospace", fontSize:12.5, color:C.text }}>{value || '—'}</div>
    </div>
  )
}

const infoGrid = { display:'grid', gridTemplateColumns:'repeat(3,1fr)', gap:'14px 20px' }
