import { useState } from 'react'
import { Copy, Check, AlertTriangle } from 'lucide-react'

function JsonBlock({ json }) {
  const [copied, setCopied] = useState(false)

  const handleCopy = () => {
    navigator.clipboard.writeText(json || '')
    setCopied(true)
    setTimeout(() => setCopied(false), 2000)
  }

  let parsed = null
  try { parsed = JSON.parse(json) } catch { /* raw */ }

  return (
    <div className="relative">
      <button
        onClick={handleCopy}
        className="absolute top-2 right-2 p-1.5 rounded-lg bg-gray-700 hover:bg-gray-600 text-gray-300 hover:text-white transition-colors"
      >
        {copied ? <Check size={13} /> : <Copy size={13} />}
      </button>
      <pre className="bg-gray-900 text-green-300 text-xs rounded-xl p-4 overflow-auto max-h-64 font-mono leading-relaxed">
        {parsed ? JSON.stringify(parsed, null, 2) : (json || 'No data')}
      </pre>
    </div>
  )
}

export default function PayloadViewer({ payloads }) {
  const [activeTarget, setActiveTarget] = useState(null)
  const [tab, setTab] = useState('request')

  const targets = [...new Set((payloads || []).map(p => p.targetSystem))]
  const selected = activeTarget || targets[0]
  const ops = (payloads || []).filter(p => p.targetSystem === selected)
  const [activeOp, setActiveOp] = useState(null)
  const op = ops.find(o => o.operation === (activeOp || ops[0]?.operation)) || ops[0]

  const hasRejections = op?.responsePayload && (() => {
    try { return JSON.parse(op.responsePayload).rejected_rows > 0 } catch { return false }
  })()

  return (
    <div className="space-y-4">
      {/* Target selector */}
      <div className="flex gap-2 flex-wrap">
        {targets.map(t => (
          <button
            key={t}
            onClick={() => { setActiveTarget(t); setActiveOp(null) }}
            className={`px-3 py-1 rounded-lg text-xs font-medium transition-colors ${
              selected === t ? 'bg-emerald-600 text-white' : 'bg-gray-100 text-gray-600 hover:bg-gray-200'
            }`}
          >
            {t}
          </button>
        ))}
      </div>

      {/* Operation selector */}
      <div className="flex gap-2 flex-wrap">
        {ops.map(o => (
          <button
            key={o.operation}
            onClick={() => setActiveOp(o.operation)}
            className={`px-3 py-1 rounded-lg text-xs font-medium transition-colors ${
              (activeOp || ops[0]?.operation) === o.operation
                ? 'bg-blue-600 text-white'
                : 'bg-gray-100 text-gray-600 hover:bg-gray-200'
            }`}
          >
            {o.operation}
          </button>
        ))}
      </div>

      {op && (
        <>
          {/* Meta */}
          <div className="flex items-center gap-4 text-xs text-gray-500">
            <span>HTTP: <strong className={op.httpStatus === 200 ? 'text-emerald-600' : 'text-red-600'}>{op.httpStatus ?? '—'}</strong></span>
            <span>Latency: <strong>{op.latencyMs ? `${op.latencyMs}ms` : '—'}</strong></span>
            {op.lastAttempt && <span>Last: <strong>{new Date(op.lastAttempt).toLocaleString()}</strong></span>}
          </div>

          {/* Rejection banner */}
          {hasRejections && (
            <div className="flex items-start gap-2 bg-red-50 border border-red-200 rounded-xl p-3 text-xs text-red-700">
              <AlertTriangle size={14} className="mt-0.5 flex-shrink-0" />
              <div>
                <strong>Rejected rows detected.</strong>
                {op.failureReason && <p className="mt-0.5">{op.failureReason}</p>}
              </div>
            </div>
          )}

          {/* Tabs */}
          <div className="flex gap-1 border-b border-gray-100">
            {['request', 'response'].map(t => (
              <button
                key={t}
                onClick={() => setTab(t)}
                className={`px-4 py-2 text-xs font-medium capitalize transition-colors border-b-2 -mb-px ${
                  tab === t ? 'border-emerald-500 text-emerald-700' : 'border-transparent text-gray-500 hover:text-gray-700'
                }`}
              >
                Payload {t === 'request' ? 'Request' : 'Response'}
              </button>
            ))}
          </div>

          <JsonBlock json={tab === 'request' ? op.requestPayload : op.responsePayload} />
        </>
      )}
    </div>
  )
}
