import React, { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { FaUser, FaLock, FaSignInAlt, FaSpinner, FaEye, FaEyeSlash, FaCheck } from 'react-icons/fa';
import { useAuth } from '../contexts/AuthContext';
import { useTheme } from '../contexts/ThemeContext';

function Login() {
  const { theme } = useTheme();
  const { login, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const [formData, setFormData] = useState({ username: '', password: '' });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [success, setSuccess] = useState(false);

  if (isAuthenticated) {
    return <Navigate to="/" replace />;
  }

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    setSuccess(false);

    const result = await login(formData.username, formData.password);
    
    if (result.success) {
      setSuccess(true);
      setTimeout(() => navigate('/'), 1000);
    } else {
      setError(result.message);
    }
    
    setLoading(false);
  };

  const demoUsers = [
    { username: 'Sandeep', role: 'Admin', password: 'Admin@123' },
    { username: 'Operation', role: 'Operation', password: 'Operation@123' },
    { username: 'User', role: 'User', password: 'User@123' }
  ];

  return (
    <div style={{
      minHeight: '100vh',
      background: `linear-gradient(135deg, ${theme.primary}20, ${theme.secondary}20)`,
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'center',
      padding: '20px',
      fontFamily: theme.fontFamily
    }}>
      <div style={{
        background: theme.cardBg,
        borderRadius: '24px',
        padding: '40px',
        boxShadow: `0 25px 50px ${theme.primary}20`,
        width: '100%',
        maxWidth: '1000px',
        display: 'grid',
        gridTemplateColumns: '1fr 1fr',
        gap: '40px',
        border: `1px solid ${theme.border}30`
      }}>
        {/* Left Side - Login Form */}
        <div>
          <div style={{ textAlign: 'center', marginBottom: '32px' }}>
            <div style={{
              width: '80px',
              height: '80px',
              background: `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})`,
              borderRadius: '20px',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              margin: '0 auto 16px',
              fontSize: '32px',
              color: 'white',
              fontWeight: '700'
            }}>
              CAM
            </div>
            <h1 style={{ 
              fontSize: '28px', 
              fontWeight: '700', 
              color: theme.text, 
              margin: '0 0 8px 0' 
            }}>
              Welcome Back
            </h1>
            <p style={{ 
              color: theme.textMuted, 
              fontSize: '16px',
              margin: 0 
            }}>
              Sign in to Consumer Asset Management
            </p>
          </div>

          <form onSubmit={handleSubmit}>
            <div style={{ marginBottom: '24px' }}>
              <label style={{ 
                display: 'block', 
                marginBottom: '8px', 
                fontWeight: '600', 
                color: theme.text,
                fontSize: '14px'
              }}>
                Username
              </label>
              <div style={{ position: 'relative' }}>
                <FaUser style={{
                  position: 'absolute',
                  left: '16px',
                  top: '50%',
                  transform: 'translateY(-50%)',
                  color: theme.textMuted,
                  fontSize: '16px'
                }} />
                <input
                  type="text"
                  value={formData.username}
                  onChange={(e) => setFormData({ ...formData, username: e.target.value })}
                  placeholder="Enter your username"
                  required
                  style={{
                    width: '100%',
                    padding: '16px 16px 16px 48px',
                    border: `2px solid ${theme.border}`,
                    borderRadius: '12px',
                    fontSize: '16px',
                    background: theme.surface,
                    color: theme.text,
                    boxSizing: 'border-box',
                    transition: 'all 0.3s ease'
                  }}
                  onFocus={(e) => e.target.style.borderColor = theme.primary}
                  onBlur={(e) => e.target.style.borderColor = theme.border}
                />
              </div>
            </div>

            <div style={{ marginBottom: '24px' }}>
              <label style={{ 
                display: 'block', 
                marginBottom: '8px', 
                fontWeight: '600', 
                color: theme.text,
                fontSize: '14px'
              }}>
                Password
              </label>
              <div style={{ position: 'relative' }}>
                <FaLock style={{
                  position: 'absolute',
                  left: '16px',
                  top: '50%',
                  transform: 'translateY(-50%)',
                  color: theme.textMuted,
                  fontSize: '16px'
                }} />
                <input
                  type={showPassword ? 'text' : 'password'}
                  value={formData.password}
                  onChange={(e) => setFormData({ ...formData, password: e.target.value })}
                  placeholder="Enter your password"
                  required
                  style={{
                    width: '100%',
                    padding: '16px 48px 16px 48px',
                    border: `2px solid ${theme.border}`,
                    borderRadius: '12px',
                    fontSize: '16px',
                    background: theme.surface,
                    color: theme.text,
                    boxSizing: 'border-box',
                    transition: 'all 0.3s ease'
                  }}
                  onFocus={(e) => e.target.style.borderColor = theme.primary}
                  onBlur={(e) => e.target.style.borderColor = theme.border}
                />
                <button
                  type="button"
                  onClick={() => setShowPassword(!showPassword)}
                  style={{
                    position: 'absolute',
                    right: '16px',
                    top: '50%',
                    transform: 'translateY(-50%)',
                    background: 'none',
                    border: 'none',
                    color: theme.textMuted,
                    cursor: 'pointer',
                    fontSize: '16px'
                  }}
                >
                  {showPassword ? <FaEyeSlash /> : <FaEye />}
                </button>
              </div>
            </div>

            {error && (
              <div style={{
                background: `${theme.error}20`,
                color: theme.error,
                padding: '12px 16px',
                borderRadius: '8px',
                marginBottom: '24px',
                fontSize: '14px',
                fontWeight: '500'
              }}>
                {error}
              </div>
            )}

            {success && (
              <div style={{
                background: `${theme.success}20`,
                color: theme.success,
                padding: '12px 16px',
                borderRadius: '8px',
                marginBottom: '24px',
                fontSize: '14px',
                fontWeight: '500',
                display: 'flex',
                alignItems: 'center',
                gap: '8px'
              }}>
                <FaCheck />
                Login successful! Redirecting...
              </div>
            )}

            <button
              type="submit"
              disabled={loading}
              style={{
                width: '100%',
                padding: '16px',
                background: `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})`,
                color: 'white',
                border: 'none',
                borderRadius: '12px',
                fontSize: '16px',
                fontWeight: '600',
                cursor: loading ? 'not-allowed' : 'pointer',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                gap: '8px',
                transition: 'all 0.3s ease',
                opacity: loading ? 0.7 : 1
              }}
            >
              {loading ? (
                <>
                  <FaSpinner style={{ animation: 'spin 1s linear infinite' }} />
                  Signing In...
                </>
              ) : (
                <>
                  <FaSignInAlt />
                  Sign In
                </>
              )}
            </button>

            <div style={{ textAlign: 'center', marginTop: '16px' }}>
              <a
                href="/forgot-password"
                style={{
                  color: theme.primary,
                  textDecoration: 'none',
                  fontSize: '14px',
                  fontWeight: '500'
                }}
                onMouseEnter={(e) => e.target.style.textDecoration = 'underline'}
                onMouseLeave={(e) => e.target.style.textDecoration = 'none'}
              >
                Forgot Password?
              </a>
            </div>
          </form>
        </div>

        {/* Right Side - Demo Credentials */}
        <div style={{
          background: `${theme.primary}10`,
          borderRadius: '16px',
          padding: '32px',
          border: `1px solid ${theme.primary}20`
        }}>
          <h3 style={{
            fontSize: '20px',
            fontWeight: '700',
            color: theme.text,
            margin: '0 0 16px 0',
            textAlign: 'center'
          }}>
            Demo Credentials
          </h3>
          <p style={{
            color: theme.textMuted,
            fontSize: '14px',
            textAlign: 'center',
            marginBottom: '24px'
          }}>
            Use these credentials to test different role permissions
          </p>

          <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
            {demoUsers.map((user, index) => (
              <div
                key={index}
                onClick={() => setFormData({ username: user.username, password: user.password })}
                style={{
                  background: theme.surface,
                  padding: '16px',
                  borderRadius: '12px',
                  border: `1px solid ${theme.border}`,
                  cursor: 'pointer',
                  transition: 'all 0.3s ease'
                }}
                onMouseEnter={(e) => {
                  e.target.style.borderColor = theme.primary;
                  e.target.style.transform = 'translateY(-2px)';
                }}
                onMouseLeave={(e) => {
                  e.target.style.borderColor = theme.border;
                  e.target.style.transform = 'translateY(0)';
                }}
              >
                <div style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                  marginBottom: '8px'
                }}>
                  <span style={{
                    fontWeight: '600',
                    color: theme.text,
                    fontSize: '16px'
                  }}>
                    {user.username}
                  </span>
                  <span style={{
                    background: user.role === 'Admin' ? theme.error : user.role === 'Operation' ? theme.warning : theme.info,
                    color: 'white',
                    padding: '4px 8px',
                    borderRadius: '6px',
                    fontSize: '12px',
                    fontWeight: '600'
                  }}>
                    {user.role}
                  </span>
                </div>
                <div style={{
                  fontSize: '12px',
                  color: theme.textMuted,
                  fontFamily: 'monospace'
                }}>
                  Password: {user.password}
                </div>
                <div style={{
                  fontSize: '11px',
                  color: theme.textMuted,
                  marginTop: '4px'
                }}>
                  {user.role === 'Admin' && 'Full access - Create, Read, Update, Delete'}
                  {user.role === 'Operation' && 'Limited access - Create, Read, Update'}
                  {user.role === 'User' && 'Read-only access - View only'}
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>

      <style>
        {`
          @keyframes spin {
            0% { transform: rotate(0deg); }
            100% { transform: rotate(360deg); }
          }
          
          @media (max-width: 768px) {
            .login-container {
              grid-template-columns: 1fr !important;
              gap: 20px !important;
              padding: 20px !important;
            }
          }
        `}
      </style>
    </div>
  );
}

export default Login;