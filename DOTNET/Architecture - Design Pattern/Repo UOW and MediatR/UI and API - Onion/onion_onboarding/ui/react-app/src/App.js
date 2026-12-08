import React, { useState } from 'react';
import { BrowserRouter as Router, Routes, Route, Link, useLocation } from 'react-router-dom';
import axios from 'axios';
import { FaBars, FaTimes, FaHome, FaUsers, FaBolt, FaClipboardList, FaChartLine, FaCog, FaBell, FaSpinner, FaCheck, FaTimes as FaClose, FaHeart, FaGithub, FaLinkedin, FaTwitter } from 'react-icons/fa';
import { ThemeProvider, useTheme } from './contexts/ThemeContext';
import { NotificationProvider, useNotifications } from './contexts/NotificationContext';
import { AuthProvider, useAuth } from './contexts/AuthContext';
import { getApiUrl, API_CONFIG } from './config/api';
import Login from './pages/Login';
import ForgotPassword from './pages/ForgotPassword';
import Dashboard from './pages/Dashboard';
import CreateConsumer from './pages/CreateConsumer';
import CreateMeter from './pages/CreateMeter';
import InstallMeter from './pages/InstallMeter';
import AuditLogs from './pages/AuditLogs';
import ConsumersList from './pages/ConsumersList';
import MetersList from './pages/MetersList';
import InstallationsList from './pages/InstallationsList';
import UsersList from './pages/UsersList';


