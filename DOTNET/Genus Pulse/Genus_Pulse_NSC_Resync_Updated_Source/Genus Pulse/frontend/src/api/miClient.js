import axios from 'axios'
import { useAuthStore } from '../store/authStore'
import { createCorrelationId } from './correlationId'

const api = axios.create({ baseURL: '/api' })

api.interceptors.request.use(config => {
  const token = useAuthStore.getState().token
  if (token) config.headers.Authorization = `Bearer ${token}`
  config.headers['X-Correlation-ID'] = createCorrelationId()
  return config
})

api.interceptors.response.use(response => response, error => {
  if (error.response?.status === 401) {
    useAuthStore.getState().logout()
    window.location.href = '/login'
  }
  return Promise.reject(error)
})

export const miApi = {
  search: params =>
    api.get('/v1/mi/records', { params }).then(response => response.data.data.attributes),

  searchTracker: params =>
    api.get('/assetpulse/meters', {
      params,
      paramsSerializer: { indexes: null }
    }).then(response => response.data.data),

  getDetail: id =>
    api.get(`/v1/mi/records/${id}`).then(response => response.data.data.attributes),

  getSyncMatrix: id =>
    api.get(`/v1/mi/records/${id}/sync-status`).then(response => response.data.data.attributes),

  getPayload: id =>
    api.get(`/v1/mi/records/${id}/payload`).then(response => response.data.data.attributes),

  retry: (id, targetSystem, operation) =>
    api.post(`/v1/mi/records/${id}/sync-status/retry`, {
      data: { attributes: { targetSystem, operation } }
    }).then(response => response.data.data.attributes),

  getDashboard: () =>
    api.get('/v1/mi/dashboard').then(response => response.data.data),

  getDashboardOverview: () =>
    api.get('/assetpulse/dashboard-overview').then(response => response.data.data),

  getTrackerInstallationTypeCounts: () =>
    api.get('/assetpulse/installation-type-counts').then(response => response.data.data),

  getProjectName: () =>
    api.get('/assetpulse/project-name').then(response => response.data.data),

  getHierarchy: (level, parentValue) =>
    api.get('/v1/mi/hierarchy', { params: { level, parentValue } })
      .then(response => response.data.data),

  getTrackerHierarchy: (level, parentValue) =>
    api.get('/assetpulse/hierarchy', { params: { level, parentValue } })
      .then(response => response.data.data),

  exportExcel: params =>
    api.get('/assetpulse/export-excel', {
      params,
      paramsSerializer: { indexes: null },
      responseType: 'blob'
    }).then(response => response.data)
}
