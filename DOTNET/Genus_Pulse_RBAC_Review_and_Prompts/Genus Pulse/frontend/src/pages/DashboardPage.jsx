import { useNavigate } from 'react-router-dom'
import { Hash, Users, ArrowRight, Zap } from 'lucide-react'

export default function DashboardPage() {
  const navigate = useNavigate()
  return (
    <div className="space-y-6">
      <div>
        <h1 className="page-title">Welcome to Genus Pulse</h1>
        <p className="page-subtitle">MDMS Monitoring &amp; Observability Platform</p>
      </div>

      {/* Active modules */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-5 max-w-2xl">
        <button onClick={() => navigate('/meter-tracker')}
          className="card-p text-left hover:shadow-md hover:border-emerald-200 transition-all group">
          <div className="flex items-center gap-3 mb-3">
            <div className="w-10 h-10 bg-emerald-100 rounded-xl flex items-center justify-center group-hover:bg-emerald-200 transition-colors">
              <Hash size={20} className="text-emerald-700" />
            </div>
            <div>
              <p className="font-semibold text-gray-800 text-sm">Meter Number Tracker</p>
              <p className="text-xs text-gray-400">Trace meters across all tables</p>
            </div>
          </div>
          <p className="text-xs text-gray-500 mb-3">
            Search one or multiple meter numbers across meterimage, meterinstallation, initialmaster, and 7 other tables.
          </p>
          <span className="flex items-center gap-1 text-xs font-semibold text-emerald-600 group-hover:gap-2 transition-all">
            Open Tracker <ArrowRight size={13} />
          </span>
        </button>

        <button onClick={() => navigate('/consumer-search')}
          className="card-p text-left hover:shadow-md hover:border-blue-200 transition-all group">
          <div className="flex items-center gap-3 mb-3">
            <div className="w-10 h-10 bg-blue-100 rounded-xl flex items-center justify-center group-hover:bg-blue-200 transition-colors">
              <Users size={20} className="text-blue-700" />
            </div>
            <div>
              <p className="font-semibold text-gray-800 text-sm">Consumer Number Search</p>
              <p className="text-xs text-gray-400">Find all meters per consumer</p>
            </div>
          </div>
          <p className="text-xs text-gray-500 mb-3">
            Search meter installations by consumer number. Returns every matching meter row with extension fields and source status.
          </p>
          <span className="flex items-center gap-1 text-xs font-semibold text-blue-600 group-hover:gap-2 transition-all">
            Open Search <ArrowRight size={13} />
          </span>
        </button>
      </div>

      <div className="flex items-center gap-2 text-xs text-gray-400 mt-2">
        <Zap size={12} className="text-emerald-400" />
        Other modules (Reports, Health, Scheduler, MI Console) are available in upcoming phases.
      </div>
    </div>
  )
}
