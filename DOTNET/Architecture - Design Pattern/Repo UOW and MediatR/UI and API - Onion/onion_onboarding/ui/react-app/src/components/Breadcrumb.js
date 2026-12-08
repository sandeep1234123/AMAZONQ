import React from 'react';
import { Link, useLocation } from 'react-router-dom';
import { FaHome, FaChevronRight, FaUsers, FaBolt, FaTools, FaChartLine } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';

function Breadcrumb() {
  const { theme } = useTheme();
  const location = useLocation();
  const pathnames = location.pathname.split('/').filter(x => x);

  const getPageIcon = (path) => {
    switch (path) {
      case 'create-consumer': return <FaUsers />;
      case 'create-meter': return <FaBolt />;
      case 'install-meter': return <FaTools />;
      case 'audit-logs': return <FaChartLine />;
      default: return null;
    }
  };

  const getPageTitle = (path) => {
    const titles = {
      'create-consumer': 'Create Consumer',
      'consumers-list': 'Consumers',
      'create-meter': 'Create Meter',
      'meters-list': 'Meters',
      'install-meter': 'Install Meter',
      'installations-list': 'Installations',
      'audit-logs': 'Audit Logs'
    };
    return titles[path] || path.split('-').map(w => w.charAt(0).toUpperCase() + w.slice(1)).join(' ');
  };

  const breadcrumbStyle = {
    display: 'flex',
    alignItems: 'center',
    padding: '8px 16px',
    fontSize: '13px',
    flexWrap: 'wrap',
    background: `${theme.surface}80`,
    backdropFilter: 'blur(10px)',
    borderRadius: '20px',
    marginBottom: '16px',
    border: `1px solid ${theme.border}`,
    boxShadow: `0 2px 8px ${theme.primary}10`,
    fontFamily: theme.fontFamily,
    width: 'fit-content'
  };

  const linkStyle = {
    color: theme.textSecondary,
    textDecoration: 'none',
    display: 'flex',
    alignItems: 'center',
    gap: '6px',
    padding: '6px 12px',
    borderRadius: '12px',
    transition: 'all 0.2s ease',
    fontWeight: '500',
    fontSize: '13px',
    fontFamily: theme.fontFamily
  };

  const activeStyle = {
    color: theme.background,
    fontWeight: '600',
    display: 'flex',
    alignItems: 'center',
    gap: '6px',
    padding: '6px 12px',
    background: `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})`,
    borderRadius: '12px',
    fontSize: '13px',
    fontFamily: theme.fontFamily,
    boxShadow: `0 2px 8px ${theme.primary}40`
  };

  const separatorStyle = {
    margin: '0 8px',
    fontSize: '10px',
    color: theme.textMuted,
    opacity: 0.7
  };

  if (location.pathname === '/') {
    return null; // Don't show breadcrumb on home page
  }

  return (
    <nav style={breadcrumbStyle}>
      <Link to="/" style={linkStyle}>
        <FaHome style={{ fontSize: '11px' }} /> Dashboard
      </Link>
      
      {pathnames.map((name, index) => {
        const routeTo = `/${pathnames.slice(0, index + 1).join('/')}`;
        const isLast = index === pathnames.length - 1;
        const displayName = getPageTitle(name);
        const icon = getPageIcon(name);
        
        return (
          <React.Fragment key={routeTo}>
            <FaChevronRight style={separatorStyle} />
            {isLast ? (
              <span style={activeStyle}>
                {icon && <span style={{ fontSize: '11px' }}>{icon}</span>}
                {displayName}
              </span>
            ) : (
              <Link to={routeTo} style={linkStyle}>
                {icon && <span style={{ fontSize: '11px' }}>{icon}</span>}
                {displayName}
              </Link>
            )}
          </React.Fragment>
        );
      })}
    </nav>
  );
}

export default Breadcrumb;
