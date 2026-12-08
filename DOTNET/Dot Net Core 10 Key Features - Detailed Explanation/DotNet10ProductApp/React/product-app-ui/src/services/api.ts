import axios from 'axios';

const API_BASE_URL = 'https://localhost:7092';

// Create axios instance with default config
const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
  timeout: 10000
});

// Add request interceptor to include JWT token
apiClient.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('authToken');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Add response interceptor to handle auth errors
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('authToken');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

export type Product = {
  id: number;
  name: string;
  description: string;
  price: number;
  imageUrl?: string;
  imageBase64?: string;
  createdAt: string;
};

export type CreateProductDto = {
  name: string;
  description: string;
  price: number;
  imageUrl?: string;
  imageBase64?: string;
};

export type UpdateProductDto = {
  name?: string;
  description?: string;
  price?: number;
  imageUrl?: string;
  imageBase64?: string;
};

export type LoginDto = {
  username: string;
  password: string;
};

export type LoginResponse = {
  token: string;
  username: string;
  roles?: string[];
};

export type User = {
  id: number;
  username: string;
  email: string;
  isActive: boolean;
  createdAt: string;
  roles: string[];
};

export type CreateUser = {
  username: string;
  password: string;
  email: string;
};

export type UpdateUser = {
  username?: string;
  email?: string;
  isActive?: boolean;
};

export type Role = {
  id: number;
  name: string;
  description: string;
};

export type CreateRole = {
  name: string;
  description: string;
};

export type ApiResponse<T> = {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
};

export const authApi = {
  login: async (credentials: LoginDto): Promise<LoginResponse> => {
    const response = await apiClient.post<LoginResponse>('/api/v1/auth/login', credentials);
    return response.data;
  }
};

export const productApi = {
  getAll: async (): Promise<Product[]> => {
    const response = await apiClient.get<ApiResponse<{ items: Product[] }>>('/api/v1/products');
    return response.data.data?.items || [];
  },

  getById: async (id: number): Promise<Product> => {
    const response = await apiClient.get<ApiResponse<Product>>(`/api/v1/products/${id}`);
    return response.data.data!;
  },

  create: async (product: CreateProductDto): Promise<Product> => {
    const response = await apiClient.post<ApiResponse<Product>>('/api/v1/products', product);
    return response.data.data!;
  },

  update: async (id: number, product: UpdateProductDto): Promise<Product> => {
    const response = await apiClient.put<ApiResponse<Product>>(`/api/v1/products/${id}`, product);
    return response.data.data!;
  },

  delete: async (id: number): Promise<boolean> => {
    const response = await apiClient.delete<ApiResponse<boolean>>(`/api/v1/products/${id}`);
    return response.data.success;
  }
};

export const userApi = {
  getAll: async (): Promise<User[]> => {
    const response = await apiClient.get<ApiResponse<User[]>>('/api/users');
    return response.data.data || [];
  },

  getById: async (id: number): Promise<User> => {
    const response = await apiClient.get<ApiResponse<User>>(`/api/users/${id}`);
    return response.data.data!;
  },

  create: async (user: CreateUser): Promise<User> => {
    const response = await apiClient.post<ApiResponse<User>>('/api/users', user);
    return response.data.data!;
  },

  update: async (id: number, user: UpdateUser): Promise<User> => {
    const response = await apiClient.put<ApiResponse<User>>(`/api/users/${id}`, user);
    return response.data.data!;
  },

  delete: async (id: number): Promise<boolean> => {
    const response = await apiClient.delete<ApiResponse<boolean>>(`/api/users/${id}`);
    return response.data.success;
  },

  assignRole: async (userId: number, roleId: number): Promise<boolean> => {
    const response = await apiClient.post<ApiResponse<boolean>>(`/api/users/${userId}/assign-role`, { roleId });
    return response.data.success;
  }
};

export const roleApi = {
  getAll: async (): Promise<Role[]> => {
    const response = await apiClient.get<ApiResponse<Role[]>>('/api/roles');
    return response.data.data || [];
  },

  getById: async (id: number): Promise<Role> => {
    const response = await apiClient.get<ApiResponse<Role>>(`/api/roles/${id}`);
    return response.data.data!;
  },

  create: async (role: CreateRole): Promise<Role> => {
    const response = await apiClient.post<ApiResponse<Role>>('/api/roles', role);
    return response.data.data!;
  },

  update: async (id: number, role: CreateRole): Promise<Role> => {
    const response = await apiClient.put<ApiResponse<Role>>(`/api/roles/${id}`, role);
    return response.data.data!;
  },

  delete: async (id: number): Promise<boolean> => {
    const response = await apiClient.delete<ApiResponse<boolean>>(`/api/roles/${id}`);
    return response.data.success;
  }
};

export const versionApi = {
  getVersion: async () => {
    const response = await apiClient.get('/api/version');
    return response.data;
  }
};

export default apiClient;