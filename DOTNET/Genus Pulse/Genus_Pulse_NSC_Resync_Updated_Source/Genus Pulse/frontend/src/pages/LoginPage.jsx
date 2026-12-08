import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuthStore } from '../store/authStore'
import { databaseProfilesApi } from '../api/client'
import { Eye, EyeOff, Zap, Lock, User } from 'lucide-react'

export default function LoginPage() {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [profiles, setProfiles] = useState([])
  const [profileId, setProfileId] = useState('')
  const [profilesLoading, setProfilesLoading] = useState(true)
  const [initializationState, setInitializationState] = useState('idle')
  const [showPwd, setShowPwd]   = useState(false)
  const [error, setError]       = useState('')
  const [loading, setLoading]   = useState(false)
  const { login } = useAuthStore()
  const navigate  = useNavigate()
  const hasConfiguredProfile = profiles.some(profile => profile.isConfigured)

  useEffect(() => {
    let active = true
    databaseProfilesApi.getOptions()
      .then(({ profiles: availableProfiles, defaultProfileId }) => {
        if (!active) return
        setProfiles(availableProfiles ?? [])
        setProfileId(defaultProfileId ?? '')
      })
      .catch(() => {
        if (active) setError('Unable to load project environments.')
      })
      .finally(() => {
        if (active) setProfilesLoading(false)
      })
    return () => { active = false }
  }, [])

  useEffect(() => {
    const selectedProfile = profiles.find(profile => profile.id === profileId)
    if (!selectedProfile?.isConfigured) {
      setInitializationState('idle')
      return
    }

    let active = true
    setInitializationState('initializing')
    databaseProfilesApi.initialize(profileId)
      .then(() => {
        if (active) setInitializationState('ready')
      })
      .catch(() => {
        if (active) {
          setInitializationState('error')
          setError('Unable to initialize the selected project database. Check API database access and BootstrapAdmin:Password configuration.')
        }
      })

    return () => { active = false }
  }, [profileId, profiles])

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    if (initializationState !== 'ready') {
      setError('Wait for the selected project database to finish initializing.')
      return
    }
    setLoading(true)
    try {
      const selectedProfile = profiles.find(profile => profile.id === profileId)
      if (!selectedProfile) {
        setError('Select a configured project environment.')
        return
      }
      await login(username, password, selectedProfile)
      const { mustChangePassword } = useAuthStore.getState()
      navigate(mustChangePassword ? '/change-password' : '/')
    } catch {
      setError('Unable to sign in to the selected project environment.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="login-page min-h-screen bg-gradient-to-br from-slate-950 via-slate-900 to-emerald-950 flex items-center justify-center p-4 relative overflow-hidden">

      {/* Animated background blobs */}
      <div className="absolute top-1/4 left-1/4 w-96 h-96 bg-emerald-500/10 rounded-full blur-3xl animate-pulse" />
      <div className="absolute bottom-1/4 right-1/4 w-80 h-80 bg-teal-500/10 rounded-full blur-3xl animate-pulse" style={{ animationDelay: '1s' }} />
      <div className="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 w-64 h-64 bg-blue-500/5 rounded-full blur-3xl" />

      {/* Card */}
      <div className="relative w-full max-w-sm animate-scale-in">
        <div className="login-card bg-white/5 backdrop-blur-2xl border border-white/10 rounded-3xl p-8 shadow-2xl">

          {/* Logo */}
          <div className="text-center mb-8">
            <div className="login-logo w-16 h-16 bg-gradient-to-br from-emerald-400 to-teal-500 rounded-2xl flex items-center justify-center mx-auto mb-4 shadow-lg shadow-emerald-500/30">
              <Zap size={28} className="text-white" />
            </div>
            <h1 className="login-title text-2xl font-bold text-white tracking-tight">Genus Pulse</h1>
            <p className="login-subtitle text-white/40 text-sm mt-1">MDMS Monitoring Console</p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label htmlFor="database-profile" className="login-label block text-xs font-semibold text-white/50 uppercase tracking-widest mb-2">
                Project / Environment
              </label>
              <select
                id="database-profile"
                value={profileId}
                onChange={e => {
                  setProfileId(e.target.value)
                  setError('')
                }}
                disabled={profilesLoading || profiles.length === 0}
                className="login-input w-full bg-slate-900 border border-white/10 rounded-xl px-4 py-3 text-white text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/50 focus:border-emerald-500/50 transition-all disabled:opacity-50"
              >
                <option value="">
                  {profilesLoading ? 'Loading environments…' : 'Select project and environment'}
                </option>
                {profiles.map(profile => (
                  <option key={profile.id} value={profile.id} disabled={!profile.isConfigured}>
                    {profile.projectName} — {profile.targetEnvironment}
                    {!profile.isConfigured ? ' (Not configured)' : ''}
                  </option>
                ))}
              </select>
              {initializationState === 'initializing' && (
                <p className="mt-2 text-xs text-emerald-300" role="status">
                  Initializing the selected project database…
                </p>
              )}
              {initializationState === 'ready' && (
                <p className="mt-2 text-xs text-emerald-300" role="status">
                  Project database is ready.
                </p>
              )}
              {!profilesLoading && profiles.length === 0 && (
                <p className="mt-2 text-xs text-amber-300">
                  No project profiles are defined in the API configuration.
                </p>
              )}
              {!profilesLoading && profiles.length > 0 && !hasConfiguredProfile && (
                <p className="mt-2 text-xs text-amber-300">
                  No project environments are available. Configure a Default database connection for a profile in the API secret store.
                </p>
              )}
            </div>

            {/* Username */}
            <div>
              <label className="login-label block text-xs font-semibold text-white/50 uppercase tracking-widest mb-2">Username</label>
              <div className="relative">
                <User size={15} className="login-input-icon absolute left-3.5 top-1/2 -translate-y-1/2 text-white/30" />
                <input
                  value={username}
                  onChange={e => setUsername(e.target.value)}
                  placeholder="Enter username"
                  autoFocus
                  className="login-input w-full bg-white/5 border border-white/10 rounded-xl pl-10 pr-4 py-3 text-white text-sm placeholder-white/20 focus:outline-none focus:ring-2 focus:ring-emerald-500/50 focus:border-emerald-500/50 transition-all"
                />
              </div>
            </div>

            {/* Password */}
            <div>
              <label className="login-label block text-xs font-semibold text-white/50 uppercase tracking-widest mb-2">Password</label>
              <div className="relative">
                <Lock size={15} className="login-input-icon absolute left-3.5 top-1/2 -translate-y-1/2 text-white/30" />
                <input
                  type={showPwd ? 'text' : 'password'}
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  placeholder="Enter password"
                  className="login-input w-full bg-white/5 border border-white/10 rounded-xl pl-10 pr-10 py-3 text-white text-sm placeholder-white/20 focus:outline-none focus:ring-2 focus:ring-emerald-500/50 focus:border-emerald-500/50 transition-all"
                />
                <button type="button" onClick={() => setShowPwd(v => !v)}
                  className="login-password-toggle absolute right-3.5 top-1/2 -translate-y-1/2 text-white/30 hover:text-white/60 transition-colors">
                  {showPwd ? <EyeOff size={15} /> : <Eye size={15} />}
                </button>
              </div>
            </div>

            {/* Error */}
            {error && (
              <div className="bg-red-500/10 border border-red-500/20 rounded-xl px-4 py-2.5 text-red-400 text-sm text-center animate-fade-in">
                {error}
              </div>
            )}

            {/* Submit */}
            <button
              type="submit"
              disabled={loading || profilesLoading || !profileId || !username || !password}
              className="login-submit w-full bg-gradient-to-r from-emerald-500 to-teal-500 hover:from-emerald-400 hover:to-teal-400 text-white font-semibold py-3 rounded-xl transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed shadow-lg shadow-emerald-500/20 hover:shadow-emerald-500/30 hover:-translate-y-0.5 active:translate-y-0 mt-2">
              {loading ? (
                <span className="flex items-center justify-center gap-2">
                  <svg className="animate-spin w-4 h-4" viewBox="0 0 24 24" fill="none">
                    <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                    <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
                  </svg>
                  Signing in…
                </span>
              ) : 'Sign In'}
            </button>
          </form>

          <p className="login-footer text-center text-white/20 text-xs mt-6">
            Genus Pulse v2.0 · Secure Access
          </p>
        </div>
      </div>
    </div>
  )
}
