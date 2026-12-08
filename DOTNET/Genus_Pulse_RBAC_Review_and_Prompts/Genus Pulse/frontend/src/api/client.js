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
  login: (username, password) => api.post('/auth/login', { username, password }).then(r => r.data.data),
  changePassword: (currentPassword, newPassword) => api.post('/auth/change-password', { currentPassword, newPassword }).then(r => r.data)
}

export const dashboardApi = {
  getExecutiveSummary: (date) => api.get('/dashboard/executive-summary', { params: { date } }).then(r => r.data.data),
  getIntegrationSummary: (from, to) => api.get('/dashboard/integration-summary', { params: { from, to } }).then(r => r.data.data),
  getDailyTrend: (from, to) => api.get('/dashboard/daily-trend', { params: { from, to } }).then(r => r.data.data)
}

export const reportsApi = {
  getMco: (p) => api.get('/reports/mco', { params: p }).then(r => r.data.data),
  getNsc: (p) => api.get('/reports/nsc', { params: p }).then(r => r.data.data),
  getInitialMasterSync: (p) => api.get('/reports/initial-master-sync', { params: p }).then(r => r.data.data),
  getAttributeChange: (p) => api.get('/reports/attribute-change', { params: p }).then(r => r.data.data)
}

export const healthApi = {
  getApiStatus: () => api.get('/health/api-status').then(r => r.data.data),
  getUtilityStatus: () => api.get('/health/utility-status').then(r => r.data.data)
}

export const auditApi = {
  getLogs: (p) => api.get('/audit/logs', { params: p }).then(r => r.data.data),
  getErrors: (p) => api.get('/audit/errors', { params: p }).then(r => r.data.data)
}

export const schedulerApi = {
  getStatus: () => api.get('/scheduler/status').then(r => r.data.data),
  getHistory: (p) => api.get('/scheduler/history', { params: p }).then(r => r.data.data)
}

export const performanceApi = {
  getMetrics: (p) => api.get('/performance/metrics', { params: p }).then(r => r.data.data),
  getThroughput: (p) => api.get('/performance/throughput', { params: p }).then(r => r.data.data)
}

export const usersApi = {
  getAll: (p) => api.get('/users', { params: p }).then(r => r.data.data),
  create: (d) => api.post('/users', d).then(r => r.data),
  update: (id, d) => api.put(`/users/${id}`, d).then(r => r.data),
  remove: (id) => api.delete(`/users/${id}`).then(r => r.data),
  getRoles: () => api.get('/users/roles').then(r => r.data.data)
}
