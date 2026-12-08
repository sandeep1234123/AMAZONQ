import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { authApi } from '../api/client'
import { useAuthStore } from '../store/authStore'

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
    <div style={{ minHeight: '100vh', background: '#0f172a', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
      <div style={{ background: '#1e293b', borderRadius: 12, padding: '2.5rem', width: 380, boxShadow: '0 8px 32px rgba(0,0,0,0.4)' }}>
        <h2 style={{ color: '#f1f5f9', fontSize: 20, fontWeight: 700, marginBottom: '1.5rem' }}>Change Password</h2>
        {success ? (
          <p style={{ color: '#4ade80', textAlign: 'center' }}>Password changed! Redirecting to login…</p>
        ) : (
          <form onSubmit={handleSubmit}>
            {['currentPassword', 'newPassword', 'confirmPassword'].map(field => (
              <div key={field} style={{ marginBottom: '1rem' }}>
                <label style={{ color: '#94a3b8', fontSize: 12, display: 'block', marginBottom: 6 }}>
                  {field === 'currentPassword' ? 'CURRENT PASSWORD' : field === 'newPassword' ? 'NEW PASSWORD' : 'CONFIRM PASSWORD'}
                </label>
                <input type="password" value={form[field]}
                  onChange={e => setForm(f => ({ ...f, [field]: e.target.value }))}
                  style={{ width: '100%', background: '#0f172a', border: '1px solid #334155', borderRadius: 6, padding: '0.6rem 0.8rem', color: '#f1f5f9', fontSize: 14, boxSizing: 'border-box' }} />
              </div>
            ))}
            {error && <p style={{ color: '#f87171', fontSize: 13, marginBottom: '1rem' }}>{error}</p>}
            <button type="submit" disabled={loading}
              style={{ width: '100%', background: '#38bdf8', color: '#0f172a', border: 'none', borderRadius: 6, padding: '0.7rem', fontWeight: 700, fontSize: 14, cursor: loading ? 'not-allowed' : 'pointer', opacity: loading ? 0.7 : 1 }}>
              {loading ? 'Changing…' : 'Change Password'}
            </button>
          </form>
        )}
      </div>
    </div>
  )
}
