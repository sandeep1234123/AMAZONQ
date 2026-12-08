import React, { useState, useEffect } from 'react';
import { FaUser, FaSpinner, FaExclamationTriangle, FaCopy, FaEdit, FaTrash } from 'react-icons/fa';
import api from '../utils/api';
import { useTheme } from '../contexts/ThemeContext';
import DataGrid from '../components/DataGrid';
import PageHeader from '../components/PageHeader';
import { getApiUrl, API_CONFIG } from '../config/api';
import { useNotifications } from '../contexts/NotificationContext';
import { useAuth } from '../contexts/AuthContext';

function ConsumersList() {
  const { theme } = useTheme();
  const { refreshNotifications } = useNotifications();
  const { canEdit, canDelete } = useAuth();
  const [consumers, setConsumers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [showEditModal, setShowEditModal] = useState(false);
  const [showDeleteModal, setShowDeleteModal] = useState(false);
  const [selectedConsumer, setSelectedConsumer] = useState(null);
  const [editForm, setEditForm] = useState({ name: '', address: '', mobile: '' });

  useEffect(() => {
    fetchConsumers();
  }, []);

  const fetchConsumers = async () => {
    try {
      setLoading(true);
      setError(null);
      console.log('Fetching consumers...');
      const response = await api.get('/consumers');
      console.log('Consumers response:', response);
      setConsumers(response.data || []);
    } catch (error) {
      console.error('Error fetching consumers:', error);
      console.error('Error response:', error.response);
      console.error('Error status:', error.response?.status);
      console.error('Error data:', error.response?.data);
      setError(`Failed to load consumers: ${error.response?.status || error.message}`);
    } finally {
      setLoading(false);
    }
  };

  const copyToClipboard = (text) => {
    navigator.clipboard.writeText(text);
    // Auto-fill parent form if available
    if (window.opener && window.opener.fillConsumerId) {
      window.opener.fillConsumerId(text);
      window.close();
    }
  };

  const openEditModal = (consumer) => {
    setSelectedConsumer(consumer);
    setEditForm({ name: consumer.name, address: consumer.address, mobile: consumer.mobile });
    setShowEditModal(true);
  };

  const openDeleteModal = (consumer) => {
    setSelectedConsumer(consumer);
    setShowDeleteModal(true);
  };

  const handleUpdate = () => {
    api.put(`/consumers/${selectedConsumer.id}`, {
      ...editForm, userId: 'system'
    }).then(() => {
      setShowEditModal(false);
      fetchConsumers();
      refreshNotifications();
    }).catch(err => {
      alert('Error updating consumer: ' + err.message);
    });
  };

  const handleDelete = () => {
    api.delete(`/consumers/${selectedConsumer.id}?userId=system`)
      .then(() => {
        setShowDeleteModal(false);
        fetchConsumers();
        refreshNotifications();
      }).catch(err => {
        alert('Error deleting consumer: ' + err.message);
      });
  };

  if (loading) {
    return (
      <div style={{ background: 'white', borderRadius: '16px', padding: '60px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', textAlign: 'center' }}>
        <FaSpinner style={{ fontSize: '32px', marginBottom: '20px', animation: 'spin 1s linear infinite' }} />
        <h3>Loading Consumers...</h3>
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
        icon={<FaUser />}
        title="Manage Consumers"
        description="Create, view, edit and delete consumers"
        actionLink="/create-consumer"
      />

      <DataGrid
        data={consumers}
        searchPlaceholder="Search consumers by name, address, or mobile..."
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
            key: 'name',
            header: 'Name',
            accessor: 'name',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ fontWeight: '600', color: theme.text }}>{item.name}</span>
            )
          },
          {
            key: 'address',
            header: 'Address',
            accessor: 'address',
            sortable: true,
            width: '250px',
            render: (item) => (
              <span style={{ color: theme.textMuted }}>{item.address}</span>
            )
          },
          {
            key: 'mobile',
            header: 'Mobile',
            accessor: 'mobile',
            sortable: true,
            width: '150px',
            render: (item) => (
              <span style={{ color: theme.textMuted, fontFamily: 'monospace' }}>{item.mobile}</span>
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
            <h2 style={{ margin: '0 0 24px 0', color: '#1f2937', fontSize: '24px', fontWeight: '700' }}>Edit Consumer</h2>
            
            <div style={{ marginBottom: '20px' }}>
              <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Name</label>
              <input
                type="text"
                value={editForm.name}
                onChange={(e) => setEditForm({...editForm, name: e.target.value})}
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
            
            <div style={{ marginBottom: '20px' }}>
              <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Address</label>
              <textarea
                value={editForm.address}
                onChange={(e) => setEditForm({...editForm, address: e.target.value})}
                rows="3"
                style={{
                  width: '100%',
                  padding: '12px 16px',
                  border: '2px solid #e5e7eb',
                  borderRadius: '12px',
                  fontSize: '16px',
                  resize: 'none',
                  boxSizing: 'border-box'
                }}
              />
            </div>
            
            <div style={{ marginBottom: '24px' }}>
              <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Mobile</label>
              <input
                type="text"
                value={editForm.mobile}
                onChange={(e) => setEditForm({...editForm, mobile: e.target.value})}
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
                  background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)',
                  color: 'white',
                  fontWeight: '600',
                  cursor: 'pointer'
                }}
              >
                Update Consumer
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
            
            <h2 style={{ margin: '0 0 12px 0', color: '#1f2937', fontSize: '20px', fontWeight: '700' }}>Delete Consumer</h2>
            <p style={{ margin: '0 0 24px 0', color: '#6b7280', lineHeight: '1.5' }}>
              Are you sure you want to delete <strong>{selectedConsumer?.name}</strong>? This action cannot be undone.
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

export default ConsumersList;