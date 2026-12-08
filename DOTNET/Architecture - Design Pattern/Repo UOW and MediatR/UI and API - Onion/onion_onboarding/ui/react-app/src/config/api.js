export const API_CONFIG = {
  BASE_URL: 'https://localhost:7001/api',
  ENDPOINTS: {
    CONSUMERS: '/consumers',
    METERS: '/meters', 
    INSTALLATIONS: '/installations',
    NOTIFICATIONS: '/notifications',
    SETTINGS: '/settings',
    AUDIT_LOGS: '/audit',
    AUTH: '/auth'
  }
};

export const API_ENDPOINTS = {
  LOGIN: `${API_CONFIG.BASE_URL}/auth/login`,
  FORGOT_PASSWORD: `${API_CONFIG.BASE_URL}/auth/forgot-password`,
  RESET_PASSWORD: `${API_CONFIG.BASE_URL}/auth/reset-password`
};

export const getApiUrl = (endpoint, id = null, params = null) => {
  let url = `${API_CONFIG.BASE_URL}${endpoint}`;
  if (id) url += `/${id}`;
  if (params) url += `?${new URLSearchParams(params).toString()}`;
  return url;
};

export default API_CONFIG;