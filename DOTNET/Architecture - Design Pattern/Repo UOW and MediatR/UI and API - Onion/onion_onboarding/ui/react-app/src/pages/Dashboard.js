import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { Chart as ChartJS, ArcElement, CategoryScale, LinearScale, BarElement, Title, Tooltip, Legend, LineElement, PointElement } from 'chart.js';
import { Pie, Bar, Line } from 'react-chartjs-2';
import { FaUsers, FaBolt, FaClipboardList, FaChartLine, FaPlus, FaEye, FaTools, FaSpinner, FaExclamationTriangle, FaArrowUp } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import { useAuth } from '../contexts/AuthContext';
import PageHeader from '../components/PageHeader';
import api from '../utils/api';

ChartJS.register(ArcElement, CategoryScale, LinearScale, BarElement, LineElement, PointElement, Title, Tooltip, Legend);

function Dashboard() {
  const { theme } = useTheme();
  const { hasRole } = useAuth();
  const [stats, setStats] = useState({ consumers: 0, meters: 0, installations: 0, audits: 0 });
  const [auditData, setAuditData] = useState([]);
  const [loginStats, setLoginStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [timeSeriesData, setTimeSeriesData] = useState([]);

  useEffect(() => {
    fetchData();
  }, []);

  const fetchData = async () => {
    try {
      setLoading(true);
      setError(null);
      
      // Fetch data from all endpoints
      const requests = [
        api.get('/audit'),
        api.get('/consumers'),
        api.get('/meters'),
        api.get('/installations')
      ];
      
      // Add login audit data for Admin users only
      if (hasRole('Admin')) {
        requests.push(api.get('/loginaudit/stats'));
      }
      
      const responses = await Promise.allSettled(requests);
      const [auditsResponse, consumersResponse, metersResponse, installationsResponse, loginAuditResponse] = responses;
      
      // Process audit data
      let auditsData = [];
      if (auditsResponse.status === 'fulfilled') {
        auditsData = auditsResponse.value.data || [];
      } else {
        console.warn('Audit API not available:', auditsResponse.reason);
      }
      
      // Get actual counts from API responses
      const consumersCount = consumersResponse.status === 'fulfilled' ? (consumersResponse.value.data?.length || 0) : 0;
      const metersCount = metersResponse.status === 'fulfilled' ? (metersResponse.value.data?.length || 0) : 0;
      const installationsCount = installationsResponse.status === 'fulfilled' ? (installationsResponse.value.data?.length || 0) : 0;
      
      setAuditData(auditsData);
      
      // Process login audit data for Admin users
      if (hasRole('Admin') && loginAuditResponse?.status === 'fulfilled') {
        setLoginStats(loginAuditResponse.value.data);
      }
      
      // Generate time series data for trend analysis
      const timeData = generateTimeSeriesData(auditsData);
      setTimeSeriesData(timeData);
      
      setStats({
        consumers: consumersCount,
        meters: metersCount,
        installations: installationsCount,
        audits: auditsData.length
      });
    } catch (error) {
      console.error('Error processing data:', error);
      setError('Failed to load dashboard data. Please try again.');
    } finally {
      setLoading(false);
    }
  };

  const generateTimeSeriesData = (data) => {
    const last7Days = [];
    for (let i = 6; i >= 0; i--) {
      const date = new Date();
      date.setDate(date.getDate() - i);
      last7Days.push(date.toISOString().split('T')[0]);
    }
    
    return last7Days.map(date => {
      const dayData = data.filter(log => {
        const logDate = log.timestamp ? log.timestamp.split('T')[0] : '';
        return logDate === date;
      });
      return {
        date,
        count: dayData.length,
        creates: dayData.filter(log => log.action === 'CREATE').length,
        updates: dayData.filter(log => log.action === 'UPDATE').length,
        deletes: dayData.filter(log => log.action === 'DELETE').length
      };
    });
  };

  const actionData = auditData.reduce((acc, log) => {
    acc[log.action] = (acc[log.action] || 0) + 1;
    return acc;
  }, {});

  // Add fallback data if no audit data exists
  const hasAuditData = Object.keys(actionData).length > 0;
  const pieData = {
    labels: hasAuditData ? Object.keys(actionData) : ['No Data'],
    datasets: [{
      data: hasAuditData ? Object.values(actionData) : [1],
      backgroundColor: hasAuditData ? [
        'rgba(102, 126, 234, 0.8)',
        'rgba(16, 185, 129, 0.8)',
        'rgba(245, 158, 11, 0.8)',
        'rgba(239, 68, 68, 0.8)',
        'rgba(139, 92, 246, 0.8)'
      ] : ['rgba(200, 200, 200, 0.5)'],
      borderColor: hasAuditData ? [
        'rgba(102, 126, 234, 1)',
        'rgba(16, 185, 129, 1)',
        'rgba(245, 158, 11, 1)',
        'rgba(239, 68, 68, 1)',
        'rgba(139, 92, 246, 1)'
      ] : ['rgba(200, 200, 200, 1)'],
      borderWidth: 2
    }]
  };

  const tableData = auditData.reduce((acc, log) => {
    acc[log.tableName] = (acc[log.tableName] || 0) + 1;
    return acc;
  }, {});

  const hasTableData = Object.keys(tableData).length > 0;
  const barData = {
    labels: hasTableData ? Object.keys(tableData) : ['No Data'],
    datasets: [{
      label: 'Operations by Table',
      data: hasTableData ? Object.values(tableData) : [0],
      backgroundColor: 'rgba(102, 126, 234, 0.8)',
      borderColor: 'rgba(102, 126, 234, 1)',
      borderWidth: 2,
      borderRadius: 8
    }]
  };

  const hasTimeSeriesData = timeSeriesData.length > 0;
  const lineData = {
    labels: hasTimeSeriesData ? timeSeriesData.map(d => new Date(d.date).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })) : ['No Data'],
    datasets: [
      {
        label: 'Total Operations',
        data: hasTimeSeriesData ? timeSeriesData.map(d => d.count) : [0],
        borderColor: 'rgba(102, 126, 234, 1)',
        backgroundColor: 'rgba(102, 126, 234, 0.1)',
        tension: 0.4,
        fill: true
      },
      {
        label: 'Creates',
        data: hasTimeSeriesData ? timeSeriesData.map(d => d.creates) : [0],
        borderColor: 'rgba(16, 185, 129, 1)',
        backgroundColor: 'rgba(16, 185, 129, 0.1)',
        tension: 0.4
      },
      {
        label: 'Updates',
        data: hasTimeSeriesData ? timeSeriesData.map(d => d.updates) : [0],
        borderColor: 'rgba(245, 158, 11, 1)',
        backgroundColor: 'rgba(245, 158, 11, 0.1)',
        tension: 0.4
      }
    ]
  };

  const chartOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom',
        labels: {
          padding: 20,
          usePointStyle: true
        }
      }
    }
  };

  if (loading) {
    return (
      <div style={{ background: 'white', borderRadius: '16px', padding: '60px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', textAlign: 'center' }}>
        <FaSpinner style={{ fontSize: '32px', marginBottom: '20px', animation: 'spin 1s linear infinite' }} />
        <h3>Loading Dashboard...</h3>
        <p style={{ color: '#718096' }}>Please wait while we fetch your data</p>
      </div>
    );
  }

  if (error) {
    return (
      <div style={{ padding: '16px', borderRadius: '12px', margin: '16px 0', fontWeight: '500', display: 'flex', alignItems: 'center', gap: '8px', background: '#fed7d7', color: '#c53030', border: '1px solid #fc8181' }}>
        <FaExclamationTriangle />
        <div>
          <strong>Error:</strong> {error}
          <button onClick={fetchData} style={{ background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)', color: 'white', border: 'none', padding: '12px 24px', borderRadius: '12px', fontWeight: '600', fontSize: '14px', cursor: 'pointer', transition: 'all 0.3s ease', display: 'inline-flex', alignItems: 'center', gap: '8px', boxShadow: '0 4px 15px rgba(102, 126, 234, 0.3)', marginLeft: '16px' }}>
            Try Again
          </button>
        </div>
      </div>
    );
  }

  return (
    <div>
      <PageHeader 
        icon={<FaChartLine />}
        title="Dashboard"
        description="Welcome to your Asset Management System"
        actionButton={
          <button onClick={fetchData} style={{ background: `linear-gradient(135deg, ${theme.primary} 0%, ${theme.secondary} 100%)`, color: 'white', border: 'none', padding: '12px 20px', borderRadius: '12px', fontWeight: '600', fontSize: '13px', cursor: 'pointer', transition: 'all 0.3s ease', display: 'inline-flex', alignItems: 'center', gap: '8px', boxShadow: `0 4px 16px ${theme.primary}40`, fontFamily: theme.fontFamily }}>
            <FaArrowUp style={{ fontSize: '11px' }} /> Refresh
          </button>
        }
      />
      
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
          @media (max-width: 768px) {
            .charts-grid {
              grid-template-columns: 1fr !important;
            }
          }
          @media (max-width: 1200px) {
            .charts-grid {
              grid-template-columns: repeat(2, 1fr) !important;
            }
          }
        `}
      </style>
      
      {/* Stats Cards */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: '12px', marginBottom: '20px' }}>
        <div style={{ background: theme.cardBg, borderRadius: '12px', padding: '16px', boxShadow: `0 2px 8px ${theme.primary}${theme.opacity.light}`, display: 'flex', alignItems: 'center', gap: '12px', transition: 'all 0.3s ease', borderTop: `3px solid ${theme.primary}` }}>
          <div style={{ width: '40px', height: '40px', borderRadius: '10px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '18px', color: 'white', background: theme.primary }}><FaUsers /></div>
          <div>
            <h3 style={{ fontSize: '20px', fontWeight: '700', color: theme.text, margin: 0 }}>{stats.consumers}</h3>
            <p style={{ fontSize: '11px', color: theme.textMuted, margin: '2px 0 0 0', fontWeight: '500' }}>Total Consumers</p>
          </div>
        </div>
        
        <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'flex', alignItems: 'center', gap: '12px', transition: 'all 0.3s ease', borderTop: '3px solid #10b981' }}>
          <div style={{ width: '40px', height: '40px', borderRadius: '10px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '18px', color: 'white', background: '#10b981' }}><FaBolt /></div>
          <div>
            <h3 style={{ fontSize: '20px', fontWeight: '700', color: '#2d3748', margin: 0 }}>{stats.meters}</h3>
            <p style={{ fontSize: '11px', color: '#718096', margin: '2px 0 0 0', fontWeight: '500' }}>Active Meters</p>
          </div>
        </div>
        
        <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'flex', alignItems: 'center', gap: '12px', transition: 'all 0.3s ease', borderTop: '3px solid #f59e0b' }}>
          <div style={{ width: '40px', height: '40px', borderRadius: '10px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '18px', color: 'white', background: '#f59e0b' }}><FaClipboardList /></div>
          <div>
            <h3 style={{ fontSize: '20px', fontWeight: '700', color: '#2d3748', margin: 0 }}>{stats.installations}</h3>
            <p style={{ fontSize: '11px', color: '#718096', margin: '2px 0 0 0', fontWeight: '500' }}>Installations</p>
          </div>
        </div>
        
        <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'flex', alignItems: 'center', gap: '12px', transition: 'all 0.3s ease', borderTop: '3px solid #ef4444' }}>
          <div style={{ width: '40px', height: '40px', borderRadius: '10px', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '18px', color: 'white', background: '#ef4444' }}><FaChartLine /></div>
          <div>
            <h3 style={{ fontSize: '20px', fontWeight: '700', color: '#2d3748', margin: 0 }}>{stats.audits}</h3>
            <p style={{ fontSize: '11px', color: '#718096', margin: '2px 0 0 0', fontWeight: '500' }}>Audit Records</p>
          </div>
        </div>
      </div>

      {/* Charts Grid */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: '12px', marginBottom: '20px' }} className="charts-grid">
        <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', marginBottom: '12px' }}>
          <h3 style={{ fontSize: '14px', fontWeight: '600', color: '#2d3748', marginBottom: '12px', display: 'flex', alignItems: 'center', gap: '6px' }}>
            <FaUsers style={{ fontSize: '12px' }} /> Entity Overview
          </h3>
          <div style={{ height: '280px', width: '100%' }}>
            <Bar data={{
              labels: ['Consumers', 'Meters', 'Installations'],
              datasets: [{
                label: 'Count',
                data: [stats.consumers, stats.meters, stats.installations],
                backgroundColor: [
                  'rgba(102, 126, 234, 0.8)',
                  'rgba(16, 185, 129, 0.8)',
                  'rgba(245, 158, 11, 0.8)'
                ],
                borderColor: [
                  'rgba(102, 126, 234, 1)',
                  'rgba(16, 185, 129, 1)',
                  'rgba(245, 158, 11, 1)'
                ],
                borderWidth: 2,
                borderRadius: 8
              }]
            }} options={chartOptions} />
          </div>
        </div>
        
        <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', marginBottom: '12px' }}>
          <h3 style={{ fontSize: '14px', fontWeight: '600', color: '#2d3748', marginBottom: '12px', display: 'flex', alignItems: 'center', gap: '6px' }}>
            <FaChartLine style={{ fontSize: '12px' }} /> Actions Distribution
          </h3>
          <div style={{ height: '280px', width: '100%' }}>
            {!hasAuditData ? (
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', color: '#718096', flexDirection: 'column' }}>
                <FaChartLine style={{ fontSize: '48px', marginBottom: '16px', opacity: 0.3 }} />
                <p>No audit data available</p>
                <small>Perform some operations to see activity charts</small>
              </div>
            ) : (
              <Pie data={pieData} options={chartOptions} />
            )}
          </div>
        </div>
        
        <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', marginBottom: '12px' }}>
          <h3 style={{ fontSize: '14px', fontWeight: '600', color: '#2d3748', marginBottom: '12px', display: 'flex', alignItems: 'center', gap: '6px' }}>
            <FaBolt style={{ fontSize: '12px' }} /> Operations by Table
          </h3>
          <div style={{ height: '280px', width: '100%' }}>
            {!hasTableData ? (
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', color: '#718096', flexDirection: 'column' }}>
                <FaBolt style={{ fontSize: '48px', marginBottom: '16px', opacity: 0.3 }} />
                <p>No table operations data</p>
                <small>Create entities to see operations breakdown</small>
              </div>
            ) : (
              <Bar data={barData} options={chartOptions} />
            )}
          </div>
        </div>
      </div>

      {/* Login Activity Charts - Admin Only */}
      {hasRole('Admin') && loginStats && (
        <>
          <div style={{ background: theme.cardBg, borderRadius: '12px', padding: '16px', boxShadow: `0 2px 8px ${theme.primary}${theme.opacity.light}`, marginBottom: '16px', border: `1px solid ${theme.border}` }}>
            <h3 style={{ fontSize: '16px', fontWeight: '700', color: theme.text, marginBottom: '16px', display: 'flex', alignItems: 'center', gap: '8px' }}>
              🔐 Login Activity Analytics (Admin Only)
            </h3>
            
            {/* Login Stats Cards */}
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: '12px', marginBottom: '20px' }}>
              <div style={{ background: theme.surface, borderRadius: '8px', padding: '12px', textAlign: 'center', border: `1px solid ${theme.border}` }}>
                <div style={{ fontSize: '20px', fontWeight: '700', color: theme.success, marginBottom: '4px' }}>{loginStats.totalLogins}</div>
                <div style={{ fontSize: '11px', color: theme.textMuted, fontWeight: '500' }}>Successful Logins</div>
              </div>
              <div style={{ background: theme.surface, borderRadius: '8px', padding: '12px', textAlign: 'center', border: `1px solid ${theme.border}` }}>
                <div style={{ fontSize: '20px', fontWeight: '700', color: theme.error, marginBottom: '4px' }}>{loginStats.failedLogins}</div>
                <div style={{ fontSize: '11px', color: theme.textMuted, fontWeight: '500' }}>Failed Attempts</div>
              </div>
              <div style={{ background: theme.surface, borderRadius: '8px', padding: '12px', textAlign: 'center', border: `1px solid ${theme.border}` }}>
                <div style={{ fontSize: '20px', fontWeight: '700', color: theme.warning, marginBottom: '4px' }}>{loginStats.logouts}</div>
                <div style={{ fontSize: '11px', color: theme.textMuted, fontWeight: '500' }}>Logouts</div>
              </div>
              <div style={{ background: theme.surface, borderRadius: '8px', padding: '12px', textAlign: 'center', border: `1px solid ${theme.border}` }}>
                <div style={{ fontSize: '20px', fontWeight: '700', color: theme.info, marginBottom: '4px' }}>{loginStats.uniqueUsers}</div>
                <div style={{ fontSize: '11px', color: theme.textMuted, fontWeight: '500' }}>Unique Users</div>
              </div>
            </div>
            
            {/* Login Charts */}
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '16px' }}>
              <div style={{ background: theme.surface, borderRadius: '8px', padding: '12px', border: `1px solid ${theme.border}` }}>
                <h4 style={{ fontSize: '12px', fontWeight: '600', color: theme.text, marginBottom: '12px' }}>Login Success Rate</h4>
                <div style={{ height: '200px' }}>
                  <Pie data={{
                    labels: ['Successful', 'Failed'],
                    datasets: [{
                      data: [loginStats.totalLogins, loginStats.failedLogins],
                      backgroundColor: [theme.success + '80', theme.error + '80'],
                      borderColor: [theme.success, theme.error],
                      borderWidth: 2
                    }]
                  }} options={chartOptions} />
                </div>
              </div>
              
              <div style={{ background: theme.surface, borderRadius: '8px', padding: '12px', border: `1px solid ${theme.border}` }}>
                <h4 style={{ fontSize: '12px', fontWeight: '600', color: theme.text, marginBottom: '12px' }}>Daily Login Activity (Last 7 Days)</h4>
                <div style={{ height: '200px' }}>
                  <Line data={{
                    labels: loginStats.dailyStats.map(d => new Date(d.date).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })),
                    datasets: [
                      {
                        label: 'Successful Logins',
                        data: loginStats.dailyStats.map(d => d.logins),
                        borderColor: theme.success,
                        backgroundColor: theme.success + '20',
                        tension: 0.4
                      },
                      {
                        label: 'Failed Attempts',
                        data: loginStats.dailyStats.map(d => d.failures),
                        borderColor: theme.error,
                        backgroundColor: theme.error + '20',
                        tension: 0.4
                      }
                    ]
                  }} options={chartOptions} />
                </div>
              </div>
            </div>
          </div>
        </>
      )}
      
      {/* Trend Chart */}
      <div style={{ background: 'white', borderRadius: '12px', padding: '16px', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', marginBottom: '16px' }}>
        <h3 style={{ fontSize: '14px', fontWeight: '600', color: '#2d3748', marginBottom: '12px', display: 'flex', alignItems: 'center', gap: '6px' }}>
          <FaArrowUp style={{ fontSize: '12px' }} /> Activity Trends (Last 7 Days)
        </h3>
        <div style={{ height: '280px', width: '100%' }}>
          {!hasTimeSeriesData || auditData.length === 0 ? (
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', color: '#718096', flexDirection: 'column' }}>
              <FaArrowUp style={{ fontSize: '48px', marginBottom: '16px', opacity: 0.3 }} />
              <p>No activity trends available</p>
              <small>Start creating consumers, meters, and installations to see activity trends</small>
            </div>
          ) : (
            <Line data={lineData} options={chartOptions} />
          )}
        </div>
      </div>

      {/* Action Cards */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: '12px', marginTop: '16px' }}>
        <Link 
          to="/consumers-list" 
          style={{ background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)', borderRadius: '12px', padding: '16px', textAlign: 'center', textDecoration: 'none', color: 'white', fontWeight: '600', transition: 'all 0.3s ease', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'block' }}
        >
          <FaUsers style={{ fontSize: '18px', marginBottom: '6px' }} />
          <div style={{ fontSize: '13px' }}>Manage Consumers</div>
          <small style={{ opacity: 0.9, fontSize: '10px' }}>Create, edit, delete consumers</small>
        </Link>
        
        <Link 
          to="/meters-list" 
          style={{ background: 'linear-gradient(135deg, #10b981 0%, #059669 100%)', borderRadius: '12px', padding: '16px', textAlign: 'center', textDecoration: 'none', color: 'white', fontWeight: '600', transition: 'all 0.3s ease', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'block' }}
        >
          <FaBolt style={{ fontSize: '18px', marginBottom: '6px' }} />
          <div style={{ fontSize: '13px' }}>Manage Meters</div>
          <small style={{ opacity: 0.9, fontSize: '10px' }}>Create, edit, delete meters</small>
        </Link>
        
        <Link 
          to="/installations-list" 
          style={{ background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)', borderRadius: '12px', padding: '16px', textAlign: 'center', textDecoration: 'none', color: 'white', fontWeight: '600', transition: 'all 0.3s ease', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'block' }}
        >
          <FaTools style={{ fontSize: '18px', marginBottom: '6px' }} />
          <div style={{ fontSize: '13px' }}>Manage Installations</div>
          <small style={{ opacity: 0.9, fontSize: '10px' }}>Create, delete installations</small>
        </Link>
        
        <Link 
          to="/audit-logs" 
          style={{ background: 'linear-gradient(135deg, #ef4444 0%, #dc2626 100%)', borderRadius: '12px', padding: '16px', textAlign: 'center', textDecoration: 'none', color: 'white', fontWeight: '600', transition: 'all 0.3s ease', boxShadow: '0 2px 8px rgba(0, 0, 0, 0.08)', display: 'block' }}
        >
          <FaEye style={{ fontSize: '18px', marginBottom: '6px' }} />
          <div style={{ fontSize: '13px' }}>View Audit Logs</div>
          <small style={{ opacity: 0.9, fontSize: '10px' }}>Monitor system activity</small>
        </Link>
      </div>
    </div>
  );
}

export default Dashboard;
