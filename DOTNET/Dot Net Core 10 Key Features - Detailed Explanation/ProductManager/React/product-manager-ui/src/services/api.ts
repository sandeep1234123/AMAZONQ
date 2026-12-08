import axios from 'axios';
import { ApiResponse, PagedResult, Product, CreateProductDto, UpdateProductDto, ProductQueryDto } from '../types/product';

const API_BASE_URL = 'https://localhost:7000/api';

// Create axios instance with default config
const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor for logging
apiClient.interceptors.request.use(
  (config) => {
    console.log(`Making ${config.method?.toUpperCase()} request to ${config.url}`);
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Response interceptor for error handling
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    console.error('API Error:', error.response?.data || error.message);
    return Promise.reject(error);
  }
);

export const productApi = {
  // Get all products with pagination and filtering
  getAll: async (query: ProductQueryDto = {}): Promise<ApiResponse<PagedResult<Product>>> => {
    const params = new URLSearchParams();
    
    if (query.page) params.append('page', query.page.toString());
    if (query.pageSize) params.append('pageSize', query.pageSize.toString());
    if (query.search) params.append('search', query.search);
    if (query.category) params.append('category', query.category);
    if (query.isActive !== undefined) params.append('isActive', query.isActive.toString());
    if (query.sortBy) params.append('sortBy', query.sortBy);
    if (query.ascending !== undefined) params.append('ascending', query.ascending.toString());

    const response = await apiClient.get<ApiResponse<PagedResult<Product>>>(`/products?${params}`);
    return response.data;
  },

  // Get product by ID
  getById: async (id: number): Promise<ApiResponse<Product>> => {
    const response = await apiClient.get<ApiResponse<Product>>(`/products/${id}`);
    return response.data;
  },

  // Create new product
  create: async (product: CreateProductDto): Promise<ApiResponse<Product>> => {
    const response = await apiClient.post<ApiResponse<Product>>('/products', product);
    return response.data;
  },

  // Update existing product
  update: async (id: number, product: UpdateProductDto): Promise<ApiResponse<Product>> => {
    const response = await apiClient.put<ApiResponse<Product>>(`/products/${id}`, product);
    return response.data;
  },

  // Delete product
  delete: async (id: number): Promise<ApiResponse<boolean>> => {
    const response = await apiClient.delete<ApiResponse<boolean>>(`/products/${id}`);
    return response.data;
  },

  // Check if product exists
  exists: async (id: number): Promise<ApiResponse<boolean>> => {
    const response = await apiClient.get<ApiResponse<boolean>>(`/products/${id}/exists`);
    return response.data;
  },
};

export default apiClient;