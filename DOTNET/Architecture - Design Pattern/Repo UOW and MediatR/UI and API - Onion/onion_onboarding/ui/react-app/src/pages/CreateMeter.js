import React, { useState } from 'react';
import { FaBolt, FaBarcode, FaCog, FaUserTag, FaPlus, FaSpinner, FaCheckCircle, FaExclamationTriangle } from 'react-icons/fa';
import api from '../utils/api';
import { useNotifications } from '../contexts/NotificationContext';
import { useAuth } from '../contexts/AuthContext';

function CreateMeter() {
  const { refreshNotifications } = useNotifications();
  const { user } = useAuth();
  const [formData, setFormData] = useState({ serialNumber: '', model: '', userId: user?.username || 'system' });
  const [message, setMessage] = useState('');
  const [loading, setLoading] = useState(false);
  const [errors, setErrors] = useState({});

  const meterModels = [
    'SmartMeter-X100',
    'SmartMeter-X200', 
    'SmartMeter-X300',
    'SmartMeter-Pro',
    'SmartMeter-Lite'
  ];

  const validateForm = () => {
    const newErrors = {};
    
    if (!formData.serialNumber.trim()) {
      newErrors.serialNumber = 'Serial number is required';
    } else if (formData.serialNumber.length < 6) {
      newErrors.serialNumber = 'Serial number must be at least 6 characters';
    }
    
    if (!formData.model.trim()) {
      newErrors.model = 'Model is required';
    }
    
    if (!formData.userId.trim()) {
      newErrors.userId = 'User ID is required';
    }
    
    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const generateSerialNumber = () => {
    const prefix = 'MTR';
    const timestamp = Date.now().toString().slice(-6);
    const random = Math.floor(Math.random() * 1000).toString().padStart(3, '0');
    const serialNumber = `${prefix}${timestamp}${random}`;
    setFormData({ ...formData, serialNumber });
    if (errors.serialNumber) {
      setErrors({ ...errors, serialNumber: '' });
    }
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
      
      const response = await api.post('/meters', formData);
      setMessage(`Meter created successfully! ID: ${response.data.id}`);
      setFormData({ serialNumber: '', model: '', userId: user?.username || 'system' });
      refreshNotifications();
    } catch (error) {
      const errorMessage = error.response?.data?.message || error.response?.data || error.message || 'Failed to create meter';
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

  return (
    <div>
      <div style={{ marginBottom: '30px' }}>
        <h1 style={{ fontSize: '28px', fontWeight: '700', color: '#2d3748', margin: 0, display: 'flex', alignItems: 'center', gap: '12px' }}>
          <FaBolt style={{ color: '#f59e0b' }} /> Create Meter
        </h1>
        <p style={{ color: '#718096', marginTop: '8px' }}>Register a new smart meter device in the system</p>
      </div>

      <div style={{ background: 'white', borderRadius: '16px', padding: '40px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', maxWidth: '1300px', width: '100%' }}>
        <form onSubmit={handleSubmit}>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '40px' }} className="form-grid">
            <div style={{ background: '#fef7e0', padding: '30px', borderRadius: '16px', border: '2px solid #fed7aa' }}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaBarcode style={{ marginRight: '8px', color: '#f59e0b' }} />
                  Serial Number *
                </label>
                <div style={{ display: 'flex', gap: '12px' }}>
                  <input 
                    type="text" 
                    value={formData.serialNumber} 
                    onChange={(e) => handleInputChange('serialNumber', e.target.value.toUpperCase())}
                    placeholder="Enter meter serial number (e.g., MTR123456789)"
                    style={{
                      flex: 1,
                      padding: '16px 20px',
                      border: errors.serialNumber ? '2px solid #e53e3e' : '2px solid #e2e8f0',
                      borderRadius: '12px',
                      fontSize: '16px',
                      transition: 'all 0.3s ease',
                      background: 'white',
                      color: '#2d3748',
                      fontFamily: 'monospace',
                      boxSizing: 'border-box'
                    }}
                  />
                  <button 
                    type="button"
                    onClick={generateSerialNumber}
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
                    title="Generate automatic serial number"
                  >
                    <FaCog /> Auto
                  </button>
                </div>
                {errors.serialNumber && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.serialNumber}
                  </div>
                )}
              </div>
            </div>
            <div style={{ background: '#fdf4ff', padding: '30px', borderRadius: '16px', border: '2px solid #e9d5ff' }}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaBolt style={{ marginRight: '8px', color: '#f59e0b' }} />
                  Meter Model *
                </label>
                <select 
                  value={formData.model} 
                  onChange={(e) => handleInputChange('model', e.target.value)}
                  style={{ 
                    width: '100%', 
                    padding: '16px 20px', 
                    border: errors.model ? '2px solid #e53e3e' : '2px solid #e2e8f0', 
                    borderRadius: '12px', 
                    fontSize: '16px', 
                    transition: 'all 0.3s ease', 
                    background: 'white', 
                    color: '#2d3748',
                    boxSizing: 'border-box'
                  }}
                >
                  <option value="">Select a meter model</option>
                  {meterModels.map(model => (
                    <option key={model} value={model}>{model}</option>
                  ))}
                </select>
                {errors.model && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.model}
                  </div>
                )}
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaUserTag style={{ marginRight: '8px', color: '#f59e0b' }} />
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
                background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)',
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
                boxShadow: '0 4px 15px rgba(245, 158, 11, 0.3)',
                flex: 1,
                opacity: loading ? 0.7 : 1
              }}
            >
              {loading ? (
                <><FaSpinner style={{ animation: 'spin 1s linear infinite' }} /> Creating...</>
              ) : (
                <><FaPlus /> Create Meter</>
              )}
            </button>
            
            <button 
              type="button" 
              onClick={() => {
                setFormData({ serialNumber: '', model: '', userId: user?.username || 'system' });
                setErrors({});
                setMessage('');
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
    </div>
  );
}

export default CreateMeter;