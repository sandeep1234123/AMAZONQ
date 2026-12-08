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
  login:          (username, password) => api.post('/auth/login', { username, password }).then(r => r.data.data),
  changePassword: (currentPassword, newPassword) => api.post('/auth/change-password', { currentPassword, newPassword }).then(r => r.data),
  me:             () => api.get('/auth/me').then(r => r.data.data),
}

export const dashboardApi = {
  getSummary: () => api.get('/dashboard/summary').then(r => r.data.data),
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
