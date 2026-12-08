import React, { useState, useEffect } from 'react';
import { FaUsers, FaSpinner, FaExclamationTriangle, FaEdit, FaTrash, FaPlus, FaUserShield } from 'react-icons/fa';
import { useTheme } from '../contexts/ThemeContext';
import { useAuth } from '../contexts/AuthContext';
import DataGrid from '../components/DataGrid';
import PageHeader from '../components/PageHeader';
import api from '../utils/api';

function UsersList() {
  const { theme } = useTheme();
  const { hasRole } = useAuth();
  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showEditModal, setShowEditModal] = useState(false);
  const [showDeleteModal, setShowDeleteModal] = useState(false);
  const [selectedUser, setSelectedUser] = useState(null);
  const [formData, setFormData] = useState({
    username: '',
    fullName: '',
    email: '',
    password: '',
    role: ''
  });

  useEffect(() => {
    if (hasRole('Admin')) {
      fetchUsers();
      fetchRoles();
    }
  }, [hasRole]);

  const fetchUsers = async () => {
    try {
      setLoading(true);
      const response = await api.get('/users');
      setUsers(response.data || []);
    } catch (error) {
      setError('Failed to load users');
    } finally {
      setLoading(false);
    }
  };

  const fetchRoles = async () => {
    try {
      const response = await api.get('/users/roles');
      setRoles(response.data || []);
    } catch (error) {
      console.error('Failed to load roles');
    }
  };

  const handleCreate = async (e) => {
    e.preventDefault();
    try {
      await api.post('/users', formData);
      setShowCreateModal(false);
      setFormData({ username: '', fullName: '', email: '', password: '', role: '' });
      fetchUsers();
    } catch (error) {
      alert('Error creating user: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleUpdate = async (e) => {
    e.preventDefault();
    try {
      await api.put(`/users/${selectedUser.id}`, {
        fullName: formData.fullName,
        email: formData.email,
        role: formData.role
      });
      setShowEditModal(false);
      fetchUsers();
    } catch (error) {
      alert('Error updating user: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleDelete = async () => {
    try {
      await api.delete(`/users/${selectedUser.id}`);
      setShowDeleteModal(false);
      fetchUsers();
    } catch (error) {
      alert('Error deleting user: ' + (error.response?.data?.message || error.message));
    }
  };

  const openEditModal = (user) => {
    setSelectedUser(user);
    setFormData({
      fullName: user.fullName,
      email: user.email || '',
      role: user.roles[0] || ''
    });
    setShowEditModal(true);
  };

  if (!hasRole('Admin')) {
    return (
      <div style={{ textAlign: 'center', padding: '60px' }}>
        <FaUserShield style={{ fontSize: '64px', color: theme.textMuted, marginBottom: '20px' }} />
        <h3 style={{ color: theme.text }}>Access Denied</h3>
        <p style={{ color: theme.textMuted }}>Only Admin users can manage users.</p>
      </div>
    );
  }

  if (loading) {
    return (
      <div style={{ background: 'white', borderRadius: '16px', padding: '60px', textAlign: 'center' }}>
        <FaSpinner style={{ fontSize: '32px', marginBottom: '20px', animation: 'spin 1s linear infinite' }} />
        <h3>Loading Users...</h3>
      </div>
    );
  }

  return (
    <div>
      <PageHeader 
        icon={<FaUsers />}
        title="Manage Users"
        description="Create, edit and delete system users"
        actionButton={
          <button
            onClick={() => setShowCreateModal(true)}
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
            <FaPlus /> Create User
          </button>
        }
      />

      <DataGrid
        data={users}
        searchPlaceholder="Search users by name or username..."
        columns={[
          {
            key: 'userName',
            header: 'Username',
            accessor: 'userName',
            sortable: true,
            width: '150px',
            render: (item) => (
              <span style={{ fontWeight: '600', color: theme.text }}>{item.userName}</span>
            )
          },
          {
            key: 'fullName',
            header: 'Full Name',
            accessor: 'fullName',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ color: theme.text }}>{item.fullName}</span>
            )
          },
          {
            key: 'email',
            header: 'Email',
            accessor: 'email',
            sortable: true,
            width: '200px',
            render: (item) => (
              <span style={{ color: theme.textMuted }}>{item.email || 'N/A'}</span>
            )
          },
          {
            key: 'roles',
            header: 'Role',
            width: '120px',
            render: (item) => (
              <span style={{
                background: item.roles[0] === 'Admin' ? theme.error : item.roles[0] === 'Operation' ? theme.warning : theme.info,
                color: 'white',
                padding: '4px 8px',
                borderRadius: '6px',
                fontSize: '10px',
                fontWeight: '600'
              }}>
                {item.roles[0] || 'No Role'}
              </span>
            )
          },
          {
            key: 'actions',
            header: 'Actions',
            width: '120px',
            render: (item) => (
              <div style={{ display: 'flex', gap: '6px' }}>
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
                >
                  <FaEdit />
                </button>
                <button
                  onClick={() => { setSelectedUser(item); setShowDeleteModal(true); }}
                  style={{
                    background: theme.error,
                    color: 'white',
                    border: 'none',
                    padding: '6px 8px',
                    borderRadius: '6px',
                    cursor: 'pointer',
                    fontSize: '11px'
                  }}
                >
                  <FaTrash />
                </button>
              </div>
            )
          }
        ]}
      />

      {/* Create Modal */}
      {showCreateModal && (
        <div style={{
          position: 'fixed', top: 0, left: 0, right: 0, bottom: 0,
          background: 'rgba(0, 0, 0, 0.6)', display: 'flex', alignItems: 'center',
          justifyContent: 'center', zIndex: 1000, backdropFilter: 'blur(8px)'
        }}>
          <div style={{
            background: 'white', borderRadius: '20px', padding: '32px',
            boxShadow: '0 25px 50px rgba(0, 0, 0, 0.25)', maxWidth: '500px', width: '90%'
          }}>
            <h2 style={{ margin: '0 0 24px 0', color: '#1f2937', fontSize: '24px', fontWeight: '700' }}>Create User</h2>
            
            <form onSubmit={handleCreate}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Username</label>
                <input
                  type="text"
                  value={formData.username}
                  onChange={(e) => setFormData({...formData, username: e.target.value})}
                  required
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                />
              </div>
              
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Full Name</label>
                <input
                  type="text"
                  value={formData.fullName}
                  onChange={(e) => setFormData({...formData, fullName: e.target.value})}
                  required
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                />
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Email</label>
                <input
                  type="email"
                  value={formData.email}
                  onChange={(e) => setFormData({...formData, email: e.target.value})}
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                />
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Password</label>
                <input
                  type="password"
                  value={formData.password}
                  onChange={(e) => setFormData({...formData, password: e.target.value})}
                  required
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                />
              </div>

              <div style={{ marginBottom: '24px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Role</label>
                <select
                  value={formData.role}
                  onChange={(e) => setFormData({...formData, role: e.target.value})}
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                >
                  <option value="">Select Role</option>
                  {roles.map(role => (
                    <option key={role} value={role}>{role}</option>
                  ))}
                </select>
              </div>
              
              <div style={{ display: 'flex', gap: '12px', justifyContent: 'flex-end' }}>
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  style={{ padding: '12px 24px', border: '2px solid #e5e7eb', borderRadius: '12px', background: 'white', color: '#6b7280', fontWeight: '600', cursor: 'pointer' }}
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  style={{ padding: '12px 24px', border: 'none', borderRadius: '12px', background: `linear-gradient(135deg, ${theme.primary} 0%, ${theme.secondary} 100%)`, color: 'white', fontWeight: '600', cursor: 'pointer' }}
                >
                  Create User
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Edit Modal */}
      {showEditModal && (
        <div style={{
          position: 'fixed', top: 0, left: 0, right: 0, bottom: 0,
          background: 'rgba(0, 0, 0, 0.6)', display: 'flex', alignItems: 'center',
          justifyContent: 'center', zIndex: 1000, backdropFilter: 'blur(8px)'
        }}>
          <div style={{
            background: 'white', borderRadius: '20px', padding: '32px',
            boxShadow: '0 25px 50px rgba(0, 0, 0, 0.25)', maxWidth: '500px', width: '90%'
          }}>
            <h2 style={{ margin: '0 0 24px 0', color: '#1f2937', fontSize: '24px', fontWeight: '700' }}>Edit User</h2>
            
            <form onSubmit={handleUpdate}>
              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Full Name</label>
                <input
                  type="text"
                  value={formData.fullName}
                  onChange={(e) => setFormData({...formData, fullName: e.target.value})}
                  required
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                />
              </div>

              <div style={{ marginBottom: '20px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Email</label>
                <input
                  type="email"
                  value={formData.email}
                  onChange={(e) => setFormData({...formData, email: e.target.value})}
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                />
              </div>

              <div style={{ marginBottom: '24px' }}>
                <label style={{ display: 'block', marginBottom: '8px', fontWeight: '600', color: '#374151' }}>Role</label>
                <select
                  value={formData.role}
                  onChange={(e) => setFormData({...formData, role: e.target.value})}
                  style={{ width: '100%', padding: '12px 16px', border: '2px solid #e5e7eb', borderRadius: '12px', fontSize: '16px', boxSizing: 'border-box' }}
                >
                  <option value="">Select Role</option>
                  {roles.map(role => (
                    <option key={role} value={role}>{role}</option>
                  ))}
                </select>
              </div>
              
              <div style={{ display: 'flex', gap: '12px', justifyContent: 'flex-end' }}>
                <button
                  type="button"
                  onClick={() => setShowEditModal(false)}
                  style={{ padding: '12px 24px', border: '2px solid #e5e7eb', borderRadius: '12px', background: 'white', color: '#6b7280', fontWeight: '600', cursor: 'pointer' }}
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  style={{ padding: '12px 24px', border: 'none', borderRadius: '12px', background: `linear-gradient(135deg, ${theme.warning} 0%, ${theme.secondary} 100%)`, color: 'white', fontWeight: '600', cursor: 'pointer' }}
                >
                  Update User
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Delete Modal */}
      {showDeleteModal && (
        <div style={{
          position: 'fixed', top: 0, left: 0, right: 0, bottom: 0,
          background: 'rgba(0, 0, 0, 0.6)', display: 'flex', alignItems: 'center',
          justifyContent: 'center', zIndex: 1000, backdropFilter: 'blur(8px)'
        }}>
          <div style={{
            background: 'white', borderRadius: '20px', padding: '32px',
            boxShadow: '0 25px 50px rgba(0, 0, 0, 0.25)', maxWidth: '400px', width: '90%', textAlign: 'center'
          }}>
            <div style={{
              width: '64px', height: '64px', borderRadius: '50%',
              background: 'linear-gradient(135deg, #fee2e2 0%, #fecaca 100%)',
              display: 'flex', alignItems: 'center', justifyContent: 'center',
              margin: '0 auto 20px', fontSize: '24px', color: '#ef4444'
            }}>
              ⚠️
            </div>
            
            <h2 style={{ margin: '0 0 12px 0', color: '#1f2937', fontSize: '20px', fontWeight: '700' }}>Delete User</h2>
            <p style={{ margin: '0 0 24px 0', color: '#6b7280', lineHeight: '1.5' }}>
              Are you sure you want to delete user <strong>{selectedUser?.userName}</strong>? This action cannot be undone.
            </p>
            
            <div style={{ display: 'flex', gap: '12px', justifyContent: 'center' }}>
              <button
                onClick={() => setShowDeleteModal(false)}
                style={{ padding: '12px 24px', border: '2px solid #e5e7eb', borderRadius: '12px', background: 'white', color: '#6b7280', fontWeight: '600', cursor: 'pointer' }}
              >
                Cancel
              </button>
              <button
                onClick={handleDelete}
                style={{ padding: '12px 24px', border: 'none', borderRadius: '12px', background: 'linear-gradient(135deg, #ef4444 0%, #dc2626 100%)', color: 'white', fontWeight: '600', cursor: 'pointer' }}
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

export default UsersList;