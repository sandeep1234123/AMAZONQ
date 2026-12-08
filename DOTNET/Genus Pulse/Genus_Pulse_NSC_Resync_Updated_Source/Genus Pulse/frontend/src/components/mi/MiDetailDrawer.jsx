import { useEffect, useState } from 'react'
import { X, Info, Code2, Grid3x3 } from 'lucide-react'
import { miApi } from '../../api/miClient'
import DatabaseLoading from '../DatabaseLoading'
import SyncStatusBadge from './SyncStatusBadge'
import SyncMatrix from './SyncMatrix'
import PayloadViewer from './PayloadViewer'

const TABS = [
  { id: 'info',    label: 'Update Info',  icon: Info },
  { id: 'payload', label: 'Payload',      icon: Code2 },
  { id: 'matrix',  label: 'Sync Matrix',  icon: Grid3x3 },
]

export default function MiDetailDrawer({ miId, onClose }) {
  const [tab,     setTab]     = useState('info')
  const [detail,  setDetail]  = useState(null)
  const [matrix,  setMatrix]  = useState(null)
  const [payload, setPayload] = useState(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    if (!miId) return
    setLoading(true)
    Promise.all([
      miApi.getDetail(miId),
      miApi.getSyncMatrix(miId),
      miApi.getPayload(miId),
    ]).then(([d, m, p]) => {
      setDetail(d)
      setMatrix(m)
      setPayload(Array.isArray(p) ? p : [])
    }).finally(() => setLoading(false))
  }, [miId])

  if (!miId) return null

  return (
    <div className="fixed inset-0 z-50 flex justify-end">
      {/* Backdrop */}
      <div className="absolute inset-0 bg-black/30 backdrop-blur-sm" onClick={onClose} />

      {/* Drawer */}
      <div className="relative w-full max-w-2xl bg-white shadow-2xl flex flex-col h-full overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-gray-100 bg-gradient-to-r from-emerald-50 to-teal-50">
          <div>
            <h2 className="font-bold text-gray-800 text-base">
              Meter: {detail?.meterNo ?? miId}
            </h2>
            {detail && (
              <p className="text-xs text-gray-500 mt-0.5">
                {detail.installType} · {detail.hierarchy?.zone} / {detail.hierarchy?.circle}
              </p>
            )}
          </div>
          <div className="flex items-center gap-3">
            {detail && <SyncStatusBadge status={detail.overallSyncStatus} />}
            <button onClick={onClose} className="p-1.5 rounded-lg hover:bg-gray-100 text-gray-500">
              <X size={18} />
            </button>
          </div>
        </div>

        {/* Tabs */}
        <div className="flex border-b border-gray-100 px-6">
          {TABS.map(t => (
            <button
              key={t.id}
              onClick={() => setTab(t.id)}
              className={`flex items-center gap-1.5 px-4 py-3 text-xs font-medium border-b-2 -mb-px transition-colors ${
                tab === t.id
                  ? 'border-emerald-500 text-emerald-700'
                  : 'border-transparent text-gray-500 hover:text-gray-700'
              }`}
            >
              <t.icon size={13} />
              {t.label}
            </button>
          ))}
        </div>

        {/* Content */}
        <div className="flex-1 overflow-y-auto p-6">
          {loading ? (
            <DatabaseLoading message="Loading meter details" className="h-40" />
          ) : (
            <>
              {tab === 'info' && detail && (
                <div className="space-y-6">
                  <Section title="Installation Details">
                    <Row label="Meter No."     value={detail.meterNo} />
                    <Row label="Install Type"  value={detail.installType} />
                    <Row label="Installed On"  value={new Date(detail.installedOn).toLocaleString()} />
                    <Row label="Lifecycle"     value={detail.lifecycleStage} />
                    <Row label="Last Event"    value={detail.lastEvent} />
                    {detail.supersededById && <Row label="Superseded By" value={detail.supersededById} />}
                  </Section>

                  <Section title="Consumer Details">
                    <Row label="Consumer Name" value={detail.consumerName} />
                    <Row label="Consumer No."  value={detail.consumerNo || '—'} />
                    <Row label="DT Code"       value={detail.dtCode} />
                    <Row label="DT Name"       value={detail.dtName} />
                  </Section>

                  <Section title="Hierarchy">
                    <Row label="Zone"         value={detail.hierarchy?.zone} />
                    <Row label="Circle"       value={detail.hierarchy?.circle} />
                    <Row label="Division"     value={detail.hierarchy?.division} />
                    <Row label="Sub-Division" value={detail.hierarchy?.subDivision} />
                    <Row label="Substation"   value={detail.hierarchy?.substation} />
                  </Section>

                  <Section title="Update Trail">
                    <Row label="Created By"    value={detail.updateInfo?.createdBy} />
                    <Row label="Approved By"   value={detail.updateInfo?.approvedBy || '—'} />
                    <Row label="Source"        value={detail.updateInfo?.sourceChannel} />
                    <Row label="Created On"    value={new Date(detail.updateInfo?.createdOn).toLocaleString()} />
                    {detail.updateInfo?.lastModifiedOn && (
                      <Row label="Last Modified" value={new Date(detail.updateInfo.lastModifiedOn).toLocaleString()} />
                    )}
                  </Section>
                </div>
              )}

              {tab === 'payload' && (
                <PayloadViewer payloads={payload} />
              )}

              {tab === 'matrix' && matrix && (
                <SyncMatrix
                  miId={miId}
                  cells={matrix.cells}
                  onRetried={() => miApi.getSyncMatrix(miId).then(m => setMatrix(m))}
                />
              )}
            </>
          )}
        </div>
      </div>
    </div>
  )
}

function Section({ title, children }) {
  return (
    <div>
      <h3 className="text-xs font-bold text-gray-400 uppercase tracking-widest mb-3">{title}</h3>
      <div className="bg-gray-50 rounded-xl divide-y divide-gray-100">{children}</div>
    </div>
  )
}

function Row({ label, value }) {
  return (
    <div className="flex items-center px-4 py-2.5 gap-4">
      <span className="text-xs text-gray-500 w-32 flex-shrink-0">{label}</span>
      <span className="text-xs text-gray-800 font-medium">{value ?? '—'}</span>
    </div>
  )
}
