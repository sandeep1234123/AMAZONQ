import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { authApi } from '../api/client'
import { useAuthStore } from '../store/authStore'
import { LoaderCircle } from 'lucide-react'

export default function ChangePasswordPage() {
  const [form, setForm]     = useState({ currentPassword: '', newPassword: '', confirmPassword: '' })
  const [error, setError]   = useState('')
  const [success, setSuccess] = useState(false)
  const [loading, setLoading] = useState(false)
  const { logout }          = useAuthStore()
  const navigate            = useNavigate()

  async function handleSubmit(e) {
    e.preventDefault()
    if (form.newPassword !== form.confirmPassword) { setError('Passwords do not match'); return }
    if (form.newPassword.length < 6) { setError('Password must be at least 6 characters'); return }
    setLoading(true); setError('')
    try {
      await authApi.changePassword(form.currentPassword, form.newPassword)
      setSuccess(true)
      setTimeout(() => { logout(); navigate('/login') }, 2000)
    } catch (e) {
      setError(e.response?.data?.message ?? 'Failed to change password')
    } finally { setLoading(false) }
  }

  return (
    <div style={{ minHeight: '100vh', background: 'var(--app-bg)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: 16 }}>
      <div style={{ background: 'var(--app-panel)', border: '1px solid var(--app-border)', borderRadius: 12, padding: '2.5rem', width: 380, maxWidth: '100%', boxShadow: '0 8px 32px rgba(0,0,0,0.16)' }}>
        <h2 style={{ color: 'var(--app-text)', fontSize: 20, fontWeight: 700, marginBottom: '1.5rem' }}>Change Password</h2>
        {success ? (
          <p style={{ color: 'var(--app-accent)', textAlign: 'center' }}>Password changed! Redirecting to login…</p>
        ) : (
          <form onSubmit={handleSubmit}>
            {['currentPassword', 'newPassword', 'confirmPassword'].map(field => (
              <div key={field} style={{ marginBottom: '1rem' }}>
                <label style={{ color: 'var(--app-dim)', fontSize: 12, display: 'block', marginBottom: 6 }}>
                  {field === 'currentPassword' ? 'CURRENT PASSWORD' : field === 'newPassword' ? 'NEW PASSWORD' : 'CONFIRM PASSWORD'}
                </label>
                <input type="password" value={form[field]}
                  onChange={e => setForm(f => ({ ...f, [field]: e.target.value }))}
                  style={{ width: '100%', background: 'var(--app-bg)', border: '1px solid var(--app-border)', borderRadius: 6, padding: '0.6rem 0.8rem', color: 'var(--app-text)', fontSize: 14, boxSizing: 'border-box' }} />
              </div>
            ))}
            {error && <p style={{ color: 'var(--app-danger-text)', fontSize: 13, marginBottom: '1rem' }}>{error}</p>}
            <button type="submit" disabled={loading}
              style={{ width: '100%', background: 'var(--app-accent)', color: '#fff', border: 'none', borderRadius: 6, padding: '0.7rem', fontWeight: 700, fontSize: 14, cursor: loading ? 'not-allowed' : 'pointer', opacity: loading ? 0.7 : 1, display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 8 }}>
              {loading ? <><LoaderCircle size={16} className="animate-spin" /> Changing…</> : 'Change Password'}
            </button>
          </form>
        )}
      </div>
    </div>
  )
}
