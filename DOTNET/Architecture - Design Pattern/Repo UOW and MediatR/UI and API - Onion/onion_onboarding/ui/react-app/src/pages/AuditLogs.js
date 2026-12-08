import React, { useState, useEffect } from 'react';
import { FaFilter, FaSearch, FaEye, FaCalendarAlt, FaUser, FaDatabase, FaCog, FaSpinner, FaExclamationTriangle, FaDownload, FaSync } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import { useAuth } from '../contexts/AuthContext';
import PageHeader from '../components/PageHeader';
import DataGrid from '../components/DataGrid';
import api from '../utils/api';

function AuditLogs() {
  const { theme } = useTheme();
  const { user, hasRole } = useAuth();
  const [logs, setLogs] = useState([]);
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [filter, setFilter] = useState({ tableName: '', action: '', userId: '', dateFrom: '', dateTo: '' });
  const [selectedLog, setSelectedLog] = useState(null);
  const [showDetails, setShowDetails] = useState(false);

  useEffect(() => {
    fetchLogs();
    fetchUsers();
    // Set default filter for non-admin users
    if (!hasRole('Admin') && user?.username) {
      setFilter(prev => ({ ...prev, userId: user.username }));
    }
  }, [hasRole, user]);

  const fetchUsers = async () => {
    if (hasRole('Admin')) {
      try {
        const response = await api.get('/loginaudit/users');
        setUsers(response.data || []);
      } catch (error) {
        console.error('Error fetching users:', error);
      }
    }
  };

  const fetchLogs = async () => {
    try {
      setLoading(true);
      setError(null);
      
      const response = await api.get('/audit');
      const logsData = response.data || [];
      
      setLogs(logsData.sort((a, b) => new Date(b.timestamp) - new Date(a.timestamp)));
    } catch (error) {
      console.error('Error processing logs:', error);
      setError('Failed to load audit logs. Please try again.');
    } finally {
      setLoading(false);
    }
  };

  const filteredLogs = logs.filter(log => {
    const matchesTable = !filter.tableName || log.tableName.toLowerCase().includes(filter.tableName.toLowerCase());
    const matchesAction = !filter.action || log.action.toLowerCase().includes(filter.action.toLowerCase());
    const matchesUser = !filter.userId || log.userId.toLowerCase().includes(filter.userId.toLowerCase());
    
    let matchesDate = true;
    if (filter.dateFrom || filter.dateTo) {
      const logDate = new Date(log.timestamp).toDateString();
      const fromDate = filter.dateFrom ? new Date(filter.dateFrom).toDateString() : null;
      const toDate = filter.dateTo ? new Date(filter.dateTo).toDateString() : null;
      
      if (fromDate && toDate) {
        matchesDate = logDate >= fromDate && logDate <= toDate;
      } else if (fromDate) {
        matchesDate = logDate >= fromDate;
      } else if (toDate) {
        matchesDate = logDate <= toDate;
      }
    }
    
    return matchesTable && matchesAction && matchesUser && matchesDate;
  });



  const actionCounts = logs.reduce((acc, log) => {
    acc[log.action] = (acc[log.action] || 0) + 1;
    return acc;
  }, {});

  const getBadgeStyle = (action) => {
    const baseStyle = {
      padding: '6px 12px',
      borderRadius: '20px',
      fontSize: '12px',
      fontWeight: '600',
      textTransform: 'uppercase',
      letterSpacing: '0.5px'
    };
    
    switch (action) {
      case 'CREATE': return { ...baseStyle, background: '#c6f6d5', color: '#22543d' };
      case 'UPDATE': return { ...baseStyle, background: '#fef5e7', color: '#c05621' };
      case 'DELETE': return { ...baseStyle, background: '#fed7d7', color: '#c53030' };
      default: return { ...baseStyle, background: '#bee3f8', color: '#2c5282' };
    }
  };

  const clearFilters = () => {
    setFilter({ tableName: '', action: '', userId: '', dateFrom: '', dateTo: '' });
  };

  const exportLogs = () => {
    const csvContent = [
      ['Timestamp', 'Table', 'Action', 'User', 'Details'],
      ...filteredLogs.map(log => [
        new Date(log.timestamp).toLocaleString(),
        log.tableName,
        log.action,
        log.userId,
        log.details.replace(/"/g, '""')
      ])
    ].map(row => row.map(cell => `"${cell}"`).join(',')).join('\n');
    
    const blob = new Blob([csvContent], { type: 'text/csv' });
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `audit-logs-${new Date().toISOString().split('T')[0]}.csv`;
    a.click();
    window.URL.revokeObjectURL(url);
  };

  if (loading) {
    return (
      <div style={{ background: 'white', borderRadius: '16px', padding: '60px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', textAlign: 'center' }}>
        <FaSpinner style={{ fontSize: '32px', marginBottom: '20px', animation: 'spin 1s linear infinite' }} />
        <h3>Loading Audit Logs...</h3>
        <p style={{ color: '#718096' }}>Please wait while we fetch the audit data</p>
      </div>
    );
  }

  if (error) {
    return (
      <div style={{ padding: '16px', borderRadius: '12px', margin: '16px 0', fontWeight: '500', display: 'flex', alignItems: 'center', gap: '8px', background: '#fed7d7', color: '#c53030', border: '1px solid #fc8181' }}>
        <FaExclamationTriangle />
        <div>
          <strong>Error:</strong> {error}
          <button onClick={fetchLogs} style={{ background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)', color: 'white', border: 'none', padding: '12px 24px', borderRadius: '12px', fontWeight: '600', fontSize: '14px', cursor: 'pointer', transition: 'all 0.3s ease', display: 'inline-flex', alignItems: 'center', gap: '8px', boxShadow: '0 4px 15px rgba(102, 126, 234, 0.3)', marginLeft: '16px' }}>
            Try Again
          </button>
        </div>
      </div>
    );
  }

  return (
    <div>
      <PageHeader 
        icon={<FaEye />}
        title="Audit Logs"
        description="Monitor system activities"
        actionButton={
          <div style={{ display: 'flex', gap: '8px', flexWrap: 'wrap' }}>
            <button onClick={fetchLogs} style={{ background: `linear-gradient(135deg, ${theme.primary} 0%, ${theme.secondary} 100%)`, color: 'white', border: 'none', padding: '12px 20px', borderRadius: '12px', fontWeight: '600', fontSize: '13px', cursor: 'pointer', transition: 'all 0.3s ease', display: 'inline-flex', alignItems: 'center', gap: '8px', boxShadow: `0 4px 16px ${theme.primary}40`, fontFamily: theme.fontFamily }}>
              <FaSync style={{ fontSize: '11px' }} /> Refresh
            </button>
            <button onClick={exportLogs} style={{ background: `linear-gradient(135deg, ${theme.info} 0%, ${theme.secondary} 100%)`, color: 'white', border: 'none', padding: '12px 20px', borderRadius: '12px', fontWeight: '600', fontSize: '13px', cursor: 'pointer', transition: 'all 0.3s ease', display: 'inline-flex', alignItems: 'center', gap: '8px', boxShadow: `0 4px 16px ${theme.info}40`, fontFamily: theme.fontFamily }}>
              <FaDownload style={{ fontSize: '11px' }} /> Export
            </button>
          </div>
        }
      />

      {/* Statistics Cards */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: '10px', marginBottom: '12px' }}>
        <div style={{ background: 'linear-gradient(135deg, #10b981 0%, #059669 100%)', borderRadius: '12px', padding: '12px', boxShadow: '0 4px 15px rgba(16, 185, 129, 0.3)', display: 'flex', alignItems: 'center', gap: '8px', transition: 'all 0.3s ease', color: 'white' }}>
          <div style={{ width: '32px', height: '32px', borderRadius: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '14px', color: '#10b981', background: 'rgba(255,255,255,0.2)' }}><FaCog /></div>
          <div>
            <h3 style={{ fontSize: '18px', fontWeight: '700', color: 'white', margin: 0 }}>{actionCounts.CREATE || 0}</h3>
            <p style={{ fontSize: '10px', color: 'rgba(255,255,255,0.8)', margin: '1px 0 0 0', fontWeight: '500' }}>Create Operations</p>
          </div>
        </div>
        
        <div style={{ background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)', borderRadius: '12px', padding: '12px', boxShadow: '0 4px 15px rgba(245, 158, 11, 0.3)', display: 'flex', alignItems: 'center', gap: '8px', transition: 'all 0.3s ease', color: 'white' }}>
          <div style={{ width: '32px', height: '32px', borderRadius: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '14px', color: '#f59e0b', background: 'rgba(255,255,255,0.2)' }}><FaCog /></div>
          <div>
            <h3 style={{ fontSize: '18px', fontWeight: '700', color: 'white', margin: 0 }}>{actionCounts.UPDATE || 0}</h3>
            <p style={{ fontSize: '10px', color: 'rgba(255,255,255,0.8)', margin: '1px 0 0 0', fontWeight: '500' }}>Update Operations</p>
          </div>
        </div>
        
        <div style={{ background: 'linear-gradient(135deg, #ef4444 0%, #dc2626 100%)', borderRadius: '12px', padding: '12px', boxShadow: '0 4px 15px rgba(239, 68, 68, 0.3)', display: 'flex', alignItems: 'center', gap: '8px', transition: 'all 0.3s ease', color: 'white' }}>
          <div style={{ width: '32px', height: '32px', borderRadius: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '14px', color: '#ef4444', background: 'rgba(255,255,255,0.2)' }}><FaCog /></div>
          <div>
            <h3 style={{ fontSize: '18px', fontWeight: '700', color: 'white', margin: 0 }}>{actionCounts.DELETE || 0}</h3>
            <p style={{ fontSize: '10px', color: 'rgba(255,255,255,0.8)', margin: '1px 0 0 0', fontWeight: '500' }}>Delete Operations</p>
          </div>
        </div>
        
        <div style={{ background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)', borderRadius: '12px', padding: '12px', boxShadow: '0 4px 15px rgba(102, 126, 234, 0.3)', display: 'flex', alignItems: 'center', gap: '8px', transition: 'all 0.3s ease', color: 'white' }}>
          <div style={{ width: '32px', height: '32px', borderRadius: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '14px', color: '#667eea', background: 'rgba(255,255,255,0.2)' }}><FaDatabase /></div>
          <div>
            <h3 style={{ fontSize: '18px', fontWeight: '700', color: 'white', margin: 0 }}>{logs.length}</h3>
            <p style={{ fontSize: '10px', color: 'rgba(255,255,255,0.8)', margin: '1px 0 0 0', fontWeight: '500' }}>Total Records</p>
          </div>
        </div>
      </div>

      {/* Filters */}
      <div style={{ background: `${theme.primary}${theme.opacity.light}`, borderRadius: '12px', padding: '12px', boxShadow: `0 2px 8px ${theme.primary}${theme.opacity.light}`, marginBottom: '12px', border: `1px solid ${theme.border}` }}>
        <h3 style={{ marginBottom: '10px', display: 'flex', alignItems: 'center', gap: '6px', fontSize: '14px', fontWeight: '700', color: theme.primary }}>
          <FaFilter style={{ fontSize: '12px' }} /> Filters
        </h3>
        
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))', gap: '12px', marginBottom: '20px', alignItems: 'end' }}>
          <div>
            <label style={{ display: 'block', marginBottom: '6px', fontWeight: '600', color: theme.primary, fontSize: '12px' }}>🗂️ Table</label>
            <input 
              type="text" 
              placeholder="Table name" 
              value={filter.tableName} 
              onChange={(e) => setFilter({ ...filter, tableName: e.target.value })} 
              style={{ width: '100%', padding: '8px 12px', border: `1px solid ${theme.border}`, borderRadius: '8px', fontSize: '13px', background: theme.background, color: theme.text, boxSizing: 'border-box' }}
            />
          </div>
          
          <div>
            <label style={{ display: 'block', marginBottom: '6px', fontWeight: '600', color: '#10b981', fontSize: '12px' }}>⚡ Action</label>
            <select 
              value={filter.action} 
              onChange={(e) => setFilter({ ...filter, action: e.target.value })}
              style={{ width: '100%', padding: '8px 12px', border: '1px solid #10b981', borderRadius: '8px', fontSize: '13px', background: 'white', color: '#2d3748', boxSizing: 'border-box' }}
            >
              <option value="">All</option>
              <option value="CREATE">CREATE</option>
              <option value="UPDATE">UPDATE</option>
              <option value="DELETE">DELETE</option>
            </select>
          </div>
          
          <div>
            <label style={{ display: 'block', marginBottom: '6px', fontWeight: '600', color: '#10b981', fontSize: '12px' }}>👤 User</label>
            {hasRole('Admin') ? (
              <select 
                value={filter.userId} 
                onChange={(e) => setFilter({ ...filter, userId: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', border: '1px solid #10b981', borderRadius: '8px', fontSize: '13px', background: 'white', color: '#2d3748', boxSizing: 'border-box' }}
              >
                <option value="">All Users</option>
                {users.map(u => (
                  <option key={u.id} value={u.userName}>{u.fullName || u.userName}</option>
                ))}
              </select>
            ) : (
              <input 
                type="text" 
                value={user?.fullName || user?.username || ''}
                disabled
                readOnly
                style={{ width: '100%', padding: '8px 12px', border: '1px solid #cbd5e0', borderRadius: '8px', fontSize: '13px', background: '#f7fafc', color: '#4a5568', boxSizing: 'border-box', cursor: 'not-allowed', opacity: 0.7 }}
              />
            )}
          </div>
          
          <div>
            <label style={{ display: 'block', marginBottom: '6px', fontWeight: '600', color: '#10b981', fontSize: '12px' }}>📅 From</label>
            <input 
              type="date" 
              value={filter.dateFrom} 
              onChange={(e) => setFilter({ ...filter, dateFrom: e.target.value })} 
              style={{ width: '100%', padding: '8px 12px', border: '1px solid #10b981', borderRadius: '8px', fontSize: '13px', background: 'white', color: '#2d3748', boxSizing: 'border-box' }}
            />
          </div>
          
          <div>
            <label style={{ display: 'block', marginBottom: '6px', fontWeight: '600', color: '#10b981', fontSize: '12px' }}>📅 To</label>
            <input 
              type="date" 
              value={filter.dateTo} 
              onChange={(e) => setFilter({ ...filter, dateTo: e.target.value })} 
              style={{ width: '100%', padding: '8px 12px', border: '1px solid #10b981', borderRadius: '8px', fontSize: '13px', background: 'white', color: '#2d3748', boxSizing: 'border-box' }}
            />
          </div>
          
          <div>
            <button 
              onClick={clearFilters}
              style={{
                background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)',
                color: 'white',
                border: 'none',
                padding: '8px 14px',
                borderRadius: '8px',
                fontSize: '13px',
                cursor: 'pointer',
                fontWeight: '600',
                width: '100%'
              }}
            >
              Clear
            </button>
          </div>
        </div>
        
        <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', marginTop: '12px', padding: '12px', background: 'rgba(255,255,255,0.8)', borderRadius: '8px', border: '1px solid rgba(16, 185, 129, 0.2)' }}>
          <div style={{ fontSize: '13px', color: '#10b981', fontWeight: '600' }}>
            Showing {filteredLogs.length} of {logs.length} records
          </div>
        </div>
      </div>

      {/* Audit Logs DataGrid */}
      <DataGrid
        data={filteredLogs}
        searchPlaceholder="Search audit logs by table, action, user, or details..."
        columns={[
          {
            key: 'timestamp',
            header: 'Time',
            accessor: 'timestamp',
            sortable: true,
            width: '150px',
            render: (item) => (
              <div style={{ whiteSpace: 'nowrap' }}>
                <div style={{ fontSize: '11px', fontWeight: '600', color: theme.text }}>
                  {new Date(item.timestamp).toLocaleDateString()}
                </div>
                <div style={{ fontSize: '10px', color: theme.textMuted }}>
                  {new Date(item.timestamp).toLocaleTimeString()}
                </div>
              </div>
            )
          },
          {
            key: 'tableName',
            header: 'Table',
            accessor: 'tableName',
            sortable: true,
            width: '120px',
            render: (item) => (
              <span style={{ 
                background: theme.surface, 
                padding: '4px 8px', 
                borderRadius: '6px',
                fontSize: '10px',
                fontWeight: '600',
                color: theme.text
              }}>
                {item.tableName}
              </span>
            )
          },
          {
            key: 'action',
            header: 'Action',
            accessor: 'action',
            sortable: true,
            width: '100px',
            render: (item) => (
              <span style={{
                ...getBadgeStyle(item.action),
                padding: '4px 8px',
                fontSize: '10px'
              }}>
                {item.action}
              </span>
            )
          },
          {
            key: 'userId',
            header: 'User',
            accessor: 'userId',
            sortable: true,
            width: '120px',
            render: (item) => {
              const displayName = item.userId === 'System' ? 'System' : 
                                 users.find(u => u.userName === item.userId)?.fullName || item.userId;
              return (
                <div style={{ display: 'flex', alignItems: 'center', gap: '4px' }}>
                  <FaUser style={{ color: theme.textMuted, fontSize: '9px' }} />
                  <span style={{ fontSize: '10px', color: theme.text }}>{displayName}</span>
                </div>
              );
            }
          },
          {
            key: 'details',
            header: 'Details',
            accessor: 'details',
            width: '250px',
            render: (item) => (
              <div style={{ 
                overflow: 'hidden', 
                textOverflow: 'ellipsis', 
                whiteSpace: 'nowrap',
                background: theme.surface,
                padding: '4px 8px',
                borderRadius: '4px',
                fontSize: '10px',
                fontFamily: 'monospace',
                color: theme.textMuted,
                maxWidth: '250px'
              }}>
                {(() => {
                  try {
                    const parsed = JSON.parse(item.details);
                    return Object.keys(parsed).map(key => `${key}: ${parsed[key]}`).join(', ');
                  } catch {
                    return item.details.length > 50 ? item.details.substring(0, 50) + '...' : item.details;
                  }
                })()}
              </div>
            )
          },
          {
            key: 'actions',
            header: 'Actions',
            width: '100px',
            render: (item) => (
              <button
                onClick={() => {
                  setSelectedLog(item);
                  setShowDetails(true);
                }}
                style={{
                  background: theme.primary,
                  color: 'white',
                  border: 'none',
                  padding: '6px 8px',
                  borderRadius: '6px',
                  fontSize: '10px',
                  cursor: 'pointer',
                  display: 'flex',
                  alignItems: 'center',
                  gap: '4px'
                }}
              >
                <FaEye style={{ fontSize: '9px' }} /> View
              </button>
            )
          }
        ]}
      />

      {/* Details Modal */}
      {showDetails && selectedLog && (
        <div style={{
          position: 'fixed',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          background: 'rgba(0, 0, 0, 0.5)',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          zIndex: 1000
        }}>
          <div style={{ background: 'white', borderRadius: '16px', padding: '24px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', maxWidth: '600px', width: '90%', maxHeight: '80vh', overflow: 'auto' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
              <h3>Audit Log Details</h3>
              <button
                onClick={() => setShowDetails(false)}
                style={{
                  background: 'none',
                  border: 'none',
                  fontSize: '20px',
                  cursor: 'pointer',
                  color: '#718096'
                }}
              >
                ×
              </button>
            </div>
            
            <div style={{ display: 'grid', gap: '16px' }}>
              <div>
                <strong>Timestamp:</strong>
                <div style={{ marginTop: '4px', color: '#718096' }}>
                  {new Date(selectedLog.timestamp).toLocaleString()}
                </div>
              </div>
              
              <div>
                <strong>Table:</strong>
                <div style={{ marginTop: '4px' }}>
                  <span style={{ padding: '6px 12px', borderRadius: '20px', fontSize: '12px', fontWeight: '600', textTransform: 'uppercase', letterSpacing: '0.5px', background: '#bee3f8', color: '#2c5282' }}>{selectedLog.tableName}</span>
                </div>
              </div>
              
              <div>
                <strong>Action:</strong>
                <div style={{ marginTop: '4px' }}>
                  <span style={getBadgeStyle(selectedLog.action)}>{selectedLog.action}</span>
                </div>
              </div>
              
              <div>
                <strong>User ID:</strong>
                <div style={{ marginTop: '4px', color: '#718096' }}>
                  {selectedLog.userId}
                </div>
              </div>
              
              <div>
                <strong>Details:</strong>
                <div style={{ 
                  marginTop: '8px', 
                  background: '#f7fafc', 
                  padding: '12px', 
                  borderRadius: '8px',
                  fontFamily: 'monospace',
                  fontSize: '14px',
                  whiteSpace: 'pre-wrap',
                  wordBreak: 'break-word'
                }}>
                  {(() => {
                    try {
                      return JSON.stringify(JSON.parse(selectedLog.details), null, 2);
                    } catch {
                      return selectedLog.details;
                    }
                  })()}
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      <style>
        {`
          @keyframes slideUp {
            0% {
              transform: translateY(30px);
              opacity: 0;
            }
            100% {
              transform: translateY(0);
              opacity: 1;
            }
          }
          @keyframes spin {
            0% { transform: rotate(0deg); }
            100% { transform: rotate(360deg); }
          }
          @media (max-width: 768px) {
            .audit-table {
              font-size: 10px !important;
            }
            .audit-table th, .audit-table td {
              padding: 8px !important;
            }
          }
        `}
      </style>
    </div>
  );
}

export default AuditLogs;