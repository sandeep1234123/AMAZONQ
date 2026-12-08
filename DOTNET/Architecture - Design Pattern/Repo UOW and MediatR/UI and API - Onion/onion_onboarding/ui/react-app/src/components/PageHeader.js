import React from 'react';
import { Link, useLocation } from 'react-router-dom';
import { FaHome, FaChevronRight } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import { useAuth } from '../contexts/AuthContext';

const PageHeader = ({ icon, title, description, actionButton, actionLink, actionText = "+ Create New" }) => {
  const { theme } = useTheme();
  const { canCreate } = useAuth();
  const location = useLocation();
  const pathnames = location.pathname.split('/').filter(x => x);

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

  return (
    <div style={{ marginBottom: '16px' }}>
      {/* Breadcrumb Navigation */}
      {location.pathname !== '/' && (
        <nav style={{
          display: 'flex',
          alignItems: 'center',
          padding: '6px 12px',
          fontSize: '12px',
          flexWrap: 'wrap',
          background: `${theme.surface}80`,
          backdropFilter: 'blur(10px)',
          borderRadius: '16px',
          marginBottom: '12px',
          border: `1px solid ${theme.border}60`,
          boxShadow: `0 2px 8px ${theme.primary}10`,
          fontFamily: theme.fontFamily,
          width: 'fit-content'
        }}>
          <Link 
            to="/" 
            style={{
              color: theme.textSecondary,
              textDecoration: 'none',
              display: 'flex',
              alignItems: 'center',
              gap: '4px',
              padding: '4px 8px',
              borderRadius: '8px',
              transition: 'all 0.2s ease',
              fontWeight: '500',
              fontSize: '12px',
              fontFamily: theme.fontFamily
            }}
          >
            <FaHome style={{ fontSize: '10px' }} /> Dashboard
          </Link>
          
          {pathnames.map((name, index) => {
            const isLast = index === pathnames.length - 1;
            const displayName = getPageTitle(name);
            
            return (
              <React.Fragment key={name}>
                <FaChevronRight style={{ margin: '0 6px', fontSize: '8px', color: theme.textMuted, opacity: 0.7 }} />
                <span style={{
                  color: isLast ? theme.background : theme.textSecondary,
                  fontWeight: isLast ? '600' : '500',
                  fontSize: '12px',
                  display: 'flex',
                  alignItems: 'center',
                  gap: '4px',
                  padding: isLast ? '4px 8px' : '0',
                  background: isLast ? `linear-gradient(135deg, ${theme.primary}, ${theme.secondary})` : 'transparent',
                  borderRadius: isLast ? '8px' : '0',
                  boxShadow: isLast ? `0 2px 8px ${theme.primary}25` : 'none'
                }}>
                  {displayName}
                </span>
              </React.Fragment>
            );
          })}
        </nav>
      )}
      
      {/* Page Header */}
      <div style={{ 
        background: `linear-gradient(135deg, ${theme.surface}95, ${theme.cardBg}95)`,
        backdropFilter: 'blur(20px)',
        borderRadius: '16px', 
        padding: '16px', 
        border: `1px solid ${theme.border}40`,
        boxShadow: `0 8px 32px ${theme.primary}15`,
        position: 'relative',
        overflow: 'hidden'
      }}>
        {/* Background Pattern */}
        <div style={{
          position: 'absolute',
          top: 0,
          right: 0,
          width: '150px',
          height: '100%',
          background: `linear-gradient(45deg, ${theme.primary}08, ${theme.secondary}08)`,
          borderRadius: '50%',
          transform: 'translateX(50%)'
        }} />
        
        {/* Main Header */}
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', position: 'relative', zIndex: 1 }}>
          <div>
            <h1 style={{ 
              fontSize: '20px', 
              fontWeight: '700', 
              color: theme.text, 
              margin: 0, 
              display: 'flex', 
              alignItems: 'center', 
              gap: '10px',
              fontFamily: theme.fontFamily
            }}>
              {icon && <span style={{ color: theme.primary, fontSize: '18px' }}>{icon}</span>}
              {title}
            </h1>
            {description && (
              <p style={{ 
                margin: '6px 0 0 28px', 
                fontSize: '12px', 
                color: theme.textSecondary, 
                fontWeight: '500',
                fontFamily: theme.fontFamily
              }}>
                {description}
              </p>
            )}
          </div>
          
          {(actionButton || (actionLink && canCreate())) && (
            <div>
              {actionButton || (
                <Link
                  to={actionLink}
                  style={{
                    background: `linear-gradient(135deg, ${theme.primary} 0%, ${theme.secondary} 100%)`,
                    color: 'white',
                    border: 'none',
                    padding: '10px 16px',
                    borderRadius: '10px',
                    fontWeight: '600',
                    fontSize: '12px',
                    cursor: 'pointer',
                    display: 'inline-flex',
                    alignItems: 'center',
                    gap: '6px',
                    boxShadow: `0 3px 12px ${theme.primary}40`,
                    textDecoration: 'none',
                    transition: 'all 0.3s ease',
                    fontFamily: theme.fontFamily
                  }}
                >
                  {actionText}
                </Link>
              )}
            </div>
          )}
        </div>
      </div>

      <style>
        {`
          @media (max-width: 768px) {
            nav {
              padding: 4px 8px !important;
              font-size: 10px !important;
            }
            nav span, nav a {
              font-size: 10px !important;
              padding: 2px 6px !important;
            }
            h1 {
              font-size: 16px !important;
            }
            p {
              font-size: 11px !important;
            }
          }
          @media (max-width: 480px) {
            nav {
              margin-bottom: 8px !important;
            }
          }
        `}
      </style>
    </div>
  );
};

export default PageHeader;