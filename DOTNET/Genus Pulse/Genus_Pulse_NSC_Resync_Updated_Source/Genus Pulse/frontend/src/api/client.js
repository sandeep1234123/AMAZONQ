import axios from 'axios'
import { useAuthStore } from '../store/authStore'

const api = axios.create({ baseURL: '/api' })

api.interceptors.request.use(cfg => {
  const token = useAuthStore.getState().token
  if (token) cfg.headers.Authorization = `Bearer ${token}`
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
    headers: { 'X-Database-Profile': profileId }
  }).then(r => r.data.data),
  changePassword: (currentPassword, newPassword) => api.post('/auth/change-password', { currentPassword, newPassword }).then(r => r.data),
  me:             () => api.get('/auth/me').then(r => r.data.data),
}

export const databaseProfilesApi = {
  getOptions: () => axios.get('/api/database-profiles').then(r => r.data),
  initialize: profileId =>
    axios.post(`/api/database-profiles/${encodeURIComponent(profileId)}/initialize`).then(r => r.data),
}

export const dashboardApi = {
  getSummary: () => api.get('/dashboard/summary').then(r => r.data.data),
  getStatusOverview: () => api.get('/dashboard/status-overview').then(r => r.data.data),
}

export const systemApi = {
  getHealth: () => api.get('/system/health').then(r => r.data.data),
  getConnections: () => api.get('/system/database-connections').then(r => r.data.data),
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
}

export const consumerSyncScheduleApi = {
  get: () =>
    api.get('/reports/consumer-sync-schedule').then(r => r.data.data),

  save: schedule =>
    api.put('/reports/consumer-sync-schedule', schedule).then(r => r.data),
}