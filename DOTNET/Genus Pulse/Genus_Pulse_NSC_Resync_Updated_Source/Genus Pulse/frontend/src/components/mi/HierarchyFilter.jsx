import { useEffect, useState } from 'react'
import { miApi } from '../../api/miClient'

const LEVELS = ['zone', 'circle', 'division', 'subdivision', 'substation']
const LABELS = { zone: 'Zone (L1)', circle: 'Circle (L2)', division: 'Division (L3)', subdivision: 'Sub-Division (L4)', substation: 'Substation (L5)' }

export default function HierarchyFilter({ value, onChange }) {
  const [options, setOptions] = useState({})

  useEffect(() => {
    miApi.getHierarchy('zone', null).then(nodes =>
      setOptions(o => ({ ...o, zone: nodes }))
    )
  }, [])

  const handleChange = async (level, val) => {
    const idx = LEVELS.indexOf(level)
    const reset = {}
    LEVELS.slice(idx + 1).forEach(l => { reset[l] = '' })
    const next = { ...value, [level]: val, ...reset }
    onChange(next)

    if (val && idx < LEVELS.length - 1) {
      const nextLevel = LEVELS[idx + 1]
      const nodes = await miApi.getHierarchy(nextLevel, val)
      setOptions(o => ({ ...o, [nextLevel]: nodes }))
    }
  }

  return (
    <div className="flex flex-wrap gap-2">
      {LEVELS.map((level, idx) => (
        <select
          key={level}
          value={value[level] || ''}
          disabled={idx > 0 && !value[LEVELS[idx - 1]]}
          onChange={e => handleChange(level, e.target.value)}
          className="text-xs border border-gray-200 rounded-lg px-2 py-1.5 bg-white focus:outline-none focus:ring-2 focus:ring-emerald-400 disabled:opacity-40"
        >
          <option value="">{LABELS[level]} — All</option>
          {(options[level] || []).map(n => (
            <option key={n.value} value={n.value}>{n.label}</option>
          ))}
        </select>
      ))}
    </div>
  )
}
