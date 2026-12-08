import { useEffect, useState } from 'react'
import { rolesApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import { ShieldCheck, Plus, Trash2, Edit2 } from 'lucide-react'
import DatabaseLoading from '../components/DatabaseLoading'

export default function RolesPage() {
  const { hasPermission } = useAuthStore()
  const canManage = hasPermission('roles:manage')

  const [roles, setRoles]           = useState([])
  const [allPerms, setAllPerms]     = useState([])
  const [selected, setSelected]     = useState(null)   // role detail
  const [modal, setModal]           = useState(null)   // null | 'create' | 'edit' | 'permissions'
  const [form, setForm]             = useState({ roleName: '', description: '' })
  const [checkedPerms, setChecked]  = useState(new Set())
  const [saving, setSaving]         = useState(false)
  const [loading, setLoading]       = useState(true)
  const [detailLoading, setDetailLoading] = useState(false)
  const [loadError, setLoadError]   = useState('')
  const [error, setError]           = useState('')

  useEffect(() => {
    Promise.all([rolesApi.getAll(), rolesApi.getPermissions()])
      .then(([roleList, permissions]) => {
        setRoles(roleList)
        setAllPerms(permissions)
      })
      .catch(e => setLoadError(e.response?.data?.message ?? 'Unable to load roles and permissions.'))
      .finally(() => setLoading(false))
  }, [])

  async function loadDetail(roleId) {
    setDetailLoading(true)
    try {
      const detail = await rolesApi.getById(roleId)
      setSelected(detail)
      return detail
    } finally {
      setDetailLoading(false)
    }
  }

  async function openCreate() {
    setForm({ roleName: '', description: '' })
    setChecked(new Set())
    setError('')
    setModal('create')
  }

  async function openEdit(role) {
    setForm({ roleName: role.roleName, description: role.description })
    setError('')
    setModal({ type: 'edit', role })
  }

  async function openPermissions(role) {
    const detail = await loadDetail(role.roleId)
    setChecked(new Set(detail.permissions.map(p => p.key)))
    setError('')
    setModal({ type: 'permissions', role })
  }

  async function handleSave() {
    setSaving(true); setError('')
    try {
      if (modal === 'create') {
        await rolesApi.create({ roleName: form.roleName, description: form.description, permissionKeys: [...checkedPerms] })
      } else if (modal?.type === 'edit') {
        await rolesApi.update(modal.role.roleId, { roleName: form.roleName, description: form.description })
      } else if (modal?.type === 'permissions') {
        await rolesApi.setPermissions(modal.role.roleId, { permissionKeys: [...checkedPerms] })
      }
      setModal(null)
      rolesApi.getAll().then(setRoles)
    } catch (e) {
      setError(e.response?.data?.message ?? 'Save failed')
    } finally { setSaving(false) }
  }

  async function handleDelete(role) {
    if (!window.confirm(`Delete role "${role.roleName}"?`)) return
    try {
      await rolesApi.delete(role.roleId)
      setRoles(r => r.filter(x => x.roleId !== role.roleId))
      if (selected?.roleId === role.roleId) setSelected(null)
    } catch (e) { alert(e.response?.data?.message ?? 'Delete failed') }
  }

  // Group permissions by menuKey
  const permsByMenu = allPerms.reduce((acc, p) => {
    if (!acc[p.menuKey]) acc[p.menuKey] = []
    acc[p.menuKey].push(p)
    return acc
  }, {})

  const menuLabels = { dashboard: 'Dashboard', metertracker: 'Meter Number Tracker', users: 'Users', roles: 'Roles & Permissions' }

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-800">Roles & Permissions</h1>
          <p className="text-sm text-gray-500">Manage roles and their menu access</p>
        </div>
        {canManage && (
          <button onClick={openCreate}
            className="flex items-center gap-2 px-4 py-2 bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 text-sm font-medium">
            <Plus size={16} /> New Role
          </button>
        )}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Role list */}
        <div className="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
          <div className="px-4 py-3 border-b border-gray-100 text-xs font-semibold text-gray-500 uppercase tracking-wider">Roles</div>
          <ul className="divide-y divide-gray-50">
            {loading ? (
              <li className="p-0"><DatabaseLoading message="Loading roles" /></li>
            ) : roles.map(r => (
              <li key={r.roleId}
                onClick={() => loadDetail(r.roleId)}
                className={`px-4 py-3 cursor-pointer hover:bg-gray-50 transition-colors flex items-center justify-between ${selected?.roleId === r.roleId ? 'bg-emerald-50' : ''}`}>
                <div className="flex items-center gap-2">
                  <ShieldCheck size={16} className={r.isSystem ? 'text-amber-500' : 'text-emerald-500'} />
                  <div>
                    <p className="text-sm font-medium text-gray-800">{r.roleName}</p>
                    {r.isSystem && <p className="text-xs text-amber-600">System role</p>}
                  </div>
                </div>
                {canManage && !r.isSystem && (
                  <div className="flex gap-1" onClick={e => e.stopPropagation()}>
                    <button onClick={() => openEdit(r)} className="p-1 text-gray-400 hover:text-blue-500"><Edit2 size={13} /></button>
                    <button onClick={() => handleDelete(r)} className="p-1 text-gray-400 hover:text-red-500"><Trash2 size={13} /></button>
                  </div>
                )}
              </li>
            ))}
            {!loading && loadError && <li className="px-4 py-6 text-center text-red-600 text-sm">{loadError}</li>}
            {!loading && !loadError && roles.length === 0 && <li className="px-4 py-6 text-center text-gray-400 text-sm">No roles found</li>}
          </ul>
        </div>

        {/* Role detail */}
        <div className="lg:col-span-2 bg-white rounded-xl shadow-sm border border-gray-100">
          {detailLoading ? (
            <DatabaseLoading message="Loading role details" className="h-40" />
          ) : selected ? (
            <div>
              <div className="px-6 py-4 border-b border-gray-100 flex items-center justify-between">
                <div>
                  <h2 className="font-bold text-gray-800">{selected.roleName}</h2>
                  <p className="text-xs text-gray-500">{selected.description || 'No description'}</p>
                </div>
                {canManage && !selected.isSystem && (
                  <button onClick={() => openPermissions(selected)}
                    className="px-3 py-1.5 text-xs bg-emerald-600 text-white rounded-lg hover:bg-emerald-700">
                    Edit Permissions
                  </button>
                )}
              </div>
              <div className="p-6">
                <p className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-3">Assigned Permissions</p>
                {selected.permissions?.length > 0 ? (
                  <div className="space-y-3">
                    {Object.entries(
                      selected.permissions.reduce((acc, p) => {
                        if (!acc[p.menuKey]) acc[p.menuKey] = []
                        acc[p.menuKey].push(p)
                        return acc
                      }, {})
                    ).map(([menuKey, perms]) => (
                      <div key={menuKey}>
                        <p className="text-xs font-medium text-gray-600 mb-1">{menuLabels[menuKey] ?? menuKey}</p>
                        <div className="flex flex-wrap gap-2">
                          {perms.map(p => (
                            <span key={p.key} className="px-2 py-0.5 bg-emerald-50 text-emerald-700 rounded-full text-xs">{p.label}</span>
                          ))}
                        </div>
                      </div>
                    ))}
                  </div>
                ) : (
                  <p className="text-sm text-gray-400">No permissions assigned</p>
                )}
              </div>
            </div>
          ) : (
            <div className="flex items-center justify-center h-48 text-gray-400 text-sm">
              Select a role to view details
            </div>
          )}
        </div>
      </div>

      {/* Modal */}
      {modal && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-xl p-6 w-full max-w-lg shadow-xl max-h-[90vh] overflow-y-auto">
            <h2 className="text-lg font-bold mb-4">
              {modal === 'create' ? 'New Role' : modal?.type === 'edit' ? 'Edit Role' : `Permissions — ${modal?.role?.roleName}`}
            </h2>

            {(modal === 'create' || modal?.type === 'edit') && (
              <div className="space-y-3 mb-4">
                <div>
                  <label className="block text-xs font-medium text-gray-600 mb-1">Role Name</label>
                  <input value={form.roleName} onChange={e => setForm(f => ({...f, roleName: e.target.value}))}
                    className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-300" />
                </div>
                <div>
                  <label className="block text-xs font-medium text-gray-600 mb-1">Description</label>
                  <input value={form.description} onChange={e => setForm(f => ({...f, description: e.target.value}))}
                    className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-300" />
                </div>
              </div>
            )}

            {(modal === 'create' || modal?.type === 'permissions') && (
              <div>
                <p className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-3">Permissions by Menu</p>
                <div className="space-y-4">
                  {Object.entries(permsByMenu).map(([menuKey, perms]) => (
                    <div key={menuKey} className="border border-gray-100 rounded-lg p-3">
                      <p className="text-sm font-semibold text-gray-700 mb-2">{menuLabels[menuKey] ?? menuKey}</p>
                      <div className="space-y-1.5">
                        {perms.map(p => (
                          <label key={p.key} className="flex items-center gap-2 cursor-pointer">
                            <input type="checkbox" checked={checkedPerms.has(p.key)}
                              onChange={e => {
                                setChecked(prev => {
                                  const next = new Set(prev)
                                  e.target.checked ? next.add(p.key) : next.delete(p.key)
                                  return next
                                })
                              }}
                              className="rounded text-emerald-600" />
                            <span className="text-sm text-gray-700">{p.label}</span>
                            <span className="text-xs text-gray-400">{p.description}</span>
                          </label>
                        ))}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}

            {error && <p className="text-red-500 text-sm mt-3">{error}</p>}
            <div className="flex justify-end gap-3 mt-5">
              <button onClick={() => setModal(null)} className="px-4 py-2 text-sm border rounded-lg hover:bg-gray-50">Cancel</button>
              <button onClick={handleSave} disabled={saving}
                className="px-4 py-2 text-sm bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 disabled:opacity-50">
                {saving ? 'Saving…' : 'Save'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
