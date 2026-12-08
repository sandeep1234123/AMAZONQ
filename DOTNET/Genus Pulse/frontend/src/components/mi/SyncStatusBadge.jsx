export default function SyncStatusBadge({ status }) {
  const map = {
    synced:         'bg-emerald-100 text-emerald-700 border border-emerald-200',
    pending:        'bg-amber-100  text-amber-700  border border-amber-200',
    failed:         'bg-red-100    text-red-700    border border-red-200',
    not_applicable: 'bg-gray-100   text-gray-400   border border-gray-200',
  }
  const label = {
    synced: 'Synced', pending: 'Pending', failed: 'Failed', not_applicable: 'N/A'
  }
  const cls = map[status] ?? map.not_applicable
  return (
    <span className={`inline-flex items-center px-2 py-0.5 rounded-full text-xs font-medium ${cls}`}>
      {label[status] ?? status}
    </span>
  )
}
