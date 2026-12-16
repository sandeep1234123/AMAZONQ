import axios from 'axios'
import { useAuthStore } from '../store/authStore'
import { createCorrelationId } from './correlationId'

const api = axios.create({ baseURL: '/api' })

api.interceptors.request.use(cfg => {
  const token = useAuthStore.getState().token
  if (token) cfg.headers.Authorization = `Bearer ${token}`
  cfg.headers['X-Correlation-ID'] = createCorrelationId()
  return cfg
})

api.interceptors.response.use(r => r, err => {
  if (err.response?.status === 401) {
    useAuthStore.getState().logout()
    window.location.href = '/login'
  }
  return Promise.reject(err)
})

export const authApi = {
  login:          (username, password, profileId) => axios.post('/api/auth/login', { username, password }, {
    headers: {
      'X-Database-Profile': profileId,
      'X-Correlation-ID': createCorrelationId()
    }
  }).then(r => r.data.data),
  changePassword: (currentPassword, newPassword) => api.post('/auth/change-password', { currentPassword, newPassword }).then(r => r.data),
  me:             () => api.get('/auth/me').then(r => r.data.data),
}

export const databaseProfilesApi = {
  getOptions: () => axios.get('/api/database-profiles', {
    headers: { 'X-Correlation-ID': createCorrelationId() }
  }).then(r => r.data),
}

export const dashboardApi = {
  getSummary: () => api.get('/dashboard/summary').then(r => r.data.data),
  getStatusOverview: () => api.get('/dashboard/status-overview').then(r => r.data.data),
}

export const systemApi = {
  getHealth: () => api.get('/system/health').then(r => r.data.data),
  getConnections: () => api.get('/system/database-connections').then(r => r.data.data),
  getVersion: () => api.get('/version').then(r => r.data.data),
}

export const usersApi = {
  getAll:     (p)     => api.get('/users', { params: p }).then(r => r.data.data),
  getById:    (id)    => api.get(`/users/${id}`).then(r => r.data.data),
  create:     (d)     => api.post('/users', d).then(r => r.data),
  update:     (id, d) => api.put(`/users/${id}`, d).then(r => r.data),
  deactivate: (id)    => api.patch(`/users/${id}/deactivate`).then(r => r.data),
}

export const rolesApi = {
  getAll:         ()      => api.get('/roles').then(r => r.data.data),
  getById:        (id)    => api.get(`/roles/${id}`).then(r => r.data.data),
  getPermissions: ()      => api.get('/roles/permissions').then(r => r.data.data),
  create:         (d)     => api.post('/roles', d).then(r => r.data),
  update:         (id, d) => api.put(`/roles/${id}`, d).then(r => r.data),
  delete:         (id)    => api.delete(`/roles/${id}`).then(r => r.data),
  setPermissions: (id, d) => api.put(`/roles/${id}/permissions`, d).then(r => r.data),
}


export const nscResyncApi = {
  search: (applicationIds) => api.post('/nsc-resync/search', { applicationIds }).then(r => r.data.data),
  repush: (applicationIds) => api.post('/nsc-resync/repush', { applicationIds }).then(r => r.data.data),
}

export const nscUbsApi = {
  search: (values, searchType) =>
    api.post('/nsc-ubs/search', {
      values,
      searchType
    }).then(r => r.data.data),

  repush: (values, searchType) =>
    api.post('/nsc-ubs/repush', {
      values,
      searchType
    }).then(r => r.data.data),
}

export const meterInventoryApi = {
  search: (meterNumbers) =>
    api.post('/meter-inventory/search', {
      meterNumbers
    }).then(r => r.data.data),

  exportExcel: (category, rows) =>
    api.post(`/meter-inventory/export/excel/${category}`, {
      rows
    }, { responseType: 'blob' }).then(r => r.data),

  changeToInventory: (meterNumbers) =>
    api.post('/meter-inventory/change-to-inventory', {
      meterNumbers
    }).then(r => r.data.data),
}

export const consumerExceptionReportApi = {
  getReport: () =>
    api.get('/reports/consumer-exception').then(r => r.data.data),

  exportExcel: () =>
    api.get('/reports/consumer-exception/export/excel', { responseType: 'blob' }).then(r => r.data),

  exportCsv: () =>
    api.get('/reports/consumer-exception/export/csv', { responseType: 'blob' }).then(r => r.data),

  syncMissing: consumerNumbers =>
    api.post('/reports/consumer-exception/sync', {
      consumerNumbers
    }).then(r => r.data.data),

  syncMissingMobiles: consumerNumbers =>
    api.post('/reports/consumer-exception/sync-mobiles', {
      consumerNumbers
    }).then(r => r.data.data),
}

export const consumerSyncScheduleApi = {
  get: () =>
    api.get('/reports/consumer-sync-schedule').then(r => r.data.data),

  save: schedule =>
    api.put('/reports/consumer-sync-schedule', schedule).then(r => r.data),
}

export const auditEventsApi = {
  get: params =>
    api.get('/audit-events', { params }).then(r => r.data.data),
}

export const systemLogsApi = {
  get: params =>
    api.get('/system-logs', { params }).then(r => r.data.data),
}

export const bulkUpdateApi = {
  getTypes: () => api.get('/bulk-update/types').then(r => r.data.data),
  getSeeds: () => api.get('/bulk-update/seeds').then(r => r.data.data),
  upload: formData => api.post('/bulk-update/upload', formData).then(r => r.data.data),
  validate: batchId => api.post('/bulk-update/validate', { batchId }).then(r => r.data.data),
  execute: batchId => api.post('/bulk-update/execute', { batchId }).then(r => r.data.data),
  status: batchId => api.get(`/bulk-update/status/${batchId}`).then(r => r.data.data),
  getAudit: params => api.get('/bulk-update/audit', { params }).then(r => r.data.data),
  template: () => api.get('/bulk-update/template', { responseType: 'blob' }).then(r => r.data),
  report: (batchId, reportType, format) =>
    api.get(`/bulk-update/report/${batchId}/${reportType}/${format}`, { responseType: 'blob' }).then(r => r.data),
  rollback: batchId => api.post('/bulk-update/rollback', { batchId }).then(r => r.data.data),
}