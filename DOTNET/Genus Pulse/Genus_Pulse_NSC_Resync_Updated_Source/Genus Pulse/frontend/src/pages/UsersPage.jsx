import { useEffect, useState } from 'react'
import { usersApi, rolesApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import { UserPlus, Search } from 'lucide-react'
import DatabaseLoading from '../components/DatabaseLoading'

export default function UsersPage() {
  const { hasPermission } = useAuthStore()
  const [users, setUsers]   = useState([])
  const [roles, setRoles]   = useState([])
  const [search, setSearch] = useState('')
  const [page, setPage]     = useState(1)
  const [total, setTotal]   = useState(0)
  const [modal, setModal]   = useState(null)   // null | 'create' | user-object
  const [form, setForm]     = useState({ username:'', password:'', fullName:'', email:'', mobile:'', roleId:'' })
  const [saving, setSaving] = useState(false)
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [error, setError]   = useState('')
  const PAGE_SIZE = 20

  useEffect(() => { loadUsers() }, [page, search])  // eslint-disable-line
  useEffect(() => { rolesApi.getAll().then(setRoles).catch(() => {}) }, [])

  async function loadUsers() {
    setLoading(true)
    setLoadError('')
    try {
      const res = await usersApi.getAll({ page, pageSize: PAGE_SIZE, search: search || undefined })
      setUsers(res.items ?? [])
      setTotal(res.totalCount ?? 0)
    } catch (e) {
      setUsers([])
      setLoadError(e.response?.data?.message ?? 'Unable to load users.')
    } finally {
      setLoading(false)
    }
  }

  function openCreate() {
    setForm({ username:'', password:'', fullName:'', email:'', mobile:'', roleId: roles[0]?.roleId ?? '' })
    setError('')
    setModal('create')
  }

  function openEdit(u) {
    setForm({ username: u.username, password:'', fullName: u.fullName, email: u.email, mobile: u.mobile ?? '',
              roleId: u.roles?.[0]?.roleId ?? '' })
    setError('')
    setModal(u)
  }

  async function handleSave() {
    setSaving(true); setError('')
    try {
      if (modal === 'create') {
        await usersApi.create({ ...form, roleId: Number(form.roleId) })
      } else {
        await usersApi.update(modal.userId, {
          fullName: form.fullName, email: form.email, mobile: form.mobile,
          isActive: true, roleId: Number(form.roleId)
        })
      }
      setModal(null)
      loadUsers()
    } catch (e) {
      setError(e.response?.data?.message ?? 'Save failed')
    } finally { setSaving(false) }
  }

  async function handleDeactivate(id) {
    if (!window.confirm('Deactivate this user?')) return
    try { await usersApi.deactivate(id); loadUsers() }
    catch (e) { alert(e.response?.data?.message ?? 'Failed') }
  }

  const totalPages = Math.ceil(total / PAGE_SIZE)

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-800">Users</h1>
          <p className="text-sm text-gray-500">{total} total users</p>
        </div>
        {hasPermission('users:create') && (
          <button onClick={openCreate}
            className="flex items-center gap-2 px-4 py-2 bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 transition-colors text-sm font-medium">
            <UserPlus size={16} /> New User
          </button>
        )}
      </div>

      {/* Search */}
      <div className="relative mb-4">
        <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" />
        <input value={search} onChange={e => { setSearch(e.target.value); setPage(1) }}
          placeholder="Search by username, name or email…"
          className="w-full pl-9 pr-4 py-2 border border-gray-200 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-emerald-300" />
      </div>

      {/* Table */}
      <div className="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
        <table className="w-full text-sm">
          <thead className="bg-gray-50 border-b border-gray-100">
            <tr>
              {['Username','Full Name','Email','Role','Status',''].map(h => (
                <th key={h} className="text-left px-4 py-3 text-xs font-semibold text-gray-500 uppercase tracking-wider">{h}</th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {loading ? (
              <tr><td colSpan={6} className="p-0"><DatabaseLoading message="Loading users" /></td></tr>
            ) : users.map(u => (
              <tr key={u.userId} className="hover:bg-gray-50 transition-colors">
                <td className="px-4 py-3 font-medium text-gray-800">{u.username}</td>
                <td className="px-4 py-3 text-gray-600">{u.fullName}</td>
                <td className="px-4 py-3 text-gray-500">{u.email}</td>
                <td className="px-4 py-3">
                  <span className="px-2 py-0.5 bg-emerald-50 text-emerald-700 rounded-full text-xs font-medium">
                    {u.roles?.[0]?.roleName ?? '—'}
                  </span>
                </td>
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${u.isActive ? 'bg-green-50 text-green-700' : 'bg-red-50 text-red-600'}`}>
                    {u.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                <td className="px-4 py-3 text-right space-x-2">
                  {hasPermission('users:update') && (
                    <button onClick={() => openEdit(u)} className="text-xs text-blue-600 hover:underline">Edit</button>
                  )}
                  {hasPermission('users:deactivate') && u.isActive && (
                    <button onClick={() => handleDeactivate(u.userId)} className="text-xs text-red-500 hover:underline">Deactivate</button>
                  )}
                </td>
              </tr>
            ))}
            {!loading && !loadError && users.length === 0 && (
              <tr><td colSpan={6} className="px-4 py-8 text-center text-gray-400">No users found</td></tr>
            )}
            {!loading && loadError && (
              <tr><td colSpan={6} className="px-4 py-8 text-center text-red-600">{loadError}</td></tr>
            )}
          </tbody>
        </table>
      </div>

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex justify-end gap-2 mt-4">
          <button disabled={page <= 1} onClick={() => setPage(p => p - 1)}
            className="px-3 py-1 text-sm border rounded disabled:opacity-40">Prev</button>
          <span className="px-3 py-1 text-sm text-gray-500">{page} / {totalPages}</span>
          <button disabled={page >= totalPages} onClick={() => setPage(p => p + 1)}
            className="px-3 py-1 text-sm border rounded disabled:opacity-40">Next</button>
        </div>
      )}

      {/* Modal */}
      {modal && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-xl p-6 w-full max-w-md shadow-xl">
            <h2 className="text-lg font-bold mb-4">{modal === 'create' ? 'New User' : 'Edit User'}</h2>
            <div className="space-y-3">
              {modal === 'create' && (
                <>
                  <Field label="Username"><input value={form.username} onChange={e => setForm(f => ({...f, username: e.target.value}))} className={inputCls} /></Field>
                  <Field label="Password"><input type="password" value={form.password} onChange={e => setForm(f => ({...f, password: e.target.value}))} className={inputCls} /></Field>
                </>
              )}
              <Field label="Full Name"><input value={form.fullName} onChange={e => setForm(f => ({...f, fullName: e.target.value}))} className={inputCls} /></Field>
              <Field label="Email"><input value={form.email} onChange={e => setForm(f => ({...f, email: e.target.value}))} className={inputCls} /></Field>
              <Field label="Mobile"><input value={form.mobile} onChange={e => setForm(f => ({...f, mobile: e.target.value}))} className={inputCls} /></Field>
              <Field label="Role">
                <select value={form.roleId} onChange={e => setForm(f => ({...f, roleId: e.target.value}))} className={inputCls}>
                  <option value="">Select role…</option>
                  {roles.map(r => <option key={r.roleId} value={r.roleId}>{r.roleName}</option>)}
                </select>
              </Field>
            </div>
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

function Field({ label, children }) {
  return (
    <div>
      <label className="block text-xs font-medium text-gray-600 mb-1">{label}</label>
      {children}
    </div>
  )
}

const inputCls = 'w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-300'
