import React, { useState } from 'react';
import ProductList from './ProductList';
import UserManagement from './UserManagement';
import RoleManagement from './RoleManagement';

interface DashboardProps {
  username: string;
  userRoles: string[];
  version: string;
  onLogout: () => void;
}

type ActiveView = 'products' | 'users' | 'roles';

const Dashboard: React.FC<DashboardProps> = ({ username, userRoles, version, onLogout }) => {
  const [activeView, setActiveView] = useState<ActiveView>('products');
  
  const isAdmin = userRoles.some(role => 
    role === 'Admin' || 
    role.toLowerCase().includes('admin') || 
    role.toLowerCase().includes('administrator')
  );

  const menuItems = [
    { id: 'products' as ActiveView, label: '📦 Products', icon: '📦' },
    ...(isAdmin ? [
      { id: 'users' as ActiveView, label: '👥 Users', icon: '👥' },
      { id: 'roles' as ActiveView, label: '🔐 Roles', icon: '🔐' }
    ] : [])
  ];

  const renderContent = () => {
    switch (activeView) {
      case 'products':
        return <ProductList isAdmin={isAdmin} />;
      case 'users':
        return isAdmin ? <UserManagement /> : <div>Access Denied</div>;
      case 'roles':
        return isAdmin ? <RoleManagement /> : <div>Access Denied</div>;
      default:
        return <ProductList isAdmin={isAdmin} />;
    }
  };

  return (
    <div style={{ display: 'flex', minHeight: '100vh', flexDirection: window.innerWidth < 768 ? 'column' : 'row' }}>
      {/* Left Sidebar */}
      <div style={{
        width: window.innerWidth < 768 ? '100%' : '250px',
        minWidth: window.innerWidth < 768 ? 'auto' : '250px',
        backgroundColor: '#2c3e50',
        color: 'white',
        padding: '20px 0',
        position: window.innerWidth < 768 ? 'static' : 'relative'
      }}>
        <div style={{ padding: '0 20px', marginBottom: '30px' }}>
          <h2 style={{ margin: '0 0 5px 0', fontSize: '1.5rem' }}>🛍️ ProductApp</h2>
          <p style={{ margin: '0', opacity: '0.7', fontSize: '0.9rem' }}>v{version}</p>
        </div>

        <nav>
          {menuItems.map(item => (
            <button
              key={item.id}
              onClick={() => setActiveView(item.id)}
              style={{
                width: '100%',
                padding: '15px 20px',
                backgroundColor: activeView === item.id ? '#34495e' : 'transparent',
                color: 'white',
                border: 'none',
                textAlign: 'left',
                cursor: 'pointer',
                fontSize: '16px',
                borderLeft: activeView === item.id ? '4px solid #3498db' : '4px solid transparent'
              }}
            >
              {item.label}
            </button>
          ))}
        </nav>

        <div style={{ 
          position: window.innerWidth < 768 ? 'static' : 'absolute', 
          bottom: window.innerWidth < 768 ? 'auto' : '70px', 
          left: '20px', 
          right: '20px',
          marginTop: window.innerWidth < 768 ? '20px' : '0'
        }}>
          <div style={{ padding: '15px', backgroundColor: '#34495e', borderRadius: '8px', marginBottom: '15px' }}>
            <div style={{ fontSize: '14px', opacity: '0.8' }}>Logged in as:</div>
            <div style={{ fontWeight: 'bold' }}>{username}</div>
            <div style={{ fontSize: '12px', opacity: '0.6' }}>
              Role: {userRoles.join(', ')}
            </div>
          </div>
          <button
            onClick={onLogout}
            style={{
              width: '100%',
              padding: '10px',
              backgroundColor: '#e74c3c',
              color: 'white',
              border: 'none',
              borderRadius: '5px',
              cursor: 'pointer'
            }}
          >
            🚪 Logout
          </button>
        </div>
      </div>

      {/* Main Content */}
      <div style={{ 
        flex: 1, 
        backgroundColor: '#ecf0f1', 
        paddingBottom: '60px',
        minHeight: window.innerWidth < 768 ? 'calc(100vh - 200px)' : 'auto'
      }}>
        <header style={{
          padding: window.innerWidth < 768 ? '15px 20px' : '20px 30px',
          backgroundColor: 'white',
          borderBottom: '1px solid #bdc3c7',
          boxShadow: '0 2px 4px rgba(0,0,0,0.1)'
        }}>
          <h1 style={{ margin: 0, color: '#2c3e50' }}>
            {activeView === 'products' && '📦 Product Management'}
            {activeView === 'users' && '👥 User Management'}
            {activeView === 'roles' && '🔐 Role Management'}
          </h1>
        </header>

        <main style={{ padding: window.innerWidth < 768 ? '15px' : '30px' }}>
          {renderContent()}
        </main>
      </div>
    </div>
  );
};

export default Dashboard;