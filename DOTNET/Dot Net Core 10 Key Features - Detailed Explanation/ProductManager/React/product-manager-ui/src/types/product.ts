export interface Product {
  id: number;
  name: string;
  price: number;
  description?: string;
  isActive: boolean;
  category?: string;
  stock: number;
  createdAt: string;
  updatedAt?: string;
}

export interface CreateProductDto {
  name: string;
  price: number;
  description?: string;
  category?: string;
  stock?: number;
}

export interface UpdateProductDto {
  name?: string;
  price?: number;
  description?: string;
  isActive?: boolean;
  category?: string;
  stock?: number;
}

export interface ProductQueryDto {
  page?: number;
  pageSize?: number;
  search?: string;
  category?: string;
  isActive?: boolean;
  sortBy?: string;
  ascending?: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
}