import React, { useState, useEffect } from 'react';
import api from '../utils/api';
import { FaTools, FaSpinner, FaExclamationTriangle, FaTrash } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import DataGrid from '../components/DataGrid';
import PageHeader from '../components/PageHeader';
import { getApiUrl, API_CONFIG } from '../config/api';
import { useNotifications } from '../contexts/NotificationContext';
import { useAuth } from '../contexts/AuthContext';

function InstallationsList() {
  const { theme } = useTheme();
  const { refreshNotifications } = useNotifications();
  const { canDelete } = useAuth();
  const [installations, setInstallations] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [showDeleteModal, setShowDeleteModal] = useState(false);
  const [selectedInstallation, setSelectedInstallation] = useState(null);

  useEffect(() => {
    fetchInstallations();
  }, []);

  const fetchInstallations = async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await api.get('/installations');
      setInstallations(response.data || []);
    } catch (error) {
      console.error('Error fetching installations:', error);
      setError('Failed to load installations. Please try again.');
    } finally {
      setLoading(false);
    }
  };

  const openDeleteModal = (installation) => {
    setSelectedInstallation(installation);
    setShowDeleteModal(true);
  };

  const handleDelete = () => {
    api.delete(`/installations/${selectedInstallation.id}?userId=system`)
      .then(() => {
        setShowDeleteModal(false);
        fetchInstallations();
        refreshNotifications();
      }).catch(err => {
        alert('Error deleting installation: ' + err.message);
      });
  };

  if (loading) {
    return (
      <div style={{ background: 'white', borderRadius: '16px', padding: '60px', boxShadow: '0 4px 20px rgba(0, 0, 0, 0.08)', textAlign: 'center' }}>
        <FaSpinner style={{ fontSize: '32px', marginBottom: '20px', animation: 'spin 1s linear infinite' }} />
        <h3>Loading Installations...</h3>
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
        icon={<FaTools />}
        title="Manage Installations"
        description="Create and delete meter installations"
        actionLink="/install-meter"
        actionText="+ Install New"
      />

      <DataGrid
        data={installations}
        searchPlaceholder="Search installations by meter or consumer ID..."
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
            key: 'meterId',
            header: 'Meter ID',
            accessor: 'meterId',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ fontFamily: 'monospace', fontSize: '11px', color: theme.textMuted }}>
                {item.meterId.substring(0, 8)}...
              </span>
            )
          },
          {
            key: 'consumerId',
            header: 'Consumer ID',
            accessor: 'consumerId',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ fontFamily: 'monospace', fontSize: '11px', color: theme.textMuted }}>
                {item.consumerId.substring(0, 8)}...
              </span>
            )
          },
          {
            key: 'installedOn',
            header: 'Installed On',
            accessor: 'installedOn',
            sortable: true,
            width: '150px',
            render: (item) => (
              <span style={{ color: theme.textMuted, fontSize: '11px' }}>
                {new Date(item.installedOn).toLocaleDateString()}
              </span>
            )
          },
          {
            key: 'actions',
            header: 'Actions',
            width: '100px',
            render: (item) => (
              canDelete() ? (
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
              ) : (
                <span style={{ color: theme.textMuted, fontSize: '11px' }}>No actions</span>
              )
            )
          }
        ]}
      />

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
            
            <h2 style={{ margin: '0 0 12px 0', color: '#1f2937', fontSize: '20px', fontWeight: '700' }}>Delete Installation</h2>
            <p style={{ margin: '0 0 24px 0', color: '#6b7280', lineHeight: '1.5' }}>
              Are you sure you want to delete this installation? This action cannot be undone.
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
                  background: `linear-gradient(135deg, ${theme.error} 0%, ${theme.secondary} 100%)`,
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
    </div>
  );
}

export default InstallationsList;