function Navigation({ menuOpen, setMenuOpen }) {
  const location = useLocation();
  const { theme, themes, currentTheme, updateTheme } = useTheme();
  const { notifications, unreadCount, markAsRead } = useNotifications();
  const { user, logout } = useAuth();
  const [showNotifications, setShowNotifications] = useState(false);
  const [showSettings, setShowSettings] = useState(false);
  const [showSaveConfirm, setShowSaveConfirm] = useState(false);
  const [settings, setSettings] = useState({ theme: currentTheme, notifications: true, autoRefresh: true });



  const saveSettings = async () => {
    try {
      await axios.post(getApiUrl(API_CONFIG.ENDPOINTS.SETTINGS), settings);
      setShowSaveConfirm(true);
      setTimeout(() => setShowSaveConfirm(false), 2000);
    } catch (error) {
      // Fallback to local storage
      localStorage.setItem('cam-settings', JSON.stringify(settings));
      setShowSaveConfirm(true);
      setTimeout(() => setShowSaveConfirm(false), 2000);
    }
    setShowSettings(false);
  };
  
  const navItems = [
    { path: '/', icon: FaHome, label: 'Dashboard', color: '#667eea' },
    { path: '/consumers-list', icon: FaUsers, label: 'Manage Consumers', color: '#10b981' },
    { path: '/meters-list', icon: FaBolt, label: 'Manage Meters', color: '#f59e0b' },
    { path: '/installations-list', icon: FaClipboardList, label: 'Manage Installations', color: '#ef4444' },
    ...(user?.roles?.includes('Admin') ? [{ path: '/users-list', icon: FaUsers, label: 'Manage Users', color: '#8b5cf6' }] : []),
    { path: '/audit-logs', icon: FaChartLine, label: 'Audit Logs', color: '#6366f1' }
  ];

  const navStyle = {
    background: `${theme.background}f8`,
    backdropFilter: 'blur(20px)',
    borderBottom: `1px solid ${theme.border}`,
    padding: '8px 0',
    position: 'fixed',
    top: 0,
    left: 0,
    right: 0,
    zIndex: 1000,
    boxShadow: `0 4px 20px ${theme.primary}15`
  };

  const logoStyle = {
    display: 'flex',
    alignItems: 'center',
    gap: '10px',
    color: theme.text,
    textDecoration: 'none',
    fontFamily: theme.fontFamily,
    fontWeight: '700'
  };

  const linkStyle = (isActive) => ({
    color: isActive ? theme.background : theme.textSecondary,
    textDecoration: 'none',
    padding: '8px 16px',
    borderRadius: '20px',
    display: 'flex',
    alignItems: 'center',
    gap: '6px',
    transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
    fontWeight: isActive ? '600' : '500',
    fontSize: '12px',
    fontFamily: theme.fontFamily,
    background: isActive ? `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})` : 'transparent',
    border: 'none',
    boxShadow: isActive ? `0 2px 12px ${theme.primary}40` : 'none',
    whiteSpace: 'nowrap'
  });

  const containerStyle = {
    maxWidth: '1400px',
    margin: '0 auto',
    padding: '0 20px',
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center'
  };

  const menuStyle = {
    display: 'flex',
    gap: '2px',
    alignItems: 'center',
    background: `${theme.surface}90`,
    padding: '4px',
    borderRadius: '25px',
    border: `1px solid ${theme.border}`,
    backdropFilter: 'blur(10px)'
  };

  const mobileMenuStyle = {
    display: 'none'
  };

  return (
    <>
      <nav style={navStyle}>
        <div style={containerStyle}>
          <Link to="/" style={logoStyle}>
            <div style={{
              width: '40px',
              height: '40px',
              background: `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})`,
              borderRadius: '12px',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              color: 'white',
              fontSize: '14px',
              fontWeight: '700',
              boxShadow: `0 8px 25px ${theme.primary}30`
            }}>
              CAM
            </div>
            <div style={{ display: 'none' }} className="logo-text">
              <h2 style={{ margin: 0, fontSize: '16px', fontWeight: '700', color: theme.text, fontFamily: theme.fontFamily }}>Consumer Asset Management</h2>
            </div>
          </Link>
          
          <div style={menuStyle} className={`desktop-menu desktop-menu-${theme.primary.replace('#', '')}`}>
            {navItems.map(({ path, icon: Icon, label }) => {
              const isActive = location.pathname === path;
              return (
                <Link key={path} to={path} style={linkStyle(isActive)}>
                  <Icon style={{ fontSize: '12px' }} />
                  <span className="nav-label" style={{ fontSize: '12px' }}>{label}</span>
                </Link>
              );
            })}
          </div>
          
          <div style={{ display: 'flex', gap: '8px', alignItems: 'center' }}>
            <div style={{
              background: `${theme.surface}90`,
              backdropFilter: 'blur(10px)',
              padding: '8px 16px',
              borderRadius: '20px',
              border: `1px solid ${theme.border}40`,
              display: 'flex',
              alignItems: 'center',
              gap: '8px',
              boxShadow: `0 2px 8px ${theme.primary}15`,
              transition: 'all 0.3s ease'
            }}>
              <div style={{
                width: '28px',
                height: '28px',
                borderRadius: '50%',
                background: `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})`,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                color: 'white',
                fontSize: '11px',
                fontWeight: '700',
                boxShadow: `0 2px 8px ${theme.primary}30`
              }}>
                {(user?.fullName || user?.username)?.charAt(0)?.toUpperCase()}
              </div>
              <div className="user-info" style={{
                display: 'flex',
                flexDirection: 'column',
                alignItems: 'flex-start'
              }}>
                <span style={{
                  fontSize: '12px',
                  color: theme.text,
                  fontWeight: '600',
                  fontFamily: theme.fontFamily,
                  lineHeight: '1.2'
                }}>
                  {user?.fullName || user?.username}
                </span>
                <span style={{
                  fontSize: '9px',
                  color: theme.textMuted,
                  fontWeight: '500',
                  fontFamily: theme.fontFamily,
                  textTransform: 'uppercase',
                  letterSpacing: '0.5px'
                }}>
                  {Array.isArray(user?.roles) ? user.roles[0] : user?.roles}
                </span>
              </div>
            </div>
            <div style={{ position: 'relative' }}>
              <button 
                onClick={() => setShowNotifications(!showNotifications)}
                style={{
                  background: theme.surface,
                  border: `1px solid ${theme.border}`,
                  color: theme.textSecondary,
                  fontSize: '16px',
                  cursor: 'pointer',
                  padding: '10px',
                  borderRadius: '12px',
                  transition: 'all 0.3s ease',
                  position: 'relative',
                  fontFamily: theme.fontFamily
                }}
              >
                <FaBell />
                {unreadCount > 0 && (
                  <span style={{
                    position: 'absolute',
                    top: '-2px',
                    right: '-2px',
                    background: theme.error,
                    color: 'white',
                    borderRadius: '50%',
                    width: '16px',
                    height: '16px',
                    fontSize: '9px',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    fontWeight: '600'
                  }}>
                    {unreadCount}
                  </span>
                )}
              </button>
            </div>
            
            <button 
              onClick={() => setShowSettings(!showSettings)}
              style={{
                background: theme.surface,
                border: `1px solid ${theme.border}`,
                color: theme.textSecondary,
                fontSize: '16px',
                cursor: 'pointer',
                padding: '10px',
                borderRadius: '12px',
                transition: 'all 0.3s ease',
                fontFamily: theme.fontFamily
              }}
            >
              <FaCog />
            </button>
            
            <button 
              onClick={logout}
              style={{
                background: theme.error,
                border: 'none',
                color: 'white',
                fontSize: '14px',
                cursor: 'pointer',
                padding: '10px 16px',
                borderRadius: '12px',
                transition: 'all 0.3s ease',
                fontFamily: theme.fontFamily,
                fontWeight: '600'
              }}
            >
              Logout
            </button>
          </div>
        </div>
      </nav>

      {/* Notifications Modal */}
      {showNotifications && (
        <div style={{
          position: 'fixed',
          top: '80px',
          right: '24px',
          background: theme.cardBg,
          borderRadius: '16px',
          padding: '20px',
          boxShadow: `0 25px 50px ${theme.primary}${theme.opacity.heavy}`,
          width: '350px',
          maxHeight: '500px',
          overflow: 'auto',
          zIndex: 1000,
          border: `2px solid ${theme.border}`
        }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '16px' }}>
            <h3 style={{ margin: 0, color: theme.text, fontSize: '18px', fontWeight: '700', fontFamily: 'inherit' }}>Notifications</h3>
            <button onClick={() => setShowNotifications(false)} style={{ background: 'none', border: 'none', fontSize: '18px', cursor: 'pointer', color: theme.textMuted, fontFamily: 'inherit' }}>
              <FaClose />
            </button>
          </div>
          
          {notifications.length === 0 ? (
            <div style={{ textAlign: 'center', padding: '20px', color: '#718096' }}>
              <FaBell style={{ fontSize: '32px', marginBottom: '8px', opacity: 0.5 }} />
              <p style={{ color: theme.textMuted, fontFamily: 'inherit' }}>No notifications</p>
            </div>
          ) : (
            <div>
              {notifications.map(notification => (
                <div key={notification.id} style={{
                  padding: '12px',
                  borderRadius: '8px',
                  marginBottom: '8px',
                  background: notification.read ? theme.surface : `${theme.primary}${theme.opacity.light}`,
                  border: notification.read ? `1px solid ${theme.borderLight}` : `1px solid ${theme.primary}${theme.opacity.medium}`,
                  cursor: 'pointer'
                }} onClick={() => markAsRead(notification.id)}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
                    <div style={{ flex: 1 }}>
                      <h4 style={{ margin: '0 0 4px 0', fontSize: '14px', fontWeight: '600', color: '#2d3748' }}>
                        {notification.title}
                      </h4>
                      <p style={{ margin: '0 0 4px 0', fontSize: '12px', color: '#718096' }}>
                        {notification.message}
                      </p>
                      <span style={{ fontSize: '10px', color: '#a0aec0' }}>
                        {new Date(notification.time).toLocaleString()}
                      </span>
                    </div>
                    {!notification.read && (
                      <div style={{
                        width: '8px',
                        height: '8px',
                        borderRadius: '50%',
                        background: '#10b981',
                        marginLeft: '8px',
                        marginTop: '4px'
                      }} />
                    )}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {/* Settings Modal */}
      {showSettings && (
        <div style={{
          position: 'fixed',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          background: 'rgba(0, 0, 0, 0.6)',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          zIndex: 1000,
          backdropFilter: 'blur(8px)'
        }}>
          <div style={{
            background: theme.cardBg,
            borderRadius: '20px',
            padding: '32px',
            boxShadow: `0 25px 50px ${theme.primary}${theme.opacity.heavy}`,
            maxWidth: '500px',
            width: '90%'
          }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '24px' }}>
              <h2 style={{ margin: 0, color: theme.text, fontSize: '24px', fontWeight: '700', fontFamily: 'inherit' }}>Settings</h2>
              <button onClick={() => setShowSettings(false)} style={{ background: 'none', border: 'none', fontSize: '20px', cursor: 'pointer', color: theme.textMuted, fontFamily: 'inherit' }}>
                <FaClose />
              </button>
            </div>
            
            <div style={{ display: 'grid', gap: '20px' }}>
              <div>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: theme.text, fontFamily: 'inherit' }}>Theme</label>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: '12px' }}>
                  {Object.entries(themes).map(([themeName, themeColors]) => (
                    <div
                      key={themeName}
                      onClick={() => {
                        setSettings({...settings, theme: themeName});
                        updateTheme(themeName);
                      }}
                      style={{
                        padding: '12px',
                        borderRadius: '12px',
                        border: settings.theme === themeName ? `3px solid ${themeColors.primary}` : `2px solid ${theme.border}`,
                        cursor: 'pointer',
                        transition: 'all 0.3s ease',
                        background: settings.theme === themeName ? `${themeColors.primary}${theme.opacity.light}` : theme.surface
                      }}
                    >
                      <div style={{ display: 'flex', alignItems: 'center', gap: '8px', marginBottom: '8px' }}>
                        <div style={{
                          width: '20px',
                          height: '20px',
                          borderRadius: '50%',
                          background: `linear-gradient(135deg, ${themeColors.primary} 0%, ${themeColors.secondary} 100%)`
                        }} />
                        <span style={{ fontWeight: '600', color: theme.text, textTransform: 'capitalize', fontFamily: 'inherit' }}>{themeColors.name}</span>
                      </div>
                      <div style={{ display: 'flex', gap: '4px' }}>
                        <div style={{ width: '12px', height: '12px', borderRadius: '2px', background: themeColors.background }} />
                        <div style={{ width: '12px', height: '12px', borderRadius: '2px', background: themeColors.surface }} />
                        <div style={{ width: '12px', height: '12px', borderRadius: '2px', background: themeColors.primary }} />
                      </div>
                    </div>
                  ))}
                </div>
              </div>
              
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <label style={{ fontWeight: '600', color: theme.text, fontFamily: 'inherit' }}>Enable Notifications</label>
                <input 
                  type="checkbox" 
                  checked={settings.notifications} 
                  onChange={(e) => setSettings({...settings, notifications: e.target.checked})}
                  style={{ transform: 'scale(1.5)' }}
                />
              </div>
              
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <label style={{ fontWeight: '600', color: theme.text, fontFamily: 'inherit' }}>Auto Refresh Data</label>
                <input 
                  type="checkbox" 
                  checked={settings.autoRefresh} 
                  onChange={(e) => setSettings({...settings, autoRefresh: e.target.checked})}
                  style={{ transform: 'scale(1.5)' }}
                />
              </div>
            </div>
            
            <div style={{ display: 'flex', gap: '12px', justifyContent: 'flex-end', marginTop: '24px' }}>
              <button
                onClick={() => setShowSettings(false)}
                style={{
                  padding: '12px 24px',
                  border: `2px solid ${theme.border}`,
                  borderRadius: '12px',
                  background: theme.background,
                  color: theme.textMuted,
                  fontWeight: '600',
                  fontFamily: 'inherit',
                  cursor: 'pointer'
                }}
              >
                Cancel
              </button>
              <button
                onClick={saveSettings}
                style={{
                  padding: '12px 24px',
                  border: 'none',
                  borderRadius: '12px',
                  background: `linear-gradient(135deg, ${theme.primary} 0%, ${theme.secondary} 100%)`,
                  color: 'white',
                  fontWeight: '600',
                  fontFamily: 'inherit',
                  cursor: 'pointer'
                }}
              >
                Save Settings
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Save Confirmation Popup */}
      {showSaveConfirm && (
        <div style={{
          position: 'fixed',
          top: '20px',
          right: '20px',
          background: `linear-gradient(135deg, ${theme.success} 0%, ${theme.primary} 100%)`,
          color: 'white',
          padding: '16px 24px',
          borderRadius: '12px',
          boxShadow: `0 8px 25px ${theme.success}${theme.opacity.medium}`,
          zIndex: 1001,
          display: 'flex',
          alignItems: 'center',
          gap: '8px',
          fontWeight: '600',
          fontSize: '14px',
          animation: 'slideInRight 0.3s ease-out'
        }}>
          <FaCheck style={{ fontSize: '16px' }} />
          Settings saved successfully!
        </div>
      )}

      <style>
        {`
          @keyframes slideInRight {
            0% {
              transform: translateX(100%);
              opacity: 0;
            }
            100% {
              transform: translateX(0);
              opacity: 1;
            }
          }
        `}
      </style>
    </>
  );
}

function Footer() {
  const { theme } = useTheme();
  
  return (
    <footer style={{
      background: `${theme.surface}f8`,
      backdropFilter: 'blur(20px)',
      borderTop: `1px solid ${theme.border}`,
      position: 'fixed',
      bottom: 0,
      left: 0,
      right: 0,
      padding: '16px 0',
      zIndex: 999
    }}>
      <div style={{
        maxWidth: '1400px',
        margin: '0 auto',
        padding: '0 24px'
      }}>
        <div style={{
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          flexWrap: 'wrap',
          gap: '20px'
        }}>
          {/* Company Info */}
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <div style={{
              width: '24px',
              height: '24px',
              background: `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})`,
              borderRadius: '6px',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              color: 'white',
              fontSize: '10px',
              fontWeight: '700'
            }}>
              CAM
            </div>
            <span style={{
              fontSize: '12px',
              fontWeight: '600',
              color: theme.text,
              fontFamily: theme.fontFamily
            }}>Consumer Asset Management</span>
          </div>
          <div style={{
            display: 'flex',
            alignItems: 'center',
            gap: '4px',
            fontSize: '10px',
            color: theme.textMuted,
            fontFamily: theme.fontFamily
          }}>
            Made with <FaHeart style={{ color: theme.error, fontSize: '8px' }} /> using React & .NET
          </div>
        </div>
      </div>
    </footer>
  );
}

function AppContent() {
  const [menuOpen, setMenuOpen] = useState(false);
  const { theme } = useTheme();
  const { isAuthenticated, loading } = useAuth();

  if (loading) {
    return (
      <div style={{ 
        minHeight: '100vh', 
        display: 'flex', 
        alignItems: 'center', 
        justifyContent: 'center',
        background: theme.background 
      }}>
        <FaSpinner style={{ fontSize: '32px', animation: 'spin 1s linear infinite', color: theme.primary }} />
      </div>
    );
  }

  if (!isAuthenticated) {
    return (
      <Router>
        <Routes>
          <Route path="/forgot-password" element={<ForgotPassword />} />
          <Route path="*" element={<Login />} />
        </Routes>
      </Router>
    );
  }

  return (
    <Router>
      <div style={{ minHeight: '100vh', width: '1400px', margin: '0 auto', background: theme.background, fontFamily: theme.fontFamily }}>
        <Navigation menuOpen={menuOpen} setMenuOpen={setMenuOpen} />
        
        <div style={{ padding: '20px', width: 'calc(100% - 40px)', minHeight: 'calc(100vh - 140px)', marginTop: '70px', marginBottom: '70px' }}>
          <Routes>
            <Route path="/" element={<Dashboard />} />
            <Route path="/create-consumer" element={<CreateConsumer />} />
            <Route path="/consumers-list" element={<ConsumersList />} />
            <Route path="/create-meter" element={<CreateMeter />} />
            <Route path="/meters-list" element={<MetersList />} />
            <Route path="/install-meter" element={<InstallMeter />} />
            <Route path="/installations-list" element={<InstallationsList />} />
            <Route path="/users-list" element={<UsersList />} />
            <Route path="/audit-logs" element={<AuditLogs />} />
          </Routes>
        </div>
        
        <Footer />
        
        <style>{`
          .desktop-menu-${theme.primary.replace('#', '')} a:hover {
            transform: translateY(-2px) scale(1.05);
            box-shadow: 0 8px 25px ${theme.primary}50 !important;
          }
          
          .desktop-menu-${theme.primary.replace('#', '')} a:not([style*="linear-gradient"]):hover {
            background: ${theme.surface} !important;
            color: ${theme.text} !important;
          }
          
          nav button:hover {
            background: ${theme.primary}20 !important;
            color: ${theme.primary} !important;
            transform: translateY(-1px);
          }
          
          @media (min-width: 1200px) {
            .logo-text { display: block !important; }
          }
          
          @media (max-width: 1200px) {
            .nav-label { display: none; }
            .desktop-menu { gap: 1px !important; }
            .desktop-menu a { padding: 8px !important; }
          }
          
          @media (max-width: 768px) {
            nav .desktop-menu { display: none !important; }
            footer { display: none !important; }
            .user-info { display: none !important; }
          }
          
          @media (max-width: 1024px) {
            .user-info span:first-child { font-size: 11px !important; }
            .user-info span:last-child { font-size: 8px !important; }
          }
          
          @media (max-width: 480px) {
            .logo-text { display: none !important; }
          }
          
          footer a:hover {
            color: ${theme.primary} !important;
          }
          
          footer .social-link:hover {
            background: ${theme.primary}20 !important;
            color: ${theme.primary} !important;
            transform: translateY(-2px);
          }
        `}</style>
      </div>
    </Router>
  );
}

function App() {
  return (
    <ThemeProvider>
      <AuthProvider>
        <NotificationProvider>
          <AppContent />
        </NotificationProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}

export default App;
