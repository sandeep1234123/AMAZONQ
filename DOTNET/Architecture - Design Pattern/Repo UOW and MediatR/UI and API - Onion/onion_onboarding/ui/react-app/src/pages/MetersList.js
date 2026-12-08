import React, { useState, useEffect } from 'react';
import api from '../utils/api';
import { FaBolt, FaSpinner, FaExclamationTriangle, FaCopy, FaEdit, FaTrash } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import DataGrid from '../components/DataGrid';
import PageHeader from '../components/PageHeader';
import { getApiUrl, API_CONFIG } from '../config/api';
import { useNotifications } from '../contexts/NotificationContext';
import { useAuth } from '../contexts/AuthContext';

function MetersList() {
  const { theme } = useTheme();
  const { refreshNotifications } = useNotifications();
  const { canEdit, canDelete } = useAuth();
  const [meters, setMeters] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [showEditModal, setShowEditModal] = useState(false);
  const [showDeleteModal, setShowDeleteModal] = useState(false);
  const [selectedMeter, setSelectedMeter] = useState(null);
  const [editForm, setEditForm] = useState({ serialNumber: '', model: '' });

  useEffect(() => {
    fetchMeters();
  }, []);

  const fetchMeters = async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await api.get('/meters');
      setMeters(response.data || []);
    } catch (error) {
      console.error('Error fetching meters:', error);
      setError('Failed to load meters. Please try again.');
    } finally {
      setLoading(false);
    }
  };

  const copyToClipboard = (text) => {
    navigator.clipboard.writeText(text);
    // Auto-fill parent form if available
    if (window.opener && window.opener.fillMeterId) {
      window.opener.fillMeterId(text);
      window.close();
    }
  };

  const openEditModal = (meter) => {
    setSelectedMeter(meter);
    setEditForm({ serialNumber: meter.serialNumber, model: meter.model });
    setShowEditModal(true);
  };

  const openDeleteModal = (meter) => {
    setSelectedMeter(meter);
    setShowDeleteModal(true);
  };

  const handleUpdate = () => {
    api.put(`/meters/${selectedMeter.id}`, {
      ...editForm, userId: 'system'
    }).then(() => {
      setShowEditModal(false);
      fetchMeters();
      refreshNotifications();
    }).catch(err => {
      alert('Error updating meter: ' + err.message);
    });
  };

  const handleDelete = () => {
    api.delete(`/meters/${selectedMeter.id}?userId=system`)
      .then(() => {
        setShowDeleteModal(false);
        fetchMeters();
        refreshNotifications();
      }).catch(err => {
        alert('Error deleting meter: ' + err.message);
      });
  };

  if (loading) {
    return (
      <div style={{ background: 'white', borderRadius: '16px', padding: '60px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', textAlign: 'center' }}>
        <FaSpinner style={{ fontSize: '32px', marginBottom: '20px', animation: 'spin 1s linear infinite' }} />
        <h3>Loading Meters...</h3>
      </div>
    );
  }

  if (error) {
    return (
      <div style={{ padding: '16px', borderRadius: '12px', margin: '16px 0', fontWeight: '500', display: 'flex', alignItems: 'center', gap: '8px', background: '#fed7d7', color: '#c53030', border: '1px solid #fc8181' }}>
        <FaExclamationTriangle />
        <span>{error}</span>
      </div>
    );
  }

  return (
    <div>
      <PageHeader 
        icon={<FaBolt />}
        title="Manage Meters"
        description="Create, view, edit and delete meters"
        actionLink="/create-meter"
      />

      <DataGrid
        data={meters}
        searchPlaceholder="Search meters by serial number or model..."
        columns={[
          {
            key: 'id',
            header: 'ID',
            accessor: 'id',
            sortable: true,
            width: '120px',
            render: (item) => (
              <span style={{ fontFamily: 'monospace', fontSize: '11px', color: theme.textMuted }}>
                {item.id.substring(0, 8)}...
              </span>
            )
          },
          {
            key: 'serialNumber',
            header: 'Serial Number',
            accessor: 'serialNumber',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ fontWeight: '600', color: theme.text, fontFamily: 'monospace' }}>{item.serialNumber}</span>
            )
          },
          {
            key: 'model',
            header: 'Model',
            accessor: 'model',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ color: theme.textMuted }}>{item.model}</span>
            )
          },
          {
            key: 'createdAt',
            header: 'Created At',
            accessor: 'createdAt',
            sortable: true,
            width: '150px',
            render: (item) => (
              <span style={{ color: theme.textMuted, fontSize: '11px' }}>
                {new Date(item.createdAt).toLocaleDateString()}
              </span>
            )
          },
          {
            key: 'actions',
            header: 'Actions',
            width: '180px',
            render: (item) => (
              <div style={{ display: 'flex', gap: '6px' }}>
                <button
                  onClick={() => copyToClipboard(item.id)}
                  style={{
                    background: theme.surface,
                    border: `1px solid ${theme.border}`,
                    padding: '6px 8px',
                    borderRadius: '6px',
                    cursor: 'pointer',
                    fontSize: '11px',
                    color: theme.textSecondary
                  }}
                  title="Copy ID"
                >
                  <FaCopy />
                </button>
                {canEdit() && (
                  <button
                    onClick={() => openEditModal(item)}
                    style={{
                      background: theme.warning,
                      color: 'white',
                      border: 'none',
                      padding: '6px 8px',
                      borderRadius: '6px',
                      cursor: 'pointer',
                      fontSize: '11px'
                    }}
                    title="Edit"
                  >
                    <FaEdit />
                  </button>
                )}
                {canDelete() && (
                  <button
                    onClick={() => openDeleteModal(item)}
                    style={{
                      background: theme.error,
                      color: 'white',
                      border: 'none',
                      padding: '6px 8px',
                      borderRadius: '6px',
                      cursor: 'pointer',
                      fontSize: '11px'
                    }}
                    title="Delete"
                  >
                    <FaTrash />
                  </button>
                )}
              </div>
            )
          }
        ]}
      />

      {/* Edit Modal */}
      {showEditModal && (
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
            maxWidth: '500px',
            width: '90%',
            transform: 'scale(1)',
            animation: 'modalSlideIn 0.3s ease-out'
          }}>
            <h2 style={{ margin: '0 0 24px 0', color: '#1f2937', fontSize: '24px', fontWeight: '700' }}>Edit Meter</h2>
            
            <div style={{ marginBottom: '20px' }}>
              <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Serial Number</label>
              <input
                type="text"
                value={editForm.serialNumber}
                onChange={(e) => setEditForm({...editForm, serialNumber: e.target.value})}
                style={{
                  width: '100%',
                  padding: '12px 16px',
                  border: '2px solid #e5e7eb',
                  borderRadius: '12px',
                  fontSize: '16px',
                  transition: 'border-color 0.2s',
                  boxSizing: 'border-box'
                }}
              />
            </div>
            
            <div style={{ marginBottom: '24px' }}>
              <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Model</label>
              <input
                type="text"
                value={editForm.model}
                onChange={(e) => setEditForm({...editForm, model: e.target.value})}
                style={{
                  width: '100%',
                  padding: '12px 16px',
                  border: '2px solid #e5e7eb',
                  borderRadius: '12px',
                  fontSize: '16px',
                  boxSizing: 'border-box'
                }}
              />
            </div>
            
            <div style={{ display: 'flex', gap: '12px', justifyContent: 'flex-end' }}>
              <button
                onClick={() => setShowEditModal(false)}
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
              <button
                onClick={handleUpdate}
                style={{
                  padding: '12px 24px',
                  border: 'none',
                  borderRadius: '12px',
                  background: `linear-gradient(135deg, ${theme.warning} 0%, ${theme.secondary} 100%)`,
                  color: 'white',
                  fontWeight: '600',
                  cursor: 'pointer'
                }}
              >
                Update Meter
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Delete Modal */}
      {showDeleteModal && (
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
            maxWidth: '400px',
            width: '90%',
            textAlign: 'center'
          }}>
            <div style={{
              width: '64px',
              height: '64px',
              borderRadius: '50%',
              background: 'linear-gradient(135deg, #fee2e2 0%, #fecaca 100%)',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              margin: '0 auto 20px',
              fontSize: '24px',
              color: '#ef4444'
            }}>
              ⚠️
            </div>
            
            <h2 style={{ margin: '0 0 12px 0', color: '#1f2937', fontSize: '20px', fontWeight: '700' }}>Delete Meter</h2>
            <p style={{ margin: '0 0 24px 0', color: '#6b7280', lineHeight: '1.5' }}>
              Are you sure you want to delete meter <strong>{selectedMeter?.serialNumber}</strong>? This action cannot be undone.
            </p>
            
            <div style={{ display: 'flex', gap: '12px', justifyContent: 'center' }}>
              <button
                onClick={() => setShowDeleteModal(false)}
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
              <button
                onClick={handleDelete}
                style={{
                  padding: '12px 24px',
                  border: 'none',
                  borderRadius: '12px',
                  background: 'linear-gradient(135deg, #ef4444 0%, #dc2626 100%)',
                  color: 'white',
                  fontWeight: '600',
                  cursor: 'pointer'
                }}
              >
                Delete
              </button>
            </div>
          </div>
        </div>
      )}

      <style>
        {`
          @keyframes modalSlideIn {
            0% {
              transform: scale(0.9) translateY(-20px);
              opacity: 0;
            }
            100% {
              transform: scale(1) translateY(0);
              opacity: 1;
            }
          }
        `}
      </style>
    </div>
  );
}

export default MetersList;