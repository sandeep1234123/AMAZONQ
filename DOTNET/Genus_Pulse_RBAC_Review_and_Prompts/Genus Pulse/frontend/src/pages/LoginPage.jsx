import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuthStore } from '../store/authStore'

export default function LoginPage() {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const { login } = useAuthStore()
  const navigate = useNavigate()

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    setLoading(true)
    try {
      await login(username, password)
      navigate('/')
    } catch (err) {
      setError(err.message || 'Invalid credentials')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div style={{ minHeight: '100vh', background: '#0f172a', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
      <div style={{ background: '#1e293b', borderRadius: 12, padding: '2.5rem', width: 360, boxShadow: '0 8px 32px rgba(0,0,0,0.4)' }}>
        <div style={{ textAlign: 'center', marginBottom: '2rem' }}>
          <div style={{ fontSize: 28, fontWeight: 700, color: '#38bdf8', letterSpacing: 1 }}>Genus Pulse</div>
          <div style={{ color: '#94a3b8', fontSize: 13, marginTop: 4 }}>MDMS Monitoring Console</div>
        </div>
        <form onSubmit={handleSubmit}>
          <div style={{ marginBottom: '1rem' }}>
            <label style={{ color: '#94a3b8', fontSize: 12, display: 'block', marginBottom: 6 }}>USERNAME</label>
            <input
              value={username} onChange={e => setUsername(e.target.value)}
              style={{ width: '100%', background: '#0f172a', border: '1px solid #334155', borderRadius: 6, padding: '0.6rem 0.8rem', color: '#f1f5f9', fontSize: 14, boxSizing: 'border-box' }}
              placeholder="Enter username" autoFocus
            />
          </div>
          <div style={{ marginBottom: '1.5rem' }}>
            <label style={{ color: '#94a3b8', fontSize: 12, display: 'block', marginBottom: 6 }}>PASSWORD</label>
            <input
              type="password" value={password} onChange={e => setPassword(e.target.value)}
              style={{ width: '100%', background: '#0f172a', border: '1px solid #334155', borderRadius: 6, padding: '0.6rem 0.8rem', color: '#f1f5f9', fontSize: 14, boxSizing: 'border-box' }}
              placeholder="Enter password"
            />
          </div>
          {error && <div style={{ color: '#f87171', fontSize: 13, marginBottom: '1rem', textAlign: 'center' }}>{error}</div>}
          <button
            type="submit" disabled={loading}
            style={{ width: '100%', background: '#38bdf8', color: '#0f172a', border: 'none', borderRadius: 6, padding: '0.7rem', fontWeight: 700, fontSize: 14, cursor: loading ? 'not-allowed' : 'pointer', opacity: loading ? 0.7 : 1 }}
          >
            {loading ? 'Signing in...' : 'Sign In'}
          </button>
        </form>
      </div>
    </div>
  )
}
