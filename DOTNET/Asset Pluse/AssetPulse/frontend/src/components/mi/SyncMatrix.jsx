import { useState } from 'react'
import SyncStatusBadge from './SyncStatusBadge'
import { miApi } from '../../api/miClient'
import { RefreshCw, Ticket } from 'lucide-react'

const TARGETS    = ['Asset', 'MI', 'Consumer', 'SPM']
const OPERATIONS = ['InitialSync', 'NSC', 'MCO', 'AttributeChange', 'InternalUpdate']
const OP_LABELS  = { InitialSync: 'Initial Sync', NSC: 'NSC', MCO: 'MCO', AttributeChange: 'Attr. Change', InternalUpdate: 'Internal Upd.' }

export default function SyncMatrix({ miId, cells: initialCells, onRetried }) {
  const [cells, setCells]     = useState(initialCells || [])
  const [loading, setLoading] = useState(null)
  const [tooltip, setTooltip] = useState(null)

  const getCell = (target, op) =>
    cells.find(c => c.targetSystem === target && c.operation === op)

  const handleRetry = async (target, op) => {
    const key = `${target}_${op}`
    setLoading(key)
    try {
      await miApi.retry(miId, target, op)
      setCells(prev => prev.map(c =>
        c.targetSystem === target && c.operation === op
          ? { ...c, status: 'pending', retryCount: c.retryCount + 1 }
          : c
      ))
      onRetried?.()
    } catch (err) {
      alert(err?.response?.data?.message || 'Retry failed')
    } finally {
      setLoading(null)
    }
  }

  return (
    <div className="overflow-x-auto">
      <table className="w-full text-xs border-collapse">
        <thead>
          <tr className="bg-gray-50">
            <th className="text-left px-3 py-2 font-semibold text-gray-500 border border-gray-100 w-28">Target</th>
            {OPERATIONS.map(op => (
              <th key={op} className="px-3 py-2 font-semibold text-gray-500 border border-gray-100 text-center">
                {OP_LABELS[op]}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {TARGETS.map(target => (
            <tr key={target} className="hover:bg-gray-50/50">
              <td className="px-3 py-2 font-semibold text-gray-700 border border-gray-100 bg-gray-50">{target}</td>
              {OPERATIONS.map(op => {
                const cell = getCell(target, op)
                const key  = `${target}_${op}`
                const isLoading = loading === key
                return (
                  <td key={op} className="px-3 py-2 border border-gray-100 text-center relative">
                    <div className="flex flex-col items-center gap-1">
                      <div
                        className="cursor-pointer"
                        onMouseEnter={() => cell && setTooltip({ key, cell })}
                        onMouseLeave={() => setTooltip(null)}
                      >
                        <SyncStatusBadge status={cell?.status ?? 'not_applicable'} />
                      </div>

                      {cell?.status === 'failed' && cell.retryCount < cell.retryLimit && (
                        <button
                          onClick={() => handleRetry(target, op)}
                          disabled={isLoading}
                          className="flex items-center gap-1 text-xs text-blue-600 hover:text-blue-800 disabled:opacity-50"
                        >
                          <RefreshCw size={10} className={isLoading ? 'animate-spin' : ''} />
                          Retry
                        </button>
                      )}

                      {cell?.status === 'failed' && cell.retryCount >= cell.retryLimit && (
                        <button className="flex items-center gap-1 text-xs text-orange-500 cursor-not-allowed" disabled>
                          <Ticket size={10} />
                          Raise Ticket
                        </button>
                      )}
                    </div>

                    {tooltip?.key === key && (
                      <div className="absolute z-50 bottom-full left-1/2 -translate-x-1/2 mb-1 w-52 bg-gray-900 text-white text-xs rounded-lg p-2 shadow-xl pointer-events-none">
                        {cell.lastAttempt && <p>Last: {new Date(cell.lastAttempt).toLocaleString()}</p>}
                        {cell.failureReason && <p className="text-red-300 mt-1">{cell.failureReason}</p>}
                        <p>Retries: {cell.retryCount}/{cell.retryLimit}</p>
                      </div>
                    )}
                  </td>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
