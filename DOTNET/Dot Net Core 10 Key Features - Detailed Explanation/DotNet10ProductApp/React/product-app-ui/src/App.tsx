import { useState, useEffect } from 'react';
import Login from './components/Login';
import Dashboard from './components/Dashboard';
import { versionApi } from './services/api';
import './App.css';

console.log('App component loaded');

function App() {
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [username, setUsername] = useState('');
  const [userRoles, setUserRoles] = useState<string[]>([]);
  const [version, setVersion] = useState('1.0.0');

  useEffect(() => {
    console.log('App useEffect running');
    const token = localStorage.getItem('authToken');
    console.log('Token found:', !!token);
    
    if (token) {
      setIsAuthenticated(true);
      setUsername(localStorage.getItem('username') || 'User');
      setUserRoles(JSON.parse(localStorage.getItem('userRoles') || '[]'));
    } else {
      setIsAuthenticated(false);
    }
    
    loadVersion();
  }, []);

  const loadVersion = async () => {
    try {
      const versionData = await versionApi.getVersion();
      setVersion(versionData.version || '1.0.0');
    } catch (error) {
      console.error('Failed to load version:', error);
      setVersion('1.0.0');
    }
  };

  const handleLogin = (token: string, user: string, roles: string[]) => {
    localStorage.setItem('authToken', token);
    localStorage.setItem('username', user);
    localStorage.setItem('userRoles', JSON.stringify(roles));
    setIsAuthenticated(true);
    setUsername(user);
    setUserRoles(roles);
  };

  const handleLogout = () => {
    localStorage.removeItem('authToken');
    localStorage.removeItem('username');
    localStorage.removeItem('userRoles');
    setIsAuthenticated(false);
    setUsername('');
    setUserRoles([]);
  };

  console.log('App render - isAuthenticated:', isAuthenticated, 'username:', username);

  if (!isAuthenticated) {
    return <Login onLogin={handleLogin} />;
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', minHeight: '100vh' }}>
      <div style={{ flex: 1 }}>
        <Dashboard 
          username={username} 
          userRoles={userRoles} 
          version={version} 
          onLogout={handleLogout} 
        />
      </div>
      <footer style={{
        backgroundColor: '#2c3e50',
        color: 'white',
        textAlign: 'center',
        padding: '15px 10px',
        fontSize: window.innerWidth < 768 ? '11px' : '12px'
      }}>
        <div style={{ maxWidth: '1200px', margin: '0 auto' }}>
          ProductApp v{version} | .NET 10 API with PostgreSQL | © 2024
        </div>
      </footer>
    </div>
  );
}

export default App;

console.log('App module loaded');