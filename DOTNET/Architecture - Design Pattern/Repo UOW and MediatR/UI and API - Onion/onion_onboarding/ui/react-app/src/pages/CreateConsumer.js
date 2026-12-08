import React, { useState } from 'react';
import { FaUser, FaMapMarkerAlt, FaPhone, FaUserTag, FaPlus, FaSpinner, FaCheckCircle, FaExclamationTriangle } from 'react-icons/fa';
import api from '../utils/api';
import { useNotifications } from '../contexts/NotificationContext';
import { useAuth } from '../contexts/AuthContext';

function CreateConsumer() {
  const { refreshNotifications } = useNotifications();
  const { user } = useAuth();
  const [formData, setFormData] = useState({ name: '', address: '', mobile: '', userId: user?.username || 'system' });
  const [message, setMessage] = useState('');
  const [loading, setLoading] = useState(false);
  const [errors, setErrors] = useState({});

  const validateForm = () => {
    const newErrors = {};
    
    if (!formData.name.trim()) {
      newErrors.name = 'Name is required';
    } else if (formData.name.length < 2) {
      newErrors.name = 'Name must be at least 2 characters';
    }
    
    if (!formData.address.trim()) {
      newErrors.address = 'Address is required';
    } else if (formData.address.length < 10) {
      newErrors.address = 'Please provide a complete address';
    }
    
    if (!formData.mobile.trim()) {
      newErrors.mobile = 'Mobile number is required';
    } else if (!/^[\d\s\-\+\(\)]{10,}$/.test(formData.mobile)) {
      newErrors.mobile = 'Please enter a valid mobile number';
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
      
      const response = await api.post('/consumers', formData);
      setMessage(`Consumer created successfully! ID: ${response.data.id}`);
      setFormData({ name: '', address: '', mobile: '', userId: user?.username || 'system' });
      refreshNotifications();
    } catch (error) {
      const errorMessage = error.response?.data?.message || error.response?.data || error.message || 'Failed to create consumer';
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
          <FaUser style={{ color: '#667eea' }} /> Create Consumer
        </h1>
        <p style={{ color: '#718096', marginTop: '8px' }}>Add a new consumer to the asset management system</p>
      </div>

      <div style={{ background: 'white', borderRadius: '16px', padding: '40px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', maxWidth: '1300px', width: '100%' }}>
        <form onSubmit={handleSubmit}>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '40px' }} className="form-grid">
            <div style={{ background: '#f8fafc', padding: '30px', borderRadius: '16px', border: '2px solid #e2e8f0' }}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaUser style={{ marginRight: '8px', color: '#667eea' }} />
                  Full Name *
                </label>
                <input 
                  type="text" 
                  value={formData.name} 
                  onChange={(e) => handleInputChange('name', e.target.value)}
                  placeholder="Enter consumer's full name"
                  style={{ 
                    width: '100%', 
                    padding: '16px 20px', 
                    border: errors.name ? '2px solid #e53e3e' : '2px solid #e2e8f0', 
                    borderRadius: '12px', 
                    fontSize: '16px', 
                    transition: 'all 0.3s ease', 
                    background: 'white', 
                    color: '#2d3748',
                    boxSizing: 'border-box'
                  }}
                />
                {errors.name && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.name}
                  </div>
                )}
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaMapMarkerAlt style={{ marginRight: '8px', color: '#667eea' }} />
                  Address *
                </label>
                <textarea 
                  value={formData.address} 
                  onChange={(e) => handleInputChange('address', e.target.value)}
                  placeholder="Enter complete address with city and postal code"
                  rows="3"
                  style={{
                    width: '100%', 
                    padding: '16px 20px', 
                    border: errors.address ? '2px solid #e53e3e' : '2px solid #e2e8f0', 
                    borderRadius: '12px', 
                    fontSize: '16px', 
                    transition: 'all 0.3s ease', 
                    background: 'white', 
                    color: '#2d3748',
                    resize: 'none',
                    height: '120px',
                    boxSizing: 'border-box'
                  }}
                />
                {errors.address && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.address}
                  </div>
                )}
              </div>

            </div>
            <div style={{ background: '#f0f9ff', padding: '30px', borderRadius: '16px', border: '2px solid #bfdbfe' }}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaPhone style={{ marginRight: '8px', color: '#667eea' }} />
                  Mobile Number *
                </label>
                <input 
                  type="tel" 
                  value={formData.mobile} 
                  onChange={(e) => handleInputChange('mobile', e.target.value)}
                  placeholder="Enter mobile number (e.g., +1-555-123-4567)"
                  style={{ 
                    width: '100%', 
                    padding: '16px 20px', 
                    border: errors.mobile ? '2px solid #e53e3e' : '2px solid #e2e8f0', 
                    borderRadius: '12px', 
                    fontSize: '16px', 
                    transition: 'all 0.3s ease', 
                    background: 'white', 
                    color: '#2d3748',
                    boxSizing: 'border-box'
                  }}
                />
                {errors.mobile && (
                  <div style={{ color: '#e53e3e', fontSize: '12px', marginTop: '4px', display: 'flex', alignItems: 'center', gap: '4px' }}>
                    <FaExclamationTriangle /> {errors.mobile}
                  </div>
                )}
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#4a5568', fontSize: '16px' }}>
                  <FaUserTag style={{ marginRight: '8px', color: '#667eea' }} />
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
                <div style={{ fontSize: '14px', color: '#718096', marginTop: '4px' }}>
                  This identifies who is creating the consumer record
                </div>
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', gap: '12px', marginTop: '40px', gridColumn: '1 / -1' }}>
            <button 
              type="submit" 
              disabled={loading}
              style={{ 
                background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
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
                boxShadow: '0 4px 15px rgba(102, 126, 234, 0.3)',
                flex: 1,
                opacity: loading ? 0.7 : 1
              }}
            >
              {loading ? (
                <><FaSpinner style={{ animation: 'spin 1s linear infinite' }} /> Creating...</>
              ) : (
                <><FaPlus /> Create Consumer</>
              )}
            </button>
            
            <button 
              type="button" 
              onClick={() => {
                setFormData({ name: '', address: '', mobile: '', userId: user?.username || 'system' });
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

export default CreateConsumer;