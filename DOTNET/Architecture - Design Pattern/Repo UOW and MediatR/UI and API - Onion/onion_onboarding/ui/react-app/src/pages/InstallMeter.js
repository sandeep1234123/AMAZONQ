import React, { useState, useEffect } from 'react';
import { FaTools, FaBolt, FaUser, FaCalendarAlt, FaUserTag, FaLink, FaSpinner, FaCheckCircle, FaExclamationTriangle, FaList } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import { useAuth } from '../contexts/AuthContext';
import api from '../utils/api';
import { useNotifications } from '../contexts/NotificationContext';

function InstallMeter() {
  const { theme } = useTheme();
  const { user } = useAuth();
  const { refreshNotifications } = useNotifications();
  const [formData, setFormData] = useState({ meterId: '', consumerId: '', installedOn: '', userId: user?.username || 'system' });
  const [message, setMessage] = useState('');
  const [loading, setLoading] = useState(false);
  const [errors, setErrors] = useState({});
  const [showMetersModal, setShowMetersModal] = useState(false);
  const [showConsumersModal, setShowConsumersModal] = useState(false);
  const [meters, setMeters] = useState([]);
  const [consumers, setConsumers] = useState([]);
  const [loadingMeters, setLoadingMeters] = useState(false);
  const [loadingConsumers, setLoadingConsumers] = useState(false);

  useEffect(() => {
    // Set default installation time to now
    const now = new Date();
    now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
    setFormData(prev => ({ ...prev, installedOn: now.toISOString().slice(0, 16) }));
  }, []);

  const fetchMeters = async () => {
    try {
      setLoadingMeters(true);
      const response = await api.get('/meters');
      setMeters(response.data || []);
    } catch (error) {
      console.error('Error fetching meters:', error);
    } finally {
      setLoadingMeters(false);
    }
  };

  const fetchConsumers = async () => {
    try {
      setLoadingConsumers(true);
      const response = await api.get('/consumers');
      setConsumers(response.data || []);
    } catch (error) {
      console.error('Error fetching consumers:', error);
    } finally {
      setLoadingConsumers(false);
    }
  };

  const openMetersModal = () => {
    setShowMetersModal(true);
    fetchMeters();
  };

  const openConsumersModal = () => {
    setShowConsumersModal(true);
    fetchConsumers();
  };

  const selectMeter = (meter) => {
    setFormData(prev => ({ ...prev, meterId: meter.id }));
    setShowMetersModal(false);
  };

  const selectConsumer = (consumer) => {
    setFormData(prev => ({ ...prev, consumerId: consumer.id }));
    setShowConsumersModal(false);
  };

  const validateForm = () => {
    const newErrors = {};
    
    if (!formData.meterId.trim()) {
      newErrors.meterId = 'Meter ID is required';
    } else if (!/^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(formData.meterId)) {
      newErrors.meterId = 'Meter ID must be a valid GUID format';
    }
    
    if (!formData.consumerId.trim()) {
      newErrors.consumerId = 'Consumer ID is required';
    } else if (!/^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(formData.consumerId)) {
      newErrors.consumerId = 'Consumer ID must be a valid GUID format';
    }
    
    if (!formData.installedOn) {
      newErrors.installedOn = 'Installation date and time is required';
    } else {
      const installDate = new Date(formData.installedOn);
      const now = new Date();
      if (installDate > now) {
        newErrors.installedOn = 'Installation date cannot be in the future';
      }
    }
    
    if (!formData.userId.trim()) {
      newErrors.userId = 'User ID is required';
    }
    
    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    
    if (!validateForm()) {
      return;
    }
    
    try {
      setLoading(true);
      setMessage('');
      setErrors({});
      
      const response = await api.post('/installations', formData);
      setMessage(`Meter installed successfully! Installation ID: ${response.data.id}`);
      setFormData({ meterId: '', consumerId: '', installedOn: '', userId: user?.username || 'system' });
      
      // Reset installation time to now
      const now = new Date();
      now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
      setFormData(prev => ({ ...prev, installedOn: now.toISOString().slice(0, 16) }));
      refreshNotifications();
    } catch (error) {
      const errorMessage = error.response?.data?.message || error.response?.data || error.message || 'Failed to install meter';
      setMessage(`Error: ${errorMessage}`);
    } finally {
      setLoading(false);
    }
  };

  const handleInputChange = (field, value) => {
    setFormData({ ...formData, [field]: value });
    if (errors[field]) {
      setErrors({ ...errors, [field]: '' });
    }
  };

  const setCurrentDateTime = () => {
    const now = new Date();
    now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
    handleInputChange('installedOn', now.toISOString().slice(0, 16));
  };

  return (
    <div>
      <div style={{ background: theme.surface, borderRadius: '16px', padding: '24px', marginBottom: '24px', border: `1px solid ${theme.border}`, boxShadow: `0 4px 20px ${theme.primary}${theme.opacity.light}` }}>
        <h1 style={{ 
          fontSize: '20px', 
          fontWeight: '700', 
          color: theme.text, 
          margin: 0, 
          display: 'flex', 
          alignItems: 'center', 
          gap: '8px'
        }}>
          <FaTools style={{ color: theme.primary, fontSize: '18px' }} /> Install Meter
        </h1>
        <p style={{ margin: '2px 0 0 26px', fontSize: '12px', color: theme.textSecondary, fontWeight: '500' }}>Connect a meter device to a consumer for utility monitoring</p>
      </div>

      <div style={{ background: theme.cardBg, borderRadius: '16px', padding: '40px', boxShadow: `0 4px 20px ${theme.primary}${theme.opacity.light}`, maxWidth: '1300px', width: '100%' }}>
        <form onSubmit={handleSubmit}>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '40px' }} className="form-grid">
            <div style={{ background: '#fef2f2', padding: '30px', borderRadius: '16px', border: '2px solid #fecaca' }}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaBolt style={{ marginRight: '8px', color: '#ef4444' }} />
                  Meter ID *
                </label>
                <div style={{ display: 'flex', gap: '12px' }}>
                  <input 
                    type="text" 
                    value={formData.meterId} 
                    onChange={(e) => handleInputChange('meterId', e.target.value)}
                    placeholder="Enter meter ID (GUID format)"
                    style={{
                      flex: 1,
                      padding: '16px 20px',
                      border: errors.meterId ? '2px solid #e53e3e' : '2px solid #e2e8f0',
                      borderRadius: '12px',
                      fontSize: '16px',
                      transition: 'all 0.3s ease',
                      background: 'white',
                      color: '#2d3748',
                      boxSizing: 'border-box'
                    }}
                  />
                  <button 
                    type="button"
                    onClick={openMetersModal}
                    style={{
                      background: '#f7fafc',
                      border: '2px solid #e2e8f0',
                      borderRadius: '12px',
                      padding: '16px 20px',
                      cursor: 'pointer',
                      color: '#4a5568',
                      fontSize: '16px',
                      fontWeight: '600',
                      transition: 'all 0.3s ease',
                      display: 'flex',
                      alignItems: 'center',
                      gap: '4px'
                    }}
                    title="View meters list"
                  >
                    <FaList /> List
                  </button>
                </div>
                {errors.meterId && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.meterId}
                  </div>
                )}
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaUser style={{ marginRight: '8px', color: '#ef4444' }} />
                  Consumer ID *
                </label>
                <div style={{ display: 'flex', gap: '12px' }}>
                  <input 
                    type="text" 
                    value={formData.consumerId} 
                    onChange={(e) => handleInputChange('consumerId', e.target.value)}
                    placeholder="Enter consumer ID (GUID format)"
                    style={{
                      flex: 1,
                      padding: '16px 20px',
                      border: errors.consumerId ? '2px solid #e53e3e' : '2px solid #e2e8f0',
                      borderRadius: '12px',
                      fontSize: '16px',
                      transition: 'all 0.3s ease',
                      background: 'white',
                      color: '#2d3748',
                      boxSizing: 'border-box'
                    }}
                  />
                  <button 
                    type="button"
                    onClick={openConsumersModal}
                    style={{
                      background: '#f7fafc',
                      border: '2px solid #e2e8f0',
                      borderRadius: '12px',
                      padding: '16px 20px',
                      cursor: 'pointer',
                      color: '#4a5568',
                      fontSize: '16px',
                      fontWeight: '600',
                      transition: 'all 0.3s ease',
                      display: 'flex',
                      alignItems: 'center',
                      gap: '4px'
                    }}
                    title="View consumers list"
                  >
                    <FaList /> List
                  </button>
                </div>
                {errors.consumerId && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.consumerId}
                  </div>
                )}
              </div>

            </div>
            <div style={{ background: '#f0fdf4', padding: '30px', borderRadius: '16px', border: '2px solid #bbf7d0' }}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaCalendarAlt style={{ marginRight: '8px', color: '#ef4444' }} />
                  Installation Date & Time *
                </label>
                <div style={{ display: 'flex', gap: '12px' }}>
                  <input 
                    type="datetime-local" 
                    value={formData.installedOn} 
                    onChange={(e) => handleInputChange('installedOn', e.target.value)}
                    style={{
                      flex: 1,
                      padding: '16px 20px',
                      border: errors.installedOn ? '2px solid #e53e3e' : '2px solid #e2e8f0',
                      borderRadius: '12px',
                      fontSize: '16px',
                      transition: 'all 0.3s ease',
                      background: 'white',
                      color: '#2d3748',
                      boxSizing: 'border-box'
                    }}
                  />
                  <button 
                    type="button"
                    onClick={setCurrentDateTime}
                    style={{
                      background: '#f7fafc',
                      border: '2px solid #e2e8f0',
                      borderRadius: '12px',
                      padding: '16px 20px',
                      cursor: 'pointer',
                      color: '#4a5568',
                      fontSize: '16px',
                      fontWeight: '600',
                      transition: 'all 0.3s ease',
                      whiteSpace: 'nowrap'
                    }}
                    title="Set to current date and time"
                  >
                    Now
                  </button>
                </div>
                {errors.installedOn && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.installedOn}
                  </div>
                )}
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaUserTag style={{ marginRight: '8px', color: '#ef4444' }} />
                  User ID *
                </label>
                <input 
                  type="text" 
                  value={user?.fullName || user?.username || 'system'} 
                  disabled
                  readOnly
                  style={{ 
                    width: '100%', 
                    padding: '16px 20px', 
                    border: '2px solid #cbd5e0', 
                    borderRadius: '12px', 
                    fontSize: '16px', 
                    background: '#f7fafc', 
                    color: '#4a5568',
                    boxSizing: 'border-box',
                    cursor: 'not-allowed',
                    opacity: 0.7
                  }}
                />
                {errors.userId && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.userId}
                  </div>
                )}
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', gap: '12px', marginTop: '40px', gridColumn: '1 / -1' }}>
            <button 
              type="submit" 
              disabled={loading}
              style={{ 
                background: `linear-gradient(135deg, ${theme.primary} 0%, ${theme.secondary} 100%)`,
                color: 'white',
                border: 'none',
                padding: '12px 24px',
                borderRadius: '12px',
                fontWeight: '600',
                fontSize: '14px',
                cursor: loading ? 'not-allowed' : 'pointer',
                transition: 'all 0.3s ease',
                display: 'inline-flex',
                alignItems: 'center',
                gap: '8px',
                boxShadow: '0 4px 15px rgba(239, 68, 68, 0.3)',
                flex: 1,
                opacity: loading ? 0.7 : 1
              }}
            >
              {loading ? (
                <><FaSpinner style={{ animation: 'spin 1s linear infinite' }} /> Installing...</>
              ) : (
                <><FaLink /> Install Meter</>
              )}
            </button>
            
            <button 
              type="button" 
              onClick={() => {
                setFormData({ meterId: '', consumerId: '', installedOn: '', userId: user?.username || 'system' });
                setErrors({});
                setMessage('');
                const now = new Date();
                now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
                setFormData(prev => ({ ...prev, installedOn: now.toISOString().slice(0, 16) }));
              }}
              style={{
                background: '#e2e8f0',
                color: '#4a5568',
                border: 'none',
                padding: '12px 24px',
                borderRadius: '12px',
                fontWeight: '600',
                cursor: 'pointer',
                transition: 'all 0.3s ease'
              }}
            >
              Clear Form
            </button>
          </div>
        </form>

        <style>{`
          @media (max-width: 768px) {
            .form-grid {
              grid-template-columns: 1fr !important;
              gap: 20px !important;
            }
          }
        `}</style>

        {message && (
          <div style={{ 
            padding: '16px', 
            borderRadius: '12px', 
            margin: '16px 0', 
            fontWeight: '500', 
            display: 'flex', 
            alignItems: 'center', 
            gap: '8px',
            background: message.includes('Error') ? '#fed7d7' : '#c6f6d5',
            color: message.includes('Error') ? '#c53030' : '#22543d',
            border: message.includes('Error') ? '1px solid #fc8181' : '1px solid #9ae6b4'
          }}>
            {message.includes('Error') ? (
              <FaExclamationTriangle />
            ) : (
              <FaCheckCircle />
            )}
            <span>{message}</span>
          </div>
        )}
      </div>

      {/* Meters Modal */}
      {showMetersModal && (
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
            background: 'white',
            borderRadius: '20px',
            padding: '32px',
            boxShadow: '0 25px 50px rgba(0, 0, 0, 0.25)',
            maxWidth: '800px',
            width: '90%',
            maxHeight: '80vh',
            overflow: 'auto'
          }}>
            <h2 style={{ margin: '0 0 24px 0', color: '#1f2937', fontSize: '24px', fontWeight: '700' }}>Select Meter</h2>
            
            {loadingMeters ? (
              <div style={{ textAlign: 'center', padding: '40px' }}>
                <FaSpinner style={{ fontSize: '32px', animation: 'spin 1s linear infinite' }} />
                <p>Loading meters...</p>
              </div>
            ) : (
              <div style={{ maxHeight: '400px', overflow: 'auto' }}>
                <table style={{ width: '100%', borderCollapse: 'collapse' }}>
                  <thead>
                    <tr style={{ borderBottom: '2px solid #e2e8f0' }}>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Serial Number</th>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Model</th>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Action</th>
                    </tr>
                  </thead>
                  <tbody>
                    {meters.map((meter, index) => (
                      <tr key={meter.id} style={{ borderBottom: '1px solid #e2e8f0', backgroundColor: index % 2 === 0 ? '#f8fafc' : 'white' }}>
                        <td style={{ padding: '12px', fontWeight: '500' }}>{meter.serialNumber}</td>
                        <td style={{ padding: '12px', color: '#718096' }}>{meter.model}</td>
                        <td style={{ padding: '12px' }}>
                          <button
                            onClick={() => selectMeter(meter)}
                            style={{
                              background: '#f59e0b',
                              color: 'white',
                              border: 'none',
                              padding: '8px 16px',
                              borderRadius: '8px',
                              cursor: 'pointer',
                              fontSize: '12px',
                              fontWeight: '600'
                            }}
                          >
                            Select
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            
            <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: '24px' }}>
              <button
                onClick={() => setShowMetersModal(false)}
                style={{
                  padding: '12px 24px',
                  border: '2px solid #e5e7eb',
                  borderRadius: '12px',
                  background: 'white',
                  color: '#6b7280',
                  fontWeight: '600',
                  cursor: 'pointer'
                }}
              >
                Cancel
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Consumers Modal */}
      {showConsumersModal && (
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
            background: 'white',
            borderRadius: '20px',
            padding: '32px',
            boxShadow: '0 25px 50px rgba(0, 0, 0, 0.25)',
            maxWidth: '800px',
            width: '90%',
            maxHeight: '80vh',
            overflow: 'auto'
          }}>
            <h2 style={{ margin: '0 0 24px 0', color: '#1f2937', fontSize: '24px', fontWeight: '700' }}>Select Consumer</h2>
            
            {loadingConsumers ? (
              <div style={{ textAlign: 'center', padding: '40px' }}>
                <FaSpinner style={{ fontSize: '32px', animation: 'spin 1s linear infinite' }} />
                <p>Loading consumers...</p>
              </div>
            ) : (
              <div style={{ maxHeight: '400px', overflow: 'auto' }}>
                <table style={{ width: '100%', borderCollapse: 'collapse' }}>
                  <thead>
                    <tr style={{ borderBottom: '2px solid #e2e8f0' }}>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Name</th>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Address</th>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Mobile</th>
                      <th style={{ padding: '12px', textAlign: 'left', fontWeight: '600', color: '#4a5568' }}>Action</th>
                    </tr>
                  </thead>
                  <tbody>
                    {consumers.map((consumer, index) => (
                      <tr key={consumer.id} style={{ borderBottom: '1px solid #e2e8f0', backgroundColor: index % 2 === 0 ? '#f8fafc' : 'white' }}>
                        <td style={{ padding: '12px', fontWeight: '500' }}>{consumer.name}</td>
                        <td style={{ padding: '12px', color: '#718096' }}>{consumer.address}</td>
                        <td style={{ padding: '12px', color: '#718096' }}>{consumer.mobile}</td>
                        <td style={{ padding: '12px' }}>
                          <button
                            onClick={() => selectConsumer(consumer)}
                            style={{
                              background: '#667eea',
                              color: 'white',
                              border: 'none',
                              padding: '8px 16px',
                              borderRadius: '8px',
                              cursor: 'pointer',
                              fontSize: '12px',
                              fontWeight: '600'
                            }}
                          >
                            Select
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            
            <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: '24px' }}>
              <button
                onClick={() => setShowConsumersModal(false)}
                style={{
                  padding: '12px 24px',
                  border: '2px solid #e5e7eb',
                  borderRadius: '12px',
                  background: 'white',
                  color: '#6b7280',
                  fontWeight: '600',
                  cursor: 'pointer'
                }}
              >
                Cancel
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

export default InstallMeter